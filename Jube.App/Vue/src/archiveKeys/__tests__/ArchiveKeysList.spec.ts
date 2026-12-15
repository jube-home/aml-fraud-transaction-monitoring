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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ArchiveKeyRecord from '../ArchiveKeyRecord.vue'
import ArchiveKeysList from '../ArchiveKeysList.vue'

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `archive-keys-${action}-action-${row.guid}`,
  ),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  rows = fresh()
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const modelGuid = '0b000000-0000-4000-8000-000000000001'
const writtenGuid = '0a000000-0000-4000-8000-000000000001'
const runningGuid = '0a000000-0000-4000-8000-000000000002'
const failedGuid = '0a000000-0000-4000-8000-000000000003'

function row(guid: string, statusId: number, patch: object = {}) {
  return {
    guid,
    entityAnalysisModelGuid: modelGuid,
    entityAnalysisModelName: 'Payments',
    tenantName: 'Acme',
    sourceKindId: 6,
    sourceGuid: '0c000000-0000-4000-8000-000000000001',
    key: `Key${statusId}`,
    statusId,
    statusPhrase: 'phrase',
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
    errorMessage: statusId === 5 ? 'The archive could not be read.' : null,
    highWaterMarkId: 100,
    lastArchiveId: 40,
    percent: statusId === 4 ? 100 : 40,
    scanned: 100,
    withValue: 90,
    inserted: 90,
    updated: 2,
    castFailed: 1,
    sampleCompared: 10,
    sampleMismatched: 3,
    ...patch,
  }
}

let rows = fresh()

function fresh() {
  return [row(writtenGuid, 4), row(runningGuid, 3), row(failedGuid, 5)]
}

const statistics = {
  readDate: '2026-11-26T09:00:00Z',
  archiveKeyTable: {
    tableName: 'ArchiveKey',
    estimatedRows: 1500000,
    tableSizeBytes: 100_000_000,
    totalSizeBytes: 250_000_000,
    deadTupleRatio: 0.02,
    lastVacuumDate: null,
    lastAnalyseDate: null,
  },
  archiveTable: {
    tableName: 'Archive',
    estimatedRows: 500000,
    tableSizeBytes: 1,
    totalSizeBytes: 1,
    deadTupleRatio: 0,
    lastVacuumDate: null,
    lastAnalyseDate: null,
  },
  keysPerArchivedTransaction: 3,
  indexes: [
    {
      indexName: 'IX_ArchiveKey_EntryGuid',
      indexSizeBytes: 5000,
      indexScans: 7,
      isUnique: false,
      isValid: true,
      predicate: null,
      definition: 'x',
    },
  ],
  findings: [] as object[],
  keyEstimates: [{ key: 'Amount', frequency: 0.2, estimatedRows: 300000 }],
  fields: [],
}

function routes(
  patch: { statistics?: object; request?: () => { status: number; body?: unknown } } = {},
): StubRoute[] {
  return [
    ['GET', /^\/api\/ArchiveKeyReindex\?/, () => ({ status: 200, body: rows })],
    [
      'GET',
      /^\/api\/ArchiveKeyReindex\/ByGuid\/([0-9a-f-]+)/,
      (call) => ({
        status: 200,
        body: rows.find((candidate) => call.path.includes(candidate.guid)),
      }),
    ],
    [
      'POST',
      /\/Request$/,
      patch.request ??
        (() => {
          rows = [row(writtenGuid, 2), ...rows.slice(1)]

          return { status: 200, body: rows[0] }
        }),
    ],
    [
      'GET',
      /^\/api\/ArchiveKeyStatistics/,
      () => ({ status: 200, body: patch.statistics ?? statistics }),
    ],
  ]
}

async function mountList(guid = modelGuid): Promise<void> {
  harness = await mountWith(ArchiveKeysList, { modelGuid: guid })
  await harness.settle()
}

