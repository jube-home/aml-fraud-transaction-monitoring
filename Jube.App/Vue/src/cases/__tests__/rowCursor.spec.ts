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
import { onInteractive, stepCursor } from '../rowCursor'

describe('stepCursor', () => {
  it('starts on the first row from nothing, whichever way it is asked to move', () => {
    expect(stepCursor([4, 5, 6], null, 1)).toBe(4)
    expect(stepCursor([4, 5, 6], null, -1)).toBe(4)
  })

  it('moves one row and stops at either end', () => {
    expect(stepCursor([4, 5, 6], 4, 1)).toBe(5)
    expect(stepCursor([4, 5, 6], 6, 1)).toBe(6)
    expect(stepCursor([4, 5, 6], 5, -1)).toBe(4)
    expect(stepCursor([4, 5, 6], 4, -1)).toBe(4)
  })

  it('starts again at the top when the row it was on has gone, and is empty for no rows', () => {
    expect(stepCursor([4, 5, 6], 99, 1)).toBe(4)
    expect(stepCursor([], 4, 1)).toBeNull()
  })
})

describe('onInteractive', () => {
  it('is true on or inside a control that already handles Enter and arrows, false on the page body', () => {
    document.body.innerHTML = '<button id="b"><span id="s"></span></button><div id="d"></div>'

    expect(onInteractive(document.getElementById('s'))).toBe(true)
    expect(onInteractive(document.getElementById('d'))).toBe(false)
    expect(onInteractive(document.body)).toBe(false)
    expect(onInteractive(null)).toBe(false)
  })
})
