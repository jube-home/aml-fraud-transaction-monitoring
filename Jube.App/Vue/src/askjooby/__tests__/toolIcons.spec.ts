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
import { toolIconBodies, toolIconSvg } from '../toolIcons'

describe('toolIconSvg', () => {
  it('wraps the body of a known icon in a decorative svg', () => {
    const svg = toolIconSvg(2)

    expect(svg.startsWith('<svg class="jooby-tool-icon"')).toBe(true)
    expect(svg).toContain('aria-hidden="true"')
    expect(svg).toContain('viewBox="0 0 24 24"')
    expect(svg.endsWith(`${toolIconBodies[2]}</svg>`)).toBe(true)
  })

  it.each([null, undefined, 0, 99999])('returns nothing for %s', (iconId) => {
    expect(toolIconSvg(iconId)).toBe('')
  })

  it('gives every catalogued icon a non-empty body that parses as an svg', () => {
    const ids = Object.keys(toolIconBodies).map(Number)

    expect(ids.length).toBeGreaterThan(0)

    for (const id of ids) {
      const holder = document.createElement('div')

      holder.innerHTML = toolIconSvg(id)

      expect(holder.querySelector('svg')?.childElementCount, `icon ${id}`).toBeGreaterThan(0)
    }
  })
})
