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
import type { BacktestRequest, BacktestSample } from '../types'
import BacktestExampleGroup from '../BacktestExampleGroup.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/recordingGrid')).recordingGrid(grids),
}))

vi.mock('../BacktestExplain.vue', async () => {
  const { defineComponent, h } = await import('vue')

  return {
    default: defineComponent({
      props: ['request', 'guid'],
      setup: (props) => () => h('div', { 'data-testid': `explain-${props.guid}` }),
    }),
  }
})

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  grids.length = 0
})

const request = { entityAnalysisModelId: 41, ruleType: 'Activation', ruleId: 5 } as BacktestRequest

const sample = (guid: string, patch: Partial<BacktestSample> = {}): BacktestSample => ({
  entityAnalysisModelInstanceEntryGuid: guid,
  entryKeyValue: `key-${guid}`,
  referenceDate: '2026-03-01T10:00:00Z',
  fired: true,
  positive: false,
  error: null,
  ...patch,
})

describe('BacktestExampleGroup', () => {
  it('is a collapsible group named by its title with how many examples it holds', async () => {
    harness = await mountWith(BacktestExampleGroup, {
      title: 'False positives',
      samples: [sample('a'), sample('b')],
      request,
    })

    expect(
      harness
        .byTestId('examples-False positives')!
        .querySelector('summary')!
        .textContent!.replace(/\s+/g, ' ')
        .trim(),
    ).toBe('False positives (2 examples)')
  })

  it('has a row for each example keyed by its entry guid, and opens each to its explanation', async () => {
    harness = await mountWith(BacktestExampleGroup, {
      title: 'Errors',
      samples: [sample('a'), sample('b')],
      request,
    })

    expect(grids[0]!.rows.map((row) => row.id)).toEqual(['a', 'b'])
    expect(harness.byTestId('explain-a')).not.toBeNull()
    expect(harness.byTestId('explain-b')).not.toBeNull()
  })

  it('says yes or no for fired and positive and blanks a missing reference date', async () => {
    harness = await mountWith(BacktestExampleGroup, { title: 'Errors', samples: [], request })

    const column = (field: string) =>
      grids[0]!.columns.find((candidate) => candidate.field === field)!

    expect(column('fired').format!(true)).toBe('Yes')
    expect(column('positive').format!(false)).toBe('No')
    expect(column('referenceDate').format!(null)).toBe('')
    expect(column('referenceDate').format!('2026-03-01T10:00:00Z')).not.toBe('')
  })
})
