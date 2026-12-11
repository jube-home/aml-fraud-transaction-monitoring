/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

import { describe, expect, it } from 'vitest'
import {
  anyActive,
  decodeModelBenchmarkAddress,
  encodeModelBenchmarkAddress,
  isActive,
  latestPerProfile,
  listRefetchInterval,
  platformValues,
  probeRows,
  recommendationCell,
  recommendationTiers,
  recordRefetchInterval,
  startRequest,
  statusTone,
  type BenchmarkInstance,
  type ModelProfile,
} from '../modelBenchmarkApi'

const guid = '0a000000-0000-4000-8000-000000000001'
const other = '0a000000-0000-4000-8000-000000000002'

function run(patch: Partial<BenchmarkInstance>): BenchmarkInstance {
  return {
    guid,
    profileGuid: other,
    kindId: 2,
    statusId: 3,
    createdDate: '2026-12-01T00:00:00Z',
    ...patch,
  } as BenchmarkInstance
}

describe('modelBenchmarkApi', () => {
  it('polls while a run is pending or running and stops once it is over', () => {
    expect(isActive(1)).toBe(true)
    expect(isActive(2)).toBe(true)
    expect([3, 4, 5].some((id) => isActive(id))).toBe(false)
    expect(anyActive([run({ statusId: 2 })])).toBe(true)
    expect(listRefetchInterval([run({ statusId: 3 })])).toBe(10_000)
    expect(listRefetchInterval([run({ statusId: 2 })])).toBe(3000)
    expect(recordRefetchInterval(3)).toBe(false)
    expect(statusTone(3)).toBe('success')
  })

  it('never offers the CPU only tier in the recommendation', () => {
    expect(recommendationTiers).not.toContain(1)
    expect(recommendationTiers).toEqual([2, 3, 4, 5, 6])
  })

  it('finds a recommendation cell by role and tier', () => {
    const comparison = {
      rows: [],
      passRateBar: 0.8,
      recommendation: [
        { roleId: 1, memoryTierId: 3, profileName: 'a', noteId: 0, durationP50Ms: 1 },
      ],
    }

    expect(recommendationCell(comparison, 1, 3)?.profileName).toBe('a')
    expect(recommendationCell(comparison, 2, 3)).toBeUndefined()
  })

  it('compares the latest finished benchmark of each profile only', () => {
    const chosen = latestPerProfile([
      run({ guid: 'old', createdDate: '2026-11-01T00:00:00Z' }),
      run({ guid: 'new', createdDate: '2026-12-01T00:00:00Z' }),
      run({ guid: 'compat', kindId: 1 }),
      run({ guid: 'failed', statusId: 4 }),
    ])

    expect(chosen).toEqual(['new'])
  })

  it('sends the egress confirmation only as given and ignores benchmark options for a compatibility check', () => {
    expect(startRequest(guid, 2, 3, [1], true)).toEqual({
      profileGuid: guid,
      kindId: 2,
      repeats: 3,
      areaIds: [1],
      confirmExternalEgress: true,
    })
    expect(startRequest(guid, 1, 3, [1], false)).toMatchObject({
      repeats: 1,
      areaIds: [],
      confirmExternalEgress: false,
    })
  })

  it('marks blocking probes for the grid', () => {
    const rows = probeRows([{ probeId: 1, outcomeId: 3, blocking: true } as never])

    expect(rows[0]?.outcomeBadge).toBe(103)
  })

  it('round-trips the address and falls back to the list for a bad one', () => {
    for (const text of [
      'new',
      `profile:${guid}`,
      `profile:${guid}/start:2`,
      `profile:${guid}/run:${other}`,
    ]) {
      expect(encodeModelBenchmarkAddress(decodeModelBenchmarkAddress(text))).toBe(text)
    }

    expect(decodeModelBenchmarkAddress('profile:nope')).toEqual({ kind: 'list' })
    expect(decodeModelBenchmarkAddress(undefined)).toEqual({ kind: 'list' })
  })

  it('lists the platform values of a profile without the key', () => {
    const values = platformValues({
      endpoint: 'https://x',
      model: 'm',
      thinkingDialectId: 2,
      enableThinking: false,
      maxOutputTokens: null,
      apiKeySet: true,
    } as ModelProfile)

    expect(JSON.stringify(values)).not.toMatch(/apikey/i)
    expect(values.map((v) => v.key)).toContain('AskJoobyModel')
  })
})
