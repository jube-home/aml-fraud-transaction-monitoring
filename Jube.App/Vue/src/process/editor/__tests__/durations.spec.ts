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
import { fromIsoDuration, toIsoDuration } from '../durations'

describe('durations', () => {
  it('writes a number and unit as an ISO duration the engine and the policy parser both read', () => {
    expect(toIsoDuration(30, 'minutes')).toBe('PT30M')
    expect(toIsoDuration(4, 'hours')).toBe('PT4H')
    expect(toIsoDuration(2, 'days')).toBe('P2D')
  })

  it('refuses amounts that are not whole numbers from 1 to 9999', () => {
    expect(toIsoDuration(0, 'hours')).toBeNull()
    expect(toIsoDuration(1.5, 'hours')).toBeNull()
    expect(toIsoDuration(10000, 'days')).toBeNull()
    expect(toIsoDuration(Number.NaN, 'days')).toBeNull()
  })

  it('reads durations back in the largest unit that divides them evenly', () => {
    expect(fromIsoDuration('PT4H')).toEqual({ amount: 4, unit: 'hours' })
    expect(fromIsoDuration('PT90M')).toEqual({ amount: 90, unit: 'minutes' })
    expect(fromIsoDuration('PT24H')).toEqual({ amount: 1, unit: 'days' })
    expect(fromIsoDuration('P1DT12H')).toEqual({ amount: 36, unit: 'hours' })
  })

  it('does not pretend to understand what it cannot show as one number and unit', () => {
    expect(fromIsoDuration('P1M')).toBeNull()
    expect(fromIsoDuration('PT45S')).toEqual(null)
    expect(fromIsoDuration('')).toBeNull()
    expect(fromIsoDuration(undefined)).toBeNull()
    expect(fromIsoDuration('soon')).toBeNull()
  })
})
