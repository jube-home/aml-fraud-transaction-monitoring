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

import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../checklist/__tests__/support'
import { sparkPaths } from '../pulse'
import TrendLine from '../TrendLine.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const paths = () =>
  [...harness!.root.querySelectorAll('svg path')].map((path) => path.getAttribute('d'))

describe('TrendLine', () => {
  it('is an image with the given accessible name', async () => {
    harness = await mountWith(TrendLine, { values: [1, 2, 3], label: 'Trend of cases' })

    expect(harness.root.querySelector('svg')?.getAttribute('role')).toBe('img')
    expect(harness.root.querySelector('svg')?.getAttribute('aria-label')).toBe('Trend of cases')
  })

  it('draws the area and the line computed for the values', async () => {
    harness = await mountWith(TrendLine, { values: [1, 5, 3], label: 'x' })

    const expected = sparkPaths([1, 5, 3])

    expect(paths()).toEqual([expected.area, expected.line])
  })

  it('draws only a flat line when there are no values', async () => {
    harness = await mountWith(TrendLine, { values: [], label: 'x' })

    expect(paths()).toEqual([sparkPaths([]).line])
  })
})
