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
import { QueryClient } from '@tanstack/vue-query'
import { createMemoryHistory } from 'vue-router'
import { createAppRouter } from '../../router'
import { ApiError } from '../../api/useApi'
import {
  createPlatformHoldHandler,
  heldDestination,
  notePlatformHold,
  onHoldRoute,
  platformHeld,
} from '../platformHoldState'

function clientFor(me: unknown): QueryClient {
  const client = new QueryClient()

  vi.spyOn(client, 'fetchQuery').mockImplementation((() =>
    me instanceof Error ? Promise.reject(me) : Promise.resolve(me)) as never)

  return client
}

afterEach(() => {
  notePlatformHold(false)
  vi.restoreAllMocks()
})

describe('where a held platform sends someone', () => {
  it('sends the landlord to the platform hold page', async () => {
    expect(await heldDestination(clientFor({ landlord: true }), '/cases')).toEqual({
      name: 'adminPlatformHold',
    })
  })

  it('sends everyone else to maintenance and remembers where they were', async () => {
    expect(await heldDestination(clientFor({ landlord: false }), '/cases/12')).toEqual({
      name: 'maintenance',
      query: { redirect: '/cases/12' },
    })
  })

  it('sends someone who is not signed in to sign in', async () => {
    expect(await heldDestination(clientFor(new ApiError(401, undefined)), '/cases')).toEqual({
      name: 'login',
      query: { redirect: '/cases' },
    })
  })

  it('sends someone to maintenance when who they are cannot be read', async () => {
    expect(await heldDestination(clientFor(new ApiError(0, undefined)), '/cases')).toEqual({
      name: 'maintenance',
      query: { redirect: '/cases' },
    })
  })

  it('knows the routes that stay reachable while held', () => {
    for (const name of [
      'adminPlatformHold',
      'adminEnvironmentSettings',
      'adminHubPlatform',
      'maintenance',
      'login',
    ])
      expect(onHoldRoute(name)).toBe(true)

    expect(onHoldRoute('cases')).toBe(false)
    expect(onHoldRoute(undefined)).toBe(false)
  })
})

describe('the platform hold handler', () => {
  async function routerAt(path: string, client: QueryClient) {
    const router = createAppRouter(createMemoryHistory(), client, vi.fn())

    await router.push(path)
    await router.isReady()

    return router
  }

  it('notes the hold and moves a non-landlord from the page they were on to maintenance', async () => {
    const client = clientFor({ landlord: false })
    const router = await routerAt('/cases', client)

    createPlatformHoldHandler(router, client)()

    await vi.waitFor(() => expect(router.currentRoute.value.name).toBe('maintenance'))

    expect(platformHeld.value).toBe(true)
    expect(router.currentRoute.value.query.redirect).toBe('/cases')
  })

  it('moves a landlord to the platform hold page', async () => {
    const client = clientFor({ landlord: true })
    const router = await routerAt('/cases', client)

    createPlatformHoldHandler(router, client)()

    await vi.waitFor(() => expect(router.currentRoute.value.name).toBe('adminHubPlatform'))
  })

  it.each(['adminHubPlatform', 'maintenance', 'login'])(
    'leaves someone on %s where they are',
    async (name) => {
      const client = clientFor({ landlord: false })
      const router = await routerAt('/', client)

      await router.push({ name })
      createPlatformHoldHandler(router, client)()
      await Promise.resolve()

      expect(router.currentRoute.value.name).toBe(name)
      expect(platformHeld.value).toBe(true)
    },
  )
})

describe('the router guard while held', () => {
  async function routerFor(me: unknown) {
    const client = clientFor(me)
    const router = createAppRouter(createMemoryHistory(), client, vi.fn())

    return router
  }

  it('lets a navigation through when the platform is not held', async () => {
    const router = await routerFor({ landlord: false })

    await router.push('/cases')

    expect(router.currentRoute.value.name).toBe('cases')
  })

  it('turns a non-landlord away from every shell page to maintenance', async () => {
    const router = await routerFor({ landlord: false })

    notePlatformHold(true)
    await router.push('/models')

    expect(router.currentRoute.value.name).toBe('maintenance')
    expect(router.currentRoute.value.query.redirect).toBe('/models')
  })

  it('turns a landlord away from every page but the two it needs and the hub', async () => {
    const router = await routerFor({ landlord: true })

    notePlatformHold(true)
    await router.push('/administration/security')

    expect(router.currentRoute.value.name).toBe('adminHubPlatform')

    await router.push('/administration/environment-settings')

    expect(router.currentRoute.value.name).toBe('adminHubPlatform')
    expect(router.currentRoute.value.query.path).toBe('section:environmentSettings')

    await router.push('/administration/hubs/platform')

    expect(router.currentRoute.value.name).toBe('adminHubPlatform')
  })

  it('opens the maintenance page and the sign-in page to anyone', async () => {
    const router = await routerFor({ landlord: false })

    notePlatformHold(true)
    await router.push('/maintenance')

    expect(router.currentRoute.value.name).toBe('maintenance')

    await router.push('/login')

    expect(router.currentRoute.value.name).toBe('login')
  })
})
