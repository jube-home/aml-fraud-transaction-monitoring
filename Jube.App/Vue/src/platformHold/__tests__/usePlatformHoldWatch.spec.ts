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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { h } from 'vue'
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createMemoryHistory, createRouter } from 'vue-router'
import { stubApi } from '../../cases/checklist/__tests__/support'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { notePlatformHold, platformHeld } from '../platformHoldState'
import { usePlatformHoldWatch } from '../usePlatformHoldWatch'

const me = vi.fn<() => Promise<unknown>>()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-platform-hold-watch-test'], queryFn: () => me() },
}))

let hosted: HostedSetup<unknown> | undefined
let api: ReturnType<typeof stubApi> | undefined
let refreshed: ReturnType<typeof vi.spyOn> | undefined

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
  api?.restore()
  api = undefined
  notePlatformHold(false)
})

async function mountAt(held: boolean, landlord: boolean, location: string) {
  me.mockResolvedValue({ userName: 'x', permissions: [], landlord })

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/cases', name: 'cases', component: { render: () => h('div') } },
      { path: '/maintenance', name: 'maintenance', component: { render: () => h('div') } },
      {
        path: '/administration/platform-hold',
        name: 'adminPlatformHold',
        component: { render: () => h('div') },
      },
    ],
  })

  await router.push(location)
  await router.isReady()

  api = stubApi([['GET', /^\/api\/PlatformHold\/Status$/, () => ({ status: 200, body: { held } })]])

  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

  refreshed = vi.spyOn(client, 'invalidateQueries')

  hosted = runInApp(
    () => usePlatformHoldWatch(),
    [router, [VueQueryPlugin, { queryClient: client }]],
  )

  await new Promise((resolve) => setTimeout(resolve, 50))

  return router
}

describe('usePlatformHoldWatch', () => {
  it('does nothing while the platform is running', async () => {
    const router = await mountAt(false, false, '/cases')

    expect(platformHeld.value).toBe(false)
    expect(router.currentRoute.value.name).toBe('cases')
  })

  it('moves a user to maintenance when the status says held', async () => {
    const router = await mountAt(true, false, '/cases')

    await vi.waitFor(() => expect(router.currentRoute.value.name).toBe('maintenance'))

    expect(platformHeld.value).toBe(true)
  })

  it('moves a landlord to the platform hold page', async () => {
    const router = await mountAt(true, true, '/cases')

    await vi.waitFor(() => expect(router.currentRoute.value.name).toBe('adminPlatformHold'))
  })

  it('clears the held state when the status says running, so the menu returns', async () => {
    notePlatformHold(true)
    await mountAt(false, true, '/administration/platform-hold')

    expect(platformHeld.value).toBe(false)
    expect(refreshed).toHaveBeenCalled()
  })

  it('refetches every query when the hold is released, so the menu and what it rests on are read again', async () => {
    await mountAt(false, true, '/administration/platform-hold')

    notePlatformHold(true)
    await new Promise((resolve) => setTimeout(resolve, 20))
    expect(refreshed).not.toHaveBeenCalled()

    notePlatformHold(false)

    await vi.waitFor(() => expect(refreshed).toHaveBeenCalledTimes(1))
  })

  it('does not refetch when a hold is applied', async () => {
    await mountAt(false, true, '/administration/platform-hold')

    notePlatformHold(true)
    await new Promise((resolve) => setTimeout(resolve, 20))

    expect(refreshed).not.toHaveBeenCalled()
  })
})
