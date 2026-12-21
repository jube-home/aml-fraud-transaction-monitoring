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

import { describe, expect, it, vi } from 'vitest'
import { fitMargin, fitWithMargins, isStillFitted, type Box, type ViewboxLike } from '../fitView'

function canvas(inner: Box, outer = { width: 1000, height: 500 }) {
  const state: ViewboxLike = {
    x: 0,
    y: 0,
    width: outer.width,
    height: outer.height,
    scale: 1,
    inner,
    outer,
  }
  const viewbox = vi.fn((box?: Box) => {
    if (box !== undefined) Object.assign(state, box)

    return state
  })

  return { zoom: vi.fn(), viewbox }
}

describe('fitting the diagram', () => {
  it('fits the viewport first and then leaves room for the palette and the logo', () => {
    const target = canvas({ x: 10, y: 20, width: 400, height: 200 })
    const result = fitWithMargins(target)

    expect(target.zoom).toHaveBeenCalledWith('fit-viewport')
    expect(result).not.toBeNull()
    expect(result!.scale).toBe(1)
    expect(result!.x).toBe(10 - fitMargin.left)
    expect(result!.y).toBe(20 - fitMargin.top)
  })

  it('shrinks a wide diagram so that it clears both side margins', () => {
    const target = canvas({ x: 0, y: 0, width: 2000, height: 200 })
    const result = fitWithMargins(target)!

    expect(result.scale).toBeCloseTo((1000 - fitMargin.left - fitMargin.right) / 2000)
    expect(result.x * -result.scale).toBeCloseTo(fitMargin.left)
  })

  it('shrinks a tall diagram so that it clears the top and bottom margins', () => {
    const target = canvas({ x: 0, y: 0, width: 100, height: 2000 })
    const result = fitWithMargins(target)!

    expect(result.scale).toBeCloseTo((500 - fitMargin.top - fitMargin.bottom) / 2000)
  })

  it('does nothing further when the diagram or the canvas has no size', () => {
    const empty = canvas({ x: 0, y: 0, width: 0, height: 0 })

    expect(fitWithMargins(empty)).toBeNull()
    expect(empty.viewbox).toHaveBeenCalledTimes(1)
    expect(
      fitWithMargins(canvas({ x: 0, y: 0, width: 10, height: 10 }, { width: 100, height: 50 })),
    ).toBeNull()
  })

  it('knows whether the person has moved the view since it was fitted', () => {
    const target = canvas({ x: 0, y: 0, width: 400, height: 200 })
    const fitted = fitWithMargins(target)!

    expect(isStillFitted(target.viewbox(), fitted)).toBe(true)
    expect(isStillFitted({ ...target.viewbox(), x: fitted.x + 40 }, fitted)).toBe(false)
    expect(isStillFitted({ ...target.viewbox(), scale: 0.5 }, fitted)).toBe(false)
  })
})
