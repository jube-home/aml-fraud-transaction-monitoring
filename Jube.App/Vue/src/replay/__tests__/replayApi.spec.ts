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
  auditOrder,
  awaitingAudit,
  comparable,
  decodeReplayAddress,
  encodeReplayAddress,
  filterResults,
  nextToAudit,
  outcomeKey,
  percent,
  recommendationFigures,
  recommendationTone,
  stateTone,
  toneClass,
  verdictTone,
  windowValid,
  type ReplayAddress,
  type ReplayResult,
} from '../replayApi'

const first = 'a0000000-0000-0000-0000-000000000001'
const second = 'a0000000-0000-0000-0000-000000000002'

function result(id: number, verdictId: number, dispositionId: number | null = null): ReplayResult {
  return {
    id,
    caseId: id + 100,
    caseWorkflowName: 'Workflow',
    caseKey: 'AccountId',
    caseKeyValue: `ACC-${id}`,
    humanOutcomeId: 1,
    recommendedOutcomeId: 2,
    verdictId,
    asOfDate: '2026-11-01T00:00:00Z',
    rationale: null,
    evidence: [],
    dispositionId,
    dispositionUser: null,
    dispositionDate: null,
    notes: 0,
    caseCreatedDate: null,
    closedDate: null,
    closedUser: null,
  }
}

describe('agent replay', () => {
  it('shows an agreement rate as a percentage and a missing one as a dash', () => {
    expect(percent(0.8123)).toBe('81.2%')
    expect(percent(null)).toBe('–')
  })

  it('needs a window whose start is not after its end', () => {
    expect(windowValid('2026-01-01', '2026-02-01')).toBe(true)
    expect(windowValid('2026-02-01', '2026-01-01')).toBe(false)
    expect(windowValid('', '2026-01-01')).toBe(false)
  })

  it('compares exactly two different replays', () => {
    expect(comparable(['a', 'b'])).toBe(true)
    expect(comparable(['a'])).toBe(false)
    expect(comparable(['a', 'a'])).toBe(false)
  })

  it('gives each state, verdict and recommendation its tone', () => {
    expect([1, 2, 3, 4].map(stateTone)).toEqual(['neutral', 'info', 'success', 'error'])
    expect([1, 2, 3, 4, 5].map(verdictTone)).toEqual([
      'success',
      'error',
      'warning',
      'neutral',
      'neutral',
    ])
    expect([1, 2, 3, 4, 5, 6, 7, 8, 9].map(recommendationTone)).toEqual([
      'warning',
      'warning',
      'error',
      'warning',
      'warning',
      'warning',
      'success',
      'info',
      'info',
    ])
    expect(toneClass('badge', 'neutral')).toBe('badge-ghost')
    expect(toneClass('alert', 'neutral')).toBe('')
    expect(toneClass('alert', 'error')).toBe('alert-error')
  })

  it('names an outcome, an inconclusive one and a missing one', () => {
    expect([1, 2, 0, null].map(outcomeKey)).toEqual(['1', '2', '0', 'none'])
  })

  it('shows the figures of a recommendation as a count for too few and as rates otherwise', () => {
    expect(
      recommendationFigures({ recommendationId: 1, cases: 12, value: 12, threshold: 30 }),
    ).toEqual({
      cases: 12,
      value: '12',
      threshold: '30',
    })
    expect(
      recommendationFigures({ recommendationId: 3, cases: 2, value: 0.05, threshold: 0 }),
    ).toEqual({
      cases: 2,
      value: '5.0%',
      threshold: '0.0%',
    })
    expect(
      recommendationFigures({ recommendationId: 8, cases: 4, value: null, threshold: null }),
    ).toEqual({
      cases: 4,
      value: '–',
      threshold: '–',
    })
  })

  it('waits for an audit only where the two differed and nobody has decided', () => {
    expect(awaitingAudit(result(1, 2))).toBe(true)
    expect(awaitingAudit(result(1, 2, 3))).toBe(false)
    expect(awaitingAudit(result(1, 1))).toBe(false)
  })

  it('orders missed risk first, then the other disagreements, with agreement last', () => {
    const rows = [
      result(1, 1),
      result(2, 5),
      result(3, 3),
      result(4, 2, 1),
      result(5, 2),
      result(6, 4),
    ]

    expect(auditOrder(rows).map((row) => row.id)).toEqual([5, 4, 3, 6, 2, 1])
  })

  it('filters by verdict and by those still waiting', () => {
    const rows = [result(1, 1), result(2, 2), result(3, 2, 2), result(4, 3)]

    expect(filterResults(rows, 0, false).map((row) => row.id)).toEqual([2, 3, 4, 1])
    expect(filterResults(rows, 2, false).map((row) => row.id)).toEqual([2, 3])
    expect(filterResults(rows, 2, true).map((row) => row.id)).toEqual([2])
    expect(filterResults(rows, 0, true).map((row) => row.id)).toEqual([2, 4])
  })

  it('moves to the next result waiting for an audit, wrapping round and stopping when none is left', () => {
    const rows = [result(1, 2), result(2, 2, 1), result(3, 3), result(4, 1)]

    expect(nextToAudit(rows, 1)).toBe(3)
    expect(nextToAudit(rows, 3)).toBe(1)
    expect(nextToAudit([result(1, 2)], 1)).toBeUndefined()
    expect(nextToAudit([result(1, 2, 1), result(2, 1)], 1)).toBeUndefined()
  })

  it('round trips every address of the story', () => {
    const addresses: ReplayAddress[] = [
      { kind: 'list' },
      { kind: 'start' },
      { kind: 'replay', guid: first },
      { kind: 'result', guid: first, id: 42 },
      { kind: 'compare', first, second },
    ]

    for (const address of addresses) {
      expect(decodeReplayAddress(encodeReplayAddress(address))).toEqual(address)
    }

    expect(encodeReplayAddress({ kind: 'list' })).toBe('')
  })

  it('falls back to the nearest valid address for text that is not one', () => {
    expect(decodeReplayAddress(undefined)).toEqual({ kind: 'list' })
    expect(decodeReplayAddress('replay:not-a-guid')).toEqual({ kind: 'list' })
    expect(decodeReplayAddress(`replay:${first}/result:0`)).toEqual({ kind: 'replay', guid: first })
    expect(decodeReplayAddress(`replay:${first}/result:1e3`)).toEqual({
      kind: 'replay',
      guid: first,
    })
    expect(decodeReplayAddress(`replay:${first}/other:1`)).toEqual({ kind: 'replay', guid: first })
    expect(decodeReplayAddress(`compare:${first}+${first}`)).toEqual({ kind: 'list' })
    expect(decodeReplayAddress(`compare:${first}`)).toEqual({ kind: 'list' })
    expect(decodeReplayAddress('<script>')).toEqual({ kind: 'list' })
  })
})
