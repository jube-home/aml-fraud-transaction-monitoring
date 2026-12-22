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
import { areaListShapes } from '../areaListShapes'

const row = {
  name: 'Pays',
  fromKey: 'AccountId',
  toKey: 'ToAccountId',
  toSameAsFrom: true,
  iconName: 'banknote',
}

describe('areaListShapes', () => {
  it('groups the edges of a graph by their model', () => {
    expect(areaListShapes('GraphRegistryEdge')?.groupBy).toBe('entityAnalysisModelName')
  })

  it('names the group of the edges that have no model', () => {
    expect(areaListShapes('GraphRegistryEdge')?.emptyGroupKey).toBe('adminGraphs.anyModel')
  })

  it('draws each end as an icon beside the node it is filed under', () => {
    const cell = areaListShapes('GraphRegistryEdge')!.draw.toKey!(row)

    expect(cell.querySelector('svg')).not.toBeNull()
    expect(cell.textContent).toBe('AccountId')
  })

  it('draws the edge name with its icon, and without one when none is chosen', () => {
    const draw = areaListShapes('GraphRegistryEdge')!.draw.name!

    expect(draw(row).querySelector('svg')).not.toBeNull()
    expect(draw({ ...row, iconName: null }).querySelector('svg')).toBeNull()
    expect(draw(row).textContent).toBe('Pays')
  })

  it('leaves other areas as the generic list draws them', () => {
    expect(areaListShapes('GraphRegistry')).toBeUndefined()
  })
})
