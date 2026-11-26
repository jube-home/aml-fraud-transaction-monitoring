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
import EngineEntitiesDetail from '../EngineEntitiesDetail.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/recordingGrid')).recordingGrid(grids),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  grids.length = 0
})

describe('EngineEntitiesDetail', () => {
  it('lists each loaded entity as a row labelled for the entities grid', async () => {
    harness = await mountWith(EngineEntitiesDetail, {
      entities: [
        { name: 'Velocity', id: 3, guid: 'g-1' },
        { name: 'Velocity', id: 4, guid: null },
      ],
    })

    expect(grids[0]!.label).toBe('Entities')
    expect(grids[0]!.rows.map((row) => row.key)).toEqual(['Velocity|0', 'Velocity|1'])
    expect(harness.byTestId('grid-row-Velocity|0')).not.toBeNull()
    expect(harness.byTestId('grid-row-Velocity|1')).not.toBeNull()
  })

  it('says an entity with no guid is not in the database', async () => {
    harness = await mountWith(EngineEntitiesDetail, { entities: [] })

    const guid = grids[0]!.columns.find((column) => column.field === 'guid')!

    expect(guid.format!(null)).toBe('Not in the database')
    expect(guid.format!('g-1')).toBe('g-1')
  })

  it('shows the none text when nothing is loaded', async () => {
    harness = await mountWith(EngineEntitiesDetail, { entities: [] })

    expect(grids[0]!.rows).toEqual([])
    expect(harness.root.textContent).toContain(grids[0]!.emptyText)
  })
})
