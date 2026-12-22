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
import { cssColourHex } from '../themeColour'

function stubCanvas(data: number[] | null) {
  const fillRect = vi.fn()
  const fillStyleSet = vi.fn()

  const context = data
    ? {
        set fillStyle(value: string) {
          fillStyleSet(value)
        },
        fillRect,
        getImageData: () => ({ data }),
      }
    : null

  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(context as never)

  return { fillRect, fillStyleSet }
}

afterEach(() => {
  vi.restoreAllMocks()
})

describe('cssColourHex', () => {
  it('returns the colour the canvas reads back as a lower case hex string', () => {
    stubCanvas([255, 0, 128, 255])

    expect(cssColourHex('--color-primary')).toBe('#ff0080')
  })

  it('pads single digit channels with a zero', () => {
    stubCanvas([1, 2, 3, 255])

    expect(cssColourHex('--color-primary')).toBe('#010203')
  })

  it('paints one pixel with the resolved colour', () => {
    const spy = stubCanvas([0, 0, 0, 255])

    cssColourHex('--color-primary')

    expect(spy.fillRect).toHaveBeenCalledWith(0, 0, 1, 1)
    expect(spy.fillStyleSet).toHaveBeenCalledTimes(1)
  })

  it('returns null when the canvas has no two dimensional context', () => {
    stubCanvas(null)

    expect(cssColourHex('--color-primary')).toBeNull()
  })

  it('leaves no probe element behind in the document', () => {
    stubCanvas([0, 0, 0, 255])
    const before = document.body.childElementCount

    cssColourHex('--color-primary')

    expect(document.body.childElementCount).toBe(before)
  })
})
