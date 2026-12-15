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
import ReprocessingRunsGrid from '../ReprocessingRunsGrid.vue'
import type { ReprocessingRun } from '../types'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => {
  const { recordingGrid } = await import('../../test-support/recordingGrid')

  return { default: recordingGrid(grids) }
})

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  grids.length = 0
})

const row = (statusId: number) => ({ id: 1, statusId }) as ReprocessingRun

const column = (field: string) => grids[0]!.columns.find((candidate) => candidate.field === field)!

describe('ReprocessingRunsGrid', () => {
  it('says there are no runs yet', async () => {
    harness = await mountWith(ReprocessingRunsGrid, { rows: [], canStop: true })

    expect(harness.root.textContent).toContain('No runs yet.')
  })

  it('shows the status by name', async () => {
    harness = await mountWith(ReprocessingRunsGrid, { rows: [], canStop: true })

    expect(column('statusId').badge!(0)).toEqual({ label: 'Not Allocated', tone: 'neutral' })
    expect(column('statusId').badge!(5)).toEqual({ label: 'Failed', tone: 'error' })
  })

  it('offers Stop only on an unfinished run', async () => {
    harness = await mountWith(ReprocessingRunsGrid, { rows: [], canStop: true })

    const actions = column('actions').actions!

    expect(actions(row(3)).map((action) => action.id)).toEqual(['stop'])
    expect(actions(row(4))).toEqual([])
    expect(actions(row(5))).toEqual([])
  })

  it('offers no Stop without the permission', async () => {
    harness = await mountWith(ReprocessingRunsGrid, { rows: [], canStop: false })

    expect(column('actions').actions!(row(3))).toEqual([])
  })
})
