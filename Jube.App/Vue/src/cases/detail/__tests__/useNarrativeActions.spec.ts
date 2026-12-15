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
import { runInQueryApp, settleQueries, type QueryApp } from '../../../test-support/runInQueryApp'
import type { Me } from '../../../auth/me'

const operationsApi = vi.hoisted(() => ({
  narrativeRefreshAvailable: vi.fn(),
  fixNarrative: vi.fn(),
  refreshNarrative: vi.fn(),
}))
const toasts = vi.hoisted(() => ({
  success: vi.fn(),
  info: vi.fn(),
  error: vi.fn(),
  apiError: vi.fn(),
}))
const me = vi.hoisted(() => ({ value: undefined as unknown }))

vi.mock('vue-i18n', () => ({ useI18n: () => ({ t: (key: string) => `t:${key}` }) }))
vi.mock('../operationsApi', () => ({ operationsApi }))
vi.mock('../../../stores/toasts', () => ({ useToasts: () => toasts }))
vi.mock('../../../auth/me', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../../auth/me')>()),
  meQueryOptions: { queryKey: ['me'], queryFn: () => Promise.resolve(me.value) },
}))

import { useNarrativeActions } from '../useNarrativeActions'

let mounted: QueryApp<unknown> | undefined

const user = (permissions: number[]): Me =>
  ({ userName: 'a', landlord: false, permissions }) as unknown as Me

function mount() {
  const app = runInQueryApp(() => useNarrativeActions(() => 77))

  mounted = app

  return app
}

beforeEach(() => {
  for (const mock of [...Object.values(operationsApi), ...Object.values(toasts)]) mock.mockReset()

  me.value = user([1])
  operationsApi.narrativeRefreshAvailable.mockResolvedValue({
    available: true,
    queued: false,
    outcome: '',
  })
})

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
  vi.useRealTimers()
})

describe('useNarrativeActions', () => {
  it('lets a user with the cases permission refresh when the server says it is available', async () => {
    const app = mount()
    await settleQueries()

    expect(app.result.mayAct.value).toBe(true)
    expect(app.result.canRefresh.value).toBe(true)
  })

  it('does not ask the server or allow a refresh without the cases permission', async () => {
    me.value = user([5])
    const app = mount()
    await settleQueries()

    expect(app.result.mayAct.value).toBe(false)
    expect(app.result.canRefresh.value).toBe(false)
    expect(operationsApi.narrativeRefreshAvailable).not.toHaveBeenCalled()
  })

  it('does not allow a refresh when the server says it is unavailable', async () => {
    operationsApi.narrativeRefreshAvailable.mockResolvedValue({
      available: false,
      queued: false,
      outcome: '',
    })
    const app = mount()
    await settleQueries()

    expect(app.result.canRefresh.value).toBe(false)
  })

  it('fixes a narrative by id and says so', async () => {
    operationsApi.fixNarrative.mockResolvedValue({})
    const app = mount()
    await settleQueries()

    await app.result.fix.mutateAsync({ id: 5, fixed: true })

    expect(operationsApi.fixNarrative).toHaveBeenCalledWith(5, true)
    expect(toasts.success).toHaveBeenCalledWith('t:caseDetail.notes.narrative.fixedDone')
  })

  it('says it was unfixed when a fix is lifted', async () => {
    operationsApi.fixNarrative.mockResolvedValue({})
    const app = mount()
    await settleQueries()

    await app.result.fix.mutateAsync({ id: 5, fixed: false })

    expect(toasts.success).toHaveBeenCalledWith('t:caseDetail.notes.narrative.unfixedDone')
  })

  it('shows the api error when fixing fails', async () => {
    const failure = new Error('refused')
    operationsApi.fixNarrative.mockRejectedValue(failure)
    const app = mount()
    await settleQueries()

    await expect(app.result.fix.mutateAsync({ id: 5, fixed: true })).rejects.toBe(failure)

    expect(toasts.apiError).toHaveBeenCalledWith(failure)
  })

  it('queues a refresh for the case, tells the user and shows it as refreshing', async () => {
    operationsApi.refreshNarrative.mockResolvedValue({ available: true, queued: true, outcome: '' })
    const app = mount()
    await settleQueries()

    await app.result.refresh.mutateAsync()

    expect(operationsApi.refreshNarrative).toHaveBeenCalledWith(77)
    expect(toasts.info).toHaveBeenCalledWith('t:caseDetail.notes.narrative.refreshQueued')
    expect(app.result.refreshing.value).toBe(true)
  })

  it.each(['fixed', 'busy', 'unavailable'])('explains a %s refusal', async (outcome) => {
    operationsApi.refreshNarrative.mockResolvedValue({ available: true, queued: false, outcome })
    const app = mount()
    await settleQueries()

    await app.result.refresh.mutateAsync()

    expect(toasts.info).toHaveBeenCalledWith(
      `t:caseDetail.notes.narrative.refreshRefused.${outcome}`,
    )
    expect(app.result.refreshing.value).toBe(false)
  })

  it('explains an unknown refusal as unavailable', async () => {
    operationsApi.refreshNarrative.mockResolvedValue({
      available: true,
      queued: false,
      outcome: 'mystery',
    })
    const app = mount()
    await settleQueries()

    await app.result.refresh.mutateAsync()

    expect(toasts.info).toHaveBeenCalledWith(
      't:caseDetail.notes.narrative.refreshRefused.unavailable',
    )
  })

  it('shows the api error when the refresh request fails', async () => {
    const failure = new Error('refused')
    operationsApi.refreshNarrative.mockRejectedValue(failure)
    const app = mount()
    await settleQueries()

    await expect(app.result.refresh.mutateAsync()).rejects.toBe(failure)

    expect(toasts.apiError).toHaveBeenCalledWith(failure)
  })
})
