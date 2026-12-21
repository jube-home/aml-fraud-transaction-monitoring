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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { RecordedGrid } from '../../test-support/recordingGrid'
import type { InstanceRow } from '../model'
import BacktestInstances from '../BacktestInstances.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => {
  const { defineComponent, h } = await import('vue')
  const { recordingGrid } = await import('../../test-support/recordingGrid')
  const inner = recordingGrid(grids)

  return {
    default: defineComponent({
      props: ['columns', 'rows', 'rowKey', 'emptyText', 'label'],
      emits: ['action'],
      setup:
        (props, { emit }) =>
        () =>
          h('div', { 'data-testid': 'wrapper' }, [
            h(inner, props as never),
            h('button', {
              'data-testid': 'act-show',
              onClick: () => emit('action', { id: 'show', row: props.rows[0] }),
            }),
            h('button', {
              'data-testid': 'act-stop',
              onClick: () => emit('action', { id: 'stop', row: props.rows[0] }),
            }),
          ]),
    }),
  }
})

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  grids.length = 0
})

function row(patch: Partial<InstanceRow> = {}): InstanceRow {
  return {
    id: 9,
    ruleType: 'Activation',
    ruleId: 5,
    status: 'Succeeded',
    progress: 1,
    scanned: 12345,
    evaluated: 100,
    createdDate: '2026-03-01T10:00:00Z',
    createdUser: 'ada',
    startedDate: null,
    error: null,
    request: { from: null, to: null } as InstanceRow['request'],
    fired: 7,
    positives: 5,
    truePositives: 4,
    falsePositives: 3,
    falseNegatives: 1,
    trueNegatives: 90,
    classed: true,
    precision: 0.5714,
    recall: 0.8,
    edited: false,
    stoppable: false,
    ...patch,
  }
}

const column = (field: string) => grids[0]!.columns.find((candidate) => candidate.field === field)!

describe('BacktestInstances', () => {
  it('is a grid of the backtests of the rule, saying so when there are none', async () => {
    harness = await mountWith(BacktestInstances, { rows: [] })

    expect(grids[0]!.label).toBe('Backtests of this rule')
    expect(harness.root.textContent).toContain('No backtests of this rule yet.')
  })

  it.each([
    ['Succeeded', 'success'],
    ['Failed', 'error'],
    ['Running', 'info'],
    ['Pending', 'neutral'],
    ['Cancelling', 'warning'],
    ['Cancelled', 'neutral'],
    ['Strange', 'neutral'],
  ])('badges status %s with the %s tone', async (status, tone) => {
    harness = await mountWith(BacktestInstances, { rows: [] })

    expect(column('status').badge!(status)).toEqual({ label: status, tone })
  })

  it('writes rates as percentages and counts with separators, blank when unknown', async () => {
    harness = await mountWith(BacktestInstances, { rows: [] })

    expect(column('precision').format!(0.5714)).toBe('57.1%')
    expect(column('progress').format!(null)).toBe('')
    expect(column('scanned').format!(12345)).toBe('12,345')
    expect(column('fired').format!(undefined)).toBe('')
  })

  it('says whether the rule was edited since and what window was read', async () => {
    harness = await mountWith(BacktestInstances, { rows: [] })

    expect(column('edited').format!(true)).toBe('Edited since')
    expect(column('edited').format!(false)).toBe('As submitted')
  })

  it('states the window each backtest read, whole archive, open ended or bounded', async () => {
    harness = await mountWith(BacktestInstances, {
      rows: [
        row({ id: 1 }),
        row({
          id: 2,
          request: { from: '2026-01-01T00:00:00Z', to: null } as InstanceRow['request'],
        }),
        row({
          id: 3,
          request: { from: null, to: '2026-02-01T00:00:00Z' } as InstanceRow['request'],
        }),
      ],
    })

    const windows = grids[0]!.rows.map((entry) => entry.window as string)

    expect(windows[0]).toBe('All archived transactions')
    expect(windows[1]).toMatch(/ – now$/)
    expect(windows[2]).toMatch(/^start – /)
  })

  it('offers show on every row and stop only on one that can be stopped', async () => {
    harness = await mountWith(BacktestInstances, { rows: [row()] })

    const actions = column('actions').actions!

    expect(actions(row()).map((action) => action.id)).toEqual(['show'])
    expect(actions(row({ stoppable: true })).map((action) => action.id)).toEqual(['show', 'stop'])
  })

  it('asks to show or stop the backtest whose action was pressed', async () => {
    harness = await mountWith(BacktestInstances, { rows: [row({ id: 9 })] }, ['show', 'stop'])

    harness.byTestId('act-show')!.click()
    harness.byTestId('act-stop')!.click()

    expect(harness.mounted.emitted.show).toEqual([[9]])
    expect(harness.mounted.emitted.stop).toEqual([[9]])
  })
})
