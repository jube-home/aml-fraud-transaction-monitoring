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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'

const useApi = vi.hoisted(() => vi.fn())

vi.mock('../../api/useApi', () => ({ useApi }))

import { forgetSessionExpiry, sessionExpiresAt } from '../sessionExpiry'
import { useSessionWarning, warningThresholdMs } from '../useSessionWarning'

let hosted: HostedSetup<ReturnType<typeof useSessionWarning>> | undefined

function mount() {
  hosted = runInApp(() => useSessionWarning())

  return hosted.result
}

beforeEach(() => {
  vi.useFakeTimers()
  vi.setSystemTime(new Date('2026-11-24T10:00:00Z'))
  useApi.mockReset()
  useApi.mockResolvedValue(undefined)
  forgetSessionExpiry()
})

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
  forgetSessionExpiry()
  vi.useRealTimers()
})

describe('useSessionWarning', () => {
  it('does not warn when the session has no known expiry', () => {
    expect(mount().warning.value).toBe(false)
  })

  it('does not warn while more than five minutes remain', () => {
    sessionExpiresAt.value = Date.now() + warningThresholdMs + 60_000

    expect(mount().warning.value).toBe(false)
  })

  it('warns once five minutes or fewer remain, as the clock ticks', () => {
    sessionExpiresAt.value = Date.now() + warningThresholdMs + 15_000
    const session = mount()

    expect(session.warning.value).toBe(false)

    vi.advanceTimersByTime(20_000)

    expect(session.warning.value).toBe(true)
  })

  it('extends the session through the extend route and reports success', async () => {
    const session = mount()

    await expect(session.extend()).resolves.toBe(true)

    expect(useApi).toHaveBeenCalledWith('/api/Session/Extend')
    expect(session.extending.value).toBe(false)
  })

  it('reports failure when the extend request fails', async () => {
    useApi.mockRejectedValue(new Error('refused'))

    await expect(mount().extend()).resolves.toBe(false)
  })

  it('refuses a second extend while one is in flight', async () => {
    let finish!: () => void
    useApi.mockReturnValue(new Promise<void>((resolve) => (finish = resolve)))
    const session = mount()

    const first = session.extend()

    expect(session.extending.value).toBe(true)
    await expect(session.extend()).resolves.toBe(false)
    expect(useApi).toHaveBeenCalledTimes(1)

    finish()
    await first
  })

  it('pings the server on activity when a session is known, and at most every three minutes', () => {
    sessionExpiresAt.value = Date.now() + 3_600_000
    mount()

    document.body.dispatchEvent(new Event('click', { bubbles: true }))
    document.body.dispatchEvent(new Event('change', { bubbles: true }))

    expect(useApi).toHaveBeenCalledTimes(1)

    vi.advanceTimersByTime(3 * 60_000)
    document.body.dispatchEvent(new Event('submit', { bubbles: true }))

    expect(useApi).toHaveBeenCalledTimes(2)
  })

  it('does not ping on activity when no session expiry is known', () => {
    mount()

    document.body.dispatchEvent(new Event('click', { bubbles: true }))

    expect(useApi).not.toHaveBeenCalled()
  })

  it('stops pinging after it is unmounted', () => {
    sessionExpiresAt.value = Date.now() + 3_600_000
    mount()
    hosted?.unmount()
    hosted = undefined

    document.body.dispatchEvent(new Event('click', { bubbles: true }))

    expect(useApi).not.toHaveBeenCalled()
  })
})
