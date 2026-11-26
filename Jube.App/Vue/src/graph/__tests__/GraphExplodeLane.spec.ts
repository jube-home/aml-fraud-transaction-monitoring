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
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import type { RecordedGrid } from '../../test-support/recordingGrid'
import type { GraphExplodeLane as Lane } from '../types'
import GraphExplodeLane from '../GraphExplodeLane.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/recordingGrid')).recordingGrid(grids),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  grids.length = 0
})

const lane = {
  node: { id: '7' },
  count: 2,
  total: 10,
  first: '',
  last: '',
  definitions: [],
  edgeIds: [11, 12],
} as unknown as Lane
const window = { from: '2026-01-01T00:00:00Z', to: '2026-02-01T00:00:00Z' }
const transaction = (archiveId: number) => ({
  archiveId,
  entityAnalysisModelInstanceEntryGuid: `g-${archiveId}`,
  occurredDate: '2026-01-05T10:00:00Z',
  amount: 12.5,
})

function server(options: { edge?: (id: number) => object; rows?: object; status?: number } = {}) {
  api = stubApi([
    [
      'POST',
      /^\/api\/Graph\/Edge\/Transactions$/,
      (call) => {
        const id = (call.body as { edgeId: number }).edgeId

        return options.status
          ? { status: options.status }
          : {
              status: 200,
              body: {
                edge: null,
                archiveIds: [],
                transactions:
                  id === 11 ? [transaction(1), transaction(2)] : [transaction(2), transaction(3)],
              },
            }
      },
    ],
    [
      'POST',
      /^\/api\/CaseKeyJournal\/Rows$/,
      () => ({ status: 200, body: options.rows ?? { columns: [], rows: [] } }),
    ],
  ])
}

const props = { lane, window, seedKey: 'Account', seedValue: 'ACC-1' }

describe('GraphExplodeLane', () => {
  it('reads the transactions behind each edge of the lane within the window', async () => {
    server()
    harness = await mountWith(GraphExplodeLane, props)
    await harness.settle()

    expect(
      api!.calls
        .filter((call) => call.path === '/api/Graph/Edge/Transactions')
        .map((call) => call.body),
    ).toEqual([
      { edgeId: 11, from: window.from, to: window.to, limit: 200 },
      { edgeId: 12, from: window.from, to: window.to, limit: 200 },
    ])
  })

  it('is identified by its node and counts the distinct transactions behind it', async () => {
    server()
    harness = await mountWith(GraphExplodeLane, props)
    await harness.settle()

    expect(harness.byTestId('graph-lane-7')!.textContent).toContain(
      '3 transactions behind this lane',
    )
  })

  it('lists the transactions plainly when no workflow gives a journal', async () => {
    server()
    harness = await mountWith(GraphExplodeLane, props)
    await harness.settle()

    expect(grids[0]!.label).toBe('Lane transactions')
    expect(grids[0]!.rows).toHaveLength(4)
    expect(grids[0]!.columns.map((column) => column.field)).toEqual([
      'archiveId',
      'occurredDate',
      'amount',
    ])
    expect(grids[0]!.columns[2]!.format!(null)).toBe('')
  })

  it('lists the journal rows for the transactions when a workflow is given', async () => {
    server({
      rows: {
        columns: [
          { name: 'flag', title: 'Flag', type: 'boolean' },
          { name: 'amount', title: 'Amount', type: 'number' },
        ],
        rows: [{ id: 1, flag: true, amount: 12.5 }],
      },
    })
    harness = await mountWith(GraphExplodeLane, { ...props, workflow: 'wf-1' })
    await harness.settle()
    await harness.settle()

    const journal = api!.calls.find((call) => call.path === '/api/CaseKeyJournal/Rows')!
      .body as Record<string, unknown>

    expect(journal).toMatchObject({
      caseWorkflowGuid: 'wf-1',
      key: 'Account',
      value: 'ACC-1',
      archiveIds: '1,2,3',
      limit: 500,
    })
    expect(grids[0]!.columns.map((column) => column.field)).toEqual(['flag', 'amount'])
    expect(grids[0]!.columns[0]!.format!(true)).toBe('Yes')
    expect(grids[0]!.columns[0]!.format!(false)).toBe('No')
    expect(grids[0]!.columns[1]!.format!(12.5)).toBe('12.50')
    expect(grids[0]!.columns[1]!.format!(12)).toBe('12')
  })

  it('says there are no transactions when the edges have none', async () => {
    api = stubApi([
      [
        'POST',
        /Edge\/Transactions/,
        () => ({ status: 200, body: { edge: null, archiveIds: [], transactions: [] } }),
      ],
    ])
    harness = await mountWith(GraphExplodeLane, props)
    await harness.settle()

    expect(harness.byTestId('graph-lane-empty')!.textContent).toBe(
      'No transactions behind this lane in the window.',
    )
  })

  it('says the transactions could not be loaded when the server refuses', async () => {
    server({ status: 500 })
    harness = await mountWith(GraphExplodeLane, props)
    await harness.settle()

    expect(harness.root.querySelector('[role="alert"]')!.textContent).toContain(
      'The transactions could not be loaded.',
    )
  })

  it('fetches nothing for a lane without edges', async () => {
    server()
    harness = await mountWith(GraphExplodeLane, { ...props, lane: { ...lane, edgeIds: [] } })
    await harness.settle()

    expect(api!.calls).toEqual([])
  })
})
