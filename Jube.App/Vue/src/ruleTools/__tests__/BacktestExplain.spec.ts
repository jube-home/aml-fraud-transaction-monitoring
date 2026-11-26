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
import type { BacktestExplanation, BacktestRequest } from '../types'
import BacktestExplain from '../BacktestExplain.vue'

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

const request: BacktestRequest = {
  entityAnalysisModelId: 41,
  ruleType: 'Activation',
  ruleId: 5,
  ruleText: 'If True Then',
  filterJson: null,
  classJson: null,
  from: null,
  to: null,
  limit: 1000,
  sampleSize: 5,
}

function explanation(patch: Partial<BacktestExplanation> = {}): BacktestExplanation {
  return {
    valid: true,
    passedFilter: true,
    filterError: null,
    fired: true,
    ruleError: null,
    positive: true,
    tags: ['risky', 'new'],
    values: [
      { name: 'Payload.Amount', value: '12' },
      { name: 'Payload.Note', value: null },
    ],
    errors: [],
    ...patch,
  }
}

async function mount(body: object | null, status = 200) {
  api = stubApi([
    [
      'POST',
      /^\/api\/EntityAnalysisModelBacktest\/Explain$/,
      () => ({ status, body: body ?? undefined }),
    ],
  ])
  harness = await mountWith(BacktestExplain, { request, guid: 'entry-1' })
  await harness.settle()

  return harness
}

describe('BacktestExplain', () => {
  it('asks the server to explain the entry against the request', async () => {
    await mount(explanation())

    expect(api!.calls[0]!.body).toEqual({
      request,
      entityAnalysisModelInstanceEntryGuid: 'entry-1',
    })
  })

  it('says whether the entry passed the filter, fired and was positive', async () => {
    await mount(explanation())

    const text = harness!.byTestId('backtest-explain')!.textContent!

    expect(text).toContain('Kept by the filter: Yes')
    expect(text).toContain('Fired: Yes')
    expect(text).toContain('Positive: Yes')
  })

  it('leaves positive out when no class is defined', async () => {
    await mount(explanation({ positive: null, fired: false }))

    const text = harness!.byTestId('backtest-explain')!.textContent!

    expect(text).toContain('Fired: No')
    expect(text).not.toContain('Positive:')
  })

  it('lists the tags and the values read, and says no value for a null', async () => {
    await mount(explanation())

    expect(harness!.byTestId('backtest-explain')!.textContent).toContain('Tags: risky, new')
    expect(grids[0]!.rows.map((row) => row.name)).toEqual(['Payload.Amount', 'Payload.Note'])
    expect(grids[0]!.columns.find((column) => column.field === 'value')!.format!(null)).toBe(
      'No value',
    )
    expect(grids[0]!.columns.find((column) => column.field === 'value')!.format!('12')).toBe('12')
  })

  it('shows a filter error and a rule error when there are some', async () => {
    await mount(explanation({ filterError: 'bad filter', ruleError: 'bad rule' }))

    const text = harness!.byTestId('backtest-explain')!.textContent!

    expect(text).toContain('Filter error: bad filter')
    expect(text).toContain('Rule error: bad rule')
  })

  it('says none when there are no tags', async () => {
    await mount(explanation({ tags: [] }))

    expect(harness!.byTestId('backtest-explain')!.textContent).toContain('Tags: None')
  })

  it('reports why the rule is not valid instead of the explanation', async () => {
    await mount(
      explanation({
        valid: false,
        errors: [{ propertyName: 'RuleText', message: 'Unexpected end', line: 3 } as never],
      }),
    )

    expect(harness!.byTestId('backtest-explain')!.textContent).toContain('RuleText: Unexpected end')
    expect(grids).toHaveLength(0)
  })

  it('says the transaction could not be explained when the server refuses', async () => {
    await mount(null, 500)

    expect(harness!.byTestId('backtest-explain')!.textContent).toContain(
      'The transaction could not be explained.',
    )
  })
})
