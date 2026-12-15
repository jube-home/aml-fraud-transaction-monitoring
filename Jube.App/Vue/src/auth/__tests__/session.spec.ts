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

import { beforeEach, describe, expect, it, vi } from 'vitest'
import { runInApp } from '../../test-support/runInApp'

const push = vi.hoisted(() => vi.fn())
const currentRoute = vi.hoisted(() => ({ value: { name: 'cases', fullPath: '/cases?tab=health' } }))
const clear = vi.hoisted(() => vi.fn())
const resetAntiforgeryToken = vi.hoisted(() => vi.fn())
const useApi = vi.hoisted(() => vi.fn())
const forgetSessionExpiry = vi.hoisted(() => vi.fn())
const toasts = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn(), info: vi.fn() }))

vi.mock('vue-router', () => ({ useRouter: () => ({ push, currentRoute }) }))
vi.mock('@tanstack/vue-query', () => ({ useQueryClient: () => ({ clear }) }))
vi.mock('vue-i18n', () => ({ useI18n: () => ({ t: (key: string) => `t:${key}` }) }))
vi.mock('../../api/useApi', () => ({ useApi, resetAntiforgeryToken }))
vi.mock('../../stores/toasts', () => ({ useToasts: () => toasts }))
vi.mock('../sessionExpiry', () => ({ forgetSessionExpiry }))

import { useSessionActions } from '../session'

beforeEach(() => {
  for (const mock of [push, clear, resetAntiforgeryToken, useApi, forgetSessionExpiry]) {
    mock.mockReset()
  }

  for (const mock of Object.values(toasts)) mock.mockReset()

  currentRoute.value = { name: 'cases', fullPath: '/cases?tab=health' }
  useApi.mockResolvedValue(undefined)
  push.mockResolvedValue(undefined)
})

describe('useSessionActions signOut', () => {
  it('posts anonymously to the logout route', async () => {
    const { result } = runInApp(() => useSessionActions())

    await result.signOut()

    expect(useApi).toHaveBeenCalledWith('/api/Authentication/Logout', {
      method: 'POST',
      anonymous: true,
    })
  })

  it('clears every cached query and the session, tells the user and goes to the login page', async () => {
    const { result } = runInApp(() => useSessionActions())

    await result.signOut()

    expect(toasts.success).toHaveBeenCalledWith('t:shell.signedOut')
    expect(clear).toHaveBeenCalledTimes(1)
    expect(resetAntiforgeryToken).toHaveBeenCalledTimes(1)
    expect(forgetSessionExpiry).toHaveBeenCalledTimes(1)
    expect(push).toHaveBeenCalledWith({ name: 'login', query: {} })
  })

  it('shows an error and stays put when the logout request fails', async () => {
    useApi.mockRejectedValue(new Error('refused'))
    const { result } = runInApp(() => useSessionActions())

    await result.signOut()

    expect(toasts.error).toHaveBeenCalledWith('t:shell.signOutFailed')
    expect(push).not.toHaveBeenCalled()
    expect(clear).not.toHaveBeenCalled()
  })
})

describe('useSessionActions expire', () => {
  it('tells the user the session expired and goes to login remembering where they were', async () => {
    const { result } = runInApp(() => useSessionActions())

    await result.expire()

    expect(toasts.info).toHaveBeenCalledWith('t:shell.sessionExpired')
    expect(push).toHaveBeenCalledWith({ name: 'login', query: { redirect: '/cases?tab=health' } })
    expect(clear).toHaveBeenCalledTimes(1)
  })

  it('does nothing when the user is already on the login page', async () => {
    currentRoute.value = { name: 'login', fullPath: '/login' }
    const { result } = runInApp(() => useSessionActions())

    await result.expire()

    expect(toasts.info).not.toHaveBeenCalled()
    expect(push).not.toHaveBeenCalled()
  })

  it('does nothing while a sign out is in progress', async () => {
    let finish!: () => void
    useApi.mockReturnValue(new Promise<void>((resolve) => (finish = resolve)))
    const { result } = runInApp(() => useSessionActions())

    const leaving = result.signOut()
    await result.expire()

    expect(toasts.info).not.toHaveBeenCalled()

    finish()
    await leaving
  })
})
