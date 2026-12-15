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
import { untilDuration, waitingDuration } from '../waiting'

const now = Date.parse('2026-03-10T12:00:00Z')
const ago = (minutes: number) => new Date(now - minutes * 60_000).toISOString()

describe('waitingDuration', () => {
  it('is empty when nothing is being waited on', () => {
    expect(waitingDuration(null, 'en', now)).toBe('')
  })

  it('counts minutes below two hours', () => {
    expect(waitingDuration(ago(5), 'en', now)).toBe('5 minutes')
    expect(waitingDuration(ago(119), 'en', now)).toBe('119 minutes')
  })

  it('counts whole hours from two hours up to two days', () => {
    expect(waitingDuration(ago(120), 'en', now)).toBe('2 hours')
    expect(waitingDuration(ago(2879), 'en', now)).toBe('47 hours')
  })

  it('counts whole days from two days', () => {
    expect(waitingDuration(ago(2880), 'en', now)).toBe('2 days')
    expect(waitingDuration(ago(1440 * 10 + 30), 'en', now)).toBe('10 days')
  })

  it('never goes negative when the start is in the future', () => {
    expect(waitingDuration(ago(-30), 'en', now)).toBe('0 minutes')
  })
})

describe('untilDuration', () => {
  it('is empty without a due date', () => {
    expect(untilDuration(null, 'en', now)).toBe('')
  })

  it('counts the time remaining until the due date', () => {
    expect(untilDuration(new Date(now + 3 * 3_600_000).toISOString(), 'en', now)).toBe('3 hours')
  })

  it('is zero once the due date has passed', () => {
    expect(untilDuration(ago(10), 'en', now)).toBe('0 minutes')
  })
})
