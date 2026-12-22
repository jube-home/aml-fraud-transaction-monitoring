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
import { advanceTiming, emptyTiming, secondsOn, stepClass, timingOf } from '../planTracker'

describe('plan timing', () => {
  it('adds up the time spent on a step across visits and counts the running one', () => {
    const timing = timingOf([
      { current: 1, at: 0 },
      { current: 2, at: 4000 },
      { current: 1, at: 6000 },
      { current: 2, at: 9000 },
    ])

    expect(secondsOn(timing, 1, null)).toBe(7)
    expect(secondsOn(timing, 2, 14000)).toBe(7)
    expect(secondsOn(timing, 3, 14000)).toBeNull()
  })

  it('ignores a repeat of the same step and a time that cannot be read', () => {
    const timing = advanceTiming(emptyTiming(), 1, 1000)

    expect(advanceTiming(timing, 1, 5000)).toBe(timing)
    expect(advanceTiming(timing, 2, Number.NaN)).toBe(timing)
  })

  it('colours only the states that need it', () => {
    expect(stepClass('done')).toBe('step step-primary')
    expect(stepClass('blocked')).toBe('step step-error')
    expect(stepClass('pending')).toBe('step')
  })
})
