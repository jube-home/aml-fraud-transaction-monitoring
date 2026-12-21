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
import { Boxes, Folder, Zap } from 'lucide-vue-next'
import { describe, expect, it } from 'vitest'
import { iconForArea } from '../areaIcons'

describe('iconForArea', () => {
  it('gives each known area its own icon', () => {
    expect(iconForArea('EntityAnalysisModel')).toBe(Boxes)
    expect(iconForArea('EntityAnalysisModelActivationRule')).toBe(Zap)
  })

  it('shares an icon between areas that are two views of the same thing', () => {
    expect(iconForArea('EntityAnalysisModelAdaptation')).toBe(
      iconForArea('EntityAnalysisModelHttpAdaptation'),
    )
    expect(iconForArea('GraphRegistry')).toBe(iconForArea('GraphRegistryEdge'))
  })

  it('falls back to a folder for an area with no icon', () => {
    expect(iconForArea('SomethingNew')).toBe(Folder)
    expect(iconForArea('')).toBe(Folder)
  })
})
