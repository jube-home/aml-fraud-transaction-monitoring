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
import type { DependencyLink } from '../model'
import DependencyLinksDetail from '../DependencyLinksDetail.vue'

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

function link(patch: Partial<DependencyLink>): DependencyLink {
  return {
    entity: 'ActivationRule:1',
    entityKind: 'ActivationRule',
    entityName: 'Velocity',
    through: 'Rule text',
    how: 'ruleText',
    missing: false,
    ...patch,
  }
}

describe('DependencyLinksDetail', () => {
  it('has a grid for what the entity uses and one for what uses it', async () => {
    harness = await mountWith(DependencyLinksDetail, {
      uses: [link({ entityName: 'A' })],
      usedBy: [link({ entityName: 'B' }), link({ entityName: 'C', entity: 'List:2' })],
    })

    expect(grids.map((grid) => grid.label)).toEqual(['Uses', 'Used by'])
    expect(grids[0]!.rows.map((row) => row.entityText)).toEqual(['Activation rule A'])
    expect(grids[1]!.rows.map((row) => row.entityText)).toEqual([
      'Activation rule B',
      'Activation rule C',
    ])
  })

  it('says a missing entity does not exist', async () => {
    harness = await mountWith(DependencyLinksDetail, {
      uses: [link({ entityName: 'Gone', missing: true })],
      usedBy: [],
    })

    expect(grids[0]!.rows[0]!.entityText).toBe('Gone (does not exist)')
  })

  it('keeps links to the same entity apart', async () => {
    harness = await mountWith(DependencyLinksDetail, { uses: [link({}), link({})], usedBy: [] })

    expect(grids[0]!.rows.map((row) => row.id)).toEqual([
      'ActivationRule:1|0',
      'ActivationRule:1|1',
    ])
  })

  it('says whether the link is through a setting or through rule text', async () => {
    harness = await mountWith(DependencyLinksDetail, { uses: [], usedBy: [] })

    const how = grids[0]!.columns.find((column) => column.field === 'how')!

    expect(how.format!('setting')).toBe('Setting')
    expect(how.format!('ruleText')).toBe('Rule text')
  })
})
