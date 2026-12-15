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
  activeInterval,
  anyActive,
  archiveKeyAreaKinds,
  archiveKeyKinds,
  canRequest,
  fieldRefetchInterval,
  filterFields,
  isActive,
  kindLabelKey,
  listInterval,
  listRefetchInterval,
  modelsOf,
  recordRefetchInterval,
  statusLabelKey,
  statusTone,
  summaryPill,
  type ArchiveKeyModelSummary,
  type ArchiveKeyReindex,
} from '../archiveKeysApi'

const guid = '0a000000-0000-4000-8000-000000000001'

function row(patch: Partial<ArchiveKeyReindex> = {}): ArchiveKeyReindex {
  return {
    guid,
    entityAnalysisModelGuid: '0b000000-0000-4000-8000-000000000001',
    entityAnalysisModelName: 'Payments',
    tenantName: 'Acme',
    sourceKindId: 6,
    sourceGuid: '0c000000-0000-4000-8000-000000000001',
    key: 'Amount',
    statusId: 4,
    statusPhrase: 'History written',
    requestKindId: 1,
    requestedDate: '2026-11-26T09:00:00Z',
    requestedUser: 'Administrator',
    eligibleDate: null,
    startedDate: null,
    completedDate: null,
    heartbeatDate: null,
    continuing: false,
    runCount: 1,
    errorCode: null,
    errorMessage: null,
    highWaterMarkId: 100,
    lastArchiveId: 100,
    percent: 100,
    scanned: 100,
    withValue: 90,
    inserted: 90,
    updated: 0,
    castFailed: 0,
    sampleCompared: 10,
    sampleMismatched: 0,
    ...patch,
  }
}

function summary(patch: Partial<ArchiveKeyModelSummary> = {}): ArchiveKeyModelSummary {
  return {
    entityAnalysisModelGuid: '0b000000-0000-4000-8000-000000000001',
    entityAnalysisModelName: 'Payments',
    total: 5,
    awaitingSynchronisation: 0,
    pending: 0,
    running: 0,
    indexed: 5,
    failed: 0,
    retired: 0,
    indexing: 0,
    fields: [],
    ...patch,
  }
}

describe('Archive Key statuses', () => {
  it('treats awaiting, queued and writing as in progress and nothing else', () => {
    expect([0, 1, 2, 3, 4, 5, 6].filter((id) => isActive(id))).toEqual([1, 2, 3])
    expect(isActive(undefined)).toBe(false)
  })

  it('offers the request only for written or failed history', () => {
    expect([0, 1, 2, 3, 4, 5, 6].filter((id) => canRequest(id))).toEqual([4, 5])
  })

  it('polls the list quickly only while a field is in progress', () => {
    expect(listRefetchInterval([row({ statusId: 3 })])).toBe(activeInterval)
    expect(listRefetchInterval([row()])).toBe(listInterval)
    expect(listRefetchInterval(undefined)).toBe(listInterval)
    expect(anyActive([row({ statusId: 2 })])).toBe(true)
  })

  it('polls a record and a field line only while in progress, the field line more gently', () => {
    expect(recordRefetchInterval(2)).toBe(activeInterval)
    expect(recordRefetchInterval(4)).toBe(false)
    expect(fieldRefetchInterval(3)).toBe(activeInterval * 2)
    expect(fieldRefetchInterval(4)).toBe(false)
    expect(fieldRefetchInterval(undefined)).toBe(false)
  })

  it('names its labels by id and tones the badges', () => {
    expect(statusLabelKey(3)).toBe('archiveKeys.states.3')
    expect(kindLabelKey(13)).toBe('archiveKeys.kinds.13')
    expect(statusTone(4)).toBe('success')
    expect(statusTone(5)).toBe('error')
    expect(statusTone(3)).toBe('info')
    expect(statusTone(6)).toBe('neutral')
    expect(statusTone(2)).toBe('warning')
  })
})

describe('Archive Key kinds', () => {
  it('maps the seven areas with a switch to the kinds that write keys', () => {
    expect(Object.values(archiveKeyAreaKinds).sort((a, b) => a - b)).toEqual([
      6, 8, 11, 12, 13, 14, 16,
    ])
    expect(
      Object.values(archiveKeyAreaKinds).every((kind) => archiveKeyKinds.includes(kind as never)),
    ).toBe(true)
    expect([...archiveKeyKinds]).toHaveLength(8)
  })
})

describe('the model summary pill', () => {
  it('says failed first, then in progress, then all written', () => {
    expect(summaryPill(summary({ failed: 2, indexing: 1 }))).toEqual({ key: 'failed', count: 2 })
    expect(summaryPill(summary({ indexing: 3, indexed: 2 }))).toEqual({ key: 'indexing', count: 3 })
    expect(summaryPill(summary())).toEqual({ key: 'indexed', count: 5 })
  })
})

describe('filtering the fields', () => {
  const rows = [
    row(),
    row({ guid: 'x', statusId: 5 }),
    row({ guid: 'y', entityAnalysisModelGuid: 'other', entityAnalysisModelName: 'Cards' }),
  ]

  it('filters by status and by model, and by neither', () => {
    expect(filterFields(rows, 0, '')).toHaveLength(3)
    expect(filterFields(rows, 5, '').map((r) => r.guid)).toEqual(['x'])
    expect(filterFields(rows, 0, 'other').map((r) => r.guid)).toEqual(['y'])
    expect(filterFields(rows, 4, 'other')).toHaveLength(1)
  })

  it('lists each model once, by name', () => {
    expect(modelsOf(rows).map((model) => model.name)).toEqual(['Cards', 'Payments'])
  })
})
