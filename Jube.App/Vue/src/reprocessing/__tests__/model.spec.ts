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
import { blockedReason, intervalKey, statusTone, unfinished, type LaunchState } from '../model'

const ready: LaunchState = {
  canTrigger: true,
  active: true,
  dirty: false,
  unfinished: false,
  pending: false,
}

describe('reprocessing model', () => {
  it.each([
    [0, true],
    [1, true],
    [2, true],
    [3, true],
    [4, false],
    [5, false],
  ])('treats status %i as unfinished %s', (statusId, expected) => {
    expect(unfinished(statusId)).toBe(expected)
  })

  it.each([
    [0, 'neutral'],
    [1, 'info'],
    [2, 'info'],
    [3, 'info'],
    [4, 'success'],
    [5, 'error'],
  ])('badges status %i %s', (statusId, tone) => {
    expect(statusTone(statusId)).toBe(tone)
  })

  it('gives no reason when a run may be started', () => {
    expect(blockedReason(ready)).toBeUndefined()
  })

  it('names the first reason that applies, in order', () => {
    const all = {
      canTrigger: false,
      active: false,
      dirty: true,
      unfinished: true,
      pending: true,
    }

    expect(blockedReason(all)).toBe('reprocessing.blocked.permission')
    expect(blockedReason({ ...all, canTrigger: true })).toBe('reprocessing.blocked.inactive')
    expect(blockedReason({ ...all, canTrigger: true, active: true })).toBe(
      'reprocessing.blocked.dirty',
    )
    expect(blockedReason({ ...ready, unfinished: true, pending: true })).toBe(
      'reprocessing.blocked.unfinished',
    )
    expect(blockedReason({ ...ready, pending: true })).toBe('reprocessing.blocked.pending')
  })

  it('falls back to days for an unknown interval', () => {
    expect(intervalKey('m')).toBe('reprocessing.interval.m')
    expect(intervalKey('x')).toBe('reprocessing.interval.d')
  })
})
