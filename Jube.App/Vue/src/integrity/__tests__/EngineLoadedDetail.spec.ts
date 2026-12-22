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
import EngineLoadedDetail from '../EngineLoadedDetail.vue'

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

const loaded = [
  {
    kind: 'ActivationRule',
    count: 2,
    entities: [
      { name: 'Velocity', id: 1, guid: 'g-1' },
      { name: 'Amount', id: 2, guid: null },
    ],
  },
  { kind: 'Unheard', count: 0, entities: [] },
]

describe('EngineLoadedDetail', () => {
  it('has a heading saying it is what was loaded for this model', async () => {
    harness = await mountWith(EngineLoadedDetail, { loaded })

    expect(harness.root.querySelector('h4')!.textContent).toBe('Loaded for this model')
  })

  it('gives each kind of entity a row keyed by the kind', async () => {
    harness = await mountWith(EngineLoadedDetail, { loaded })

    expect(grids[0]!.rows.map((row) => row.id)).toEqual(['ActivationRule', 'Unheard'])
  })

  it('names a known kind in words and shows an unknown kind as it came', async () => {
    harness = await mountWith(EngineLoadedDetail, { loaded })

    const kind = grids[0]!.columns.find((column) => column.field === 'kind')!

    expect(kind.format!('ActivationRule')).toBe('Activation rule')
    expect(kind.format!('Unheard')).toBe('Unheard')
  })

  it('opens each kind to the entities of that kind', async () => {
    harness = await mountWith(EngineLoadedDetail, { loaded })

    const entities = grids.find((grid) => grid.label === 'Entities')!

    expect(entities.rows.map((row) => row.name)).toEqual(['Velocity', 'Amount'])
  })
})
