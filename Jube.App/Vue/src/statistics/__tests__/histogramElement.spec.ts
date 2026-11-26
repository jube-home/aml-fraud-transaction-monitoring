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
import { histogramElement } from '../histogramElement'

const text = {
  label: 'Score distribution',
  bar: (bin: number, frequency: number) => `bin ${bin}: ${frequency}`,
}

describe('histogramElement', () => {
  it('draws an svg image of the requested size labelled for assistive technology', () => {
    const svg = histogramElement([{ bin: 1, frequency: 2 }], text, 100, 20)

    expect(svg.getAttribute('role')).toBe('img')
    expect(svg.getAttribute('aria-label')).toBe('Score distribution')
    expect(svg.getAttribute('viewBox')).toBe('0 0 100 20')
    expect(svg.getAttribute('width')).toBe('100')
    expect(svg.getAttribute('height')).toBe('20')
  })

  it('defaults to a 140 by 28 drawing', () => {
    const svg = histogramElement([], text)

    expect(svg.getAttribute('viewBox')).toBe('0 0 140 28')
  })

  it('draws one bar per bucket with the tallest filling the height and a title describing it', () => {
    const svg = histogramElement(
      [
        { bin: 0, frequency: 5 },
        { bin: 1, frequency: 10 },
        { bin: 2, frequency: 0 },
      ],
      text,
      30,
      20,
    )
    const rects = [...svg.querySelectorAll('rect')]

    expect(rects.map((rect) => rect.getAttribute('height'))).toEqual(['10.00', '20.00', '0.00'])
    expect(rects[1]!.getAttribute('y')).toBe('0.00')
    expect(rects.map((rect) => rect.querySelector('title')!.textContent)).toEqual([
      'bin 0: 5',
      'bin 1: 10',
      'bin 2: 0',
    ])
  })

  it('draws no bars for no buckets', () => {
    expect(histogramElement([], text).querySelectorAll('rect')).toHaveLength(0)
  })
})