async function mountField(guid: string): Promise<void> {
  harness = await mountWith(ArchiveKeyRecord, { guid })
  await harness.settle()
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('Archive keys of a model', () => {
  it('shows the headline figures, an all-clear, the fields and the storage for the landlord', async () => {
    api = stubApi(routes())
    await mountList()

    expect(harness!.byTestId('archive-keys-figure-keys')!.textContent).toBe('1,500,000')
    expect(harness!.byTestId('archive-keys-figure-per-transaction')!.textContent).toBe('3.0')
    expect(harness!.byTestId('archive-keys-clear')).not.toBeNull()
    expect(harness!.byTestId('archive-keys-finding')).toBeNull()
    expect(harness!.byTestId('archive-keys-count')!.textContent).toBe('3')
    expect(harness!.byTestId(`grid-row-${writtenGuid}`)).not.toBeNull()
    expect(harness!.byTestId('archive-keys-storage-table')!.textContent).toContain(
      'IX_ArchiveKey_EntryGuid',
    )
    expect(harness!.byTestId('archive-keys-estimates')).not.toBeNull()
  })

  it('says so when the list is cut at its limit and says nothing when it is whole', async () => {
    api = stubApi(routes())
    await mountList()

    expect(harness!.byTestId('archive-keys-capped')).toBeNull()

    harness!.unmount()
    api.restore()

    rows = Array.from({ length: 2000 }, (_, index) =>
      row(`0a000000-0000-4000-8000-${String(index).padStart(12, '0')}`, 4),
    )
    api = stubApi(routes())
    await mountList()

    expect(harness!.byTestId('archive-keys-capped')!.textContent).toContain('2,000')
  })

  it('shows the commonest keys as a grid', async () => {
    api = stubApi(routes())
    await mountList()

    const estimates = harness!.byTestId('archive-keys-estimates')!

    expect(estimates.querySelector('[data-testid="grid-row-Amount"]')).not.toBeNull()
  })

  it('shows each finding as a row of a table and no all-clear', async () => {
    api = stubApi(
      routes({
        statistics: {
          ...statistics,
          findings: [
            {
              code: 'IndexInvalid',
              subject: '',
              message: 'An Archive Key lookup is invalid.',
              severityId: 3,
              meaning: 'Lookups read more.',
              action: 'Rebuild it.',
            },
          ],
        },
      }),
    )
    await mountList()

    expect(harness!.byTestId('archive-keys-findings')).not.toBeNull()

    const text = harness!.byTestId('archive-keys-finding')!.textContent

    expect(text).toContain('An Archive Key lookup is invalid.')
    expect(text).toContain('Lookups read more.')
    expect(text).toContain('Rebuild it.')
    expect(text).toContain('Action needed')
    expect(text).toContain('Archive Keys')
    expect(harness!.byTestId('archive-keys-clear')).toBeNull()
  })

  it('filters the grid by status within the model', async () => {
    api = stubApi(routes())
    await mountList()

    expect(harness!.byTestId('archive-keys-count')!.textContent).toBe('3')

    const status = harness!.byTestId('archive-keys-filter-status') as HTMLSelectElement

    status.value = '5'
    status.dispatchEvent(new Event('change'))
    await harness!.settle()

    expect(harness!.byTestId('archive-keys-count')!.textContent).toBe('1')
    expect(harness!.byTestId(`grid-row-${failedGuid}`)).not.toBeNull()
    expect(harness!.byTestId(`grid-row-${writtenGuid}`)).toBeNull()
  })

  it('says so when the model has no fields', async () => {
    api = stubApi(routes())
    await mountList('0b000000-0000-4000-8000-0000000000ff')

    expect(harness!.byTestId('archive-keys-empty')).not.toBeNull()
  })

  it.each([
    [writtenGuid, true],
    [failedGuid, true],
    [runningGuid, false],
  ])(
    'opens a field and enables the request only for written or failed history (%s)',
    async (guid, enabled) => {
      api = stubApi(routes())
      await mountField(guid)

      expect(harness!.byTestId('archive-key-record')).not.toBeNull()
      expect((harness!.byTestId('archive-key-request') as HTMLButtonElement).disabled).toBe(
        !enabled,
      )
    },
  )

  it('shows the failure sentence, the counters and the sample result of a failed field', async () => {
    api = stubApi(routes())
    await mountField(failedGuid)

    expect(harness!.byTestId('archive-key-record-error')!.textContent).toContain(
      'The archive could not be read.',
    )
    expect(harness!.byTestId('archive-key-counters')!.textContent).toContain('100')
    expect(harness!.byTestId('archive-key-record-sample')!.textContent).toContain(
      '3 of a sample of 10 differed',
    )
  })

  it('asks before it requests, posts the request for the field and shows the field queued', async () => {
    api = stubApi(routes())
    await mountField(writtenGuid)
    await click('archive-key-request')

    expect(api.calls.filter((call) => call.method === 'POST')).toEqual([])

    await click('archive-key-request-confirm')

    const posts = api.calls.filter((call) => call.method === 'POST')

    expect(posts.map((call) => call.path)).toEqual([
      `/api/ArchiveKeyReindex/${writtenGuid}/Request`,
    ])
    expect(harness!.byTestId('archive-key-record-state')!.textContent).toBe('Queued')
    expect((harness!.byTestId('archive-key-request') as HTMLButtonElement).disabled).toBe(true)
  })

  it('reports a refused request and leaves the field as it was', async () => {
    api = stubApi(routes({ request: () => ({ status: 409 }) }))
    await mountField(writtenGuid)
    await click('archive-key-request')
    await click('archive-key-request-confirm')

    expect(harness!.byTestId('archive-key-record-state')!.textContent).toBe('History written')
  })
})
