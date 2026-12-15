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
import DayBars from '../DayBars.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const heights = () =>
  [...harness!.root.querySelectorAll<HTMLElement>('[role="img"] > span')].map(
    (bar) => bar.style.height,
  )

describe('DayBars', () => {
  it('is an image with the given accessible name', async () => {
    harness = await mountWith(DayBars, { values: [1, 2], label: 'Cases per day' })

    expect(harness.root.querySelector('[role="img"]')?.getAttribute('aria-label')).toBe(
      'Cases per day',
    )
  })

  it('draws one bar per value, scaled to the largest', async () => {
    harness = await mountWith(DayBars, { values: [10, 5, 20], label: 'x' })

    expect(heights()).toEqual(['50%', '25%', '100%'])
  })

  it('never draws a bar shorter than six percent', async () => {
    harness = await mountWith(DayBars, { values: [0, 1, 100], label: 'x' })

    expect(heights()).toEqual(['6%', '6%', '100%'])
  })

  it('draws all minimum bars when every value is zero', async () => {
    harness = await mountWith(DayBars, { values: [0, 0], label: 'x' })

    expect(heights()).toEqual(['6%', '6%'])
  })

  it('draws nothing for no values', async () => {
    harness = await mountWith(DayBars, { values: [], label: 'x' })

    expect(heights()).toEqual([])
  })

  it('highlights only the last bar', async () => {
    harness = await mountWith(DayBars, { values: [1, 2, 3], label: 'x' })

    const bars = [...harness.root.querySelectorAll('[role="img"] > span')]

    expect(bars.map((bar) => bar.className.includes('bg-primary'))).toEqual([false, false, true])
  })
})
