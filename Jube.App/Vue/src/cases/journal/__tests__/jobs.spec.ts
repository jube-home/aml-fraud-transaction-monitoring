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
import { isActive, percent, pollDelay } from '../jobs'

describe('journal tag jobs', () => {
  it('is active while it is queued or running and not afterwards', () => {
    expect(isActive({ stateId: 1 })).toBe(true)
    expect(isActive({ stateId: 2 })).toBe(true)
    expect(isActive({ stateId: 3 })).toBe(false)
    expect(isActive({ stateId: 4 })).toBe(false)
    expect(isActive({ stateId: 5 })).toBe(false)
  })

  it('works out the progress as a whole percentage that never passes one hundred', () => {
    expect(percent({ processed: 0, total: 0 })).toBe(0)
    expect(percent({ processed: 1, total: 3 })).toBe(33)
    expect(percent({ processed: 3, total: 3 })).toBe(100)
    expect(percent({ processed: 9, total: 3 })).toBe(100)
  })

  it('polls only while there is something to wait for', () => {
    expect(pollDelay(undefined)).toBe(false)
    expect(pollDelay({ stateId: 2 })).toBe(1500)
    expect(pollDelay({ stateId: 3 })).toBe(false)
  })
})
