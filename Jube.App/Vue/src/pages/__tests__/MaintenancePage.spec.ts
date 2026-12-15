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
import { createMemoryHistory, createRouter } from 'vue-router'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { notePlatformHold, platformHeld } from '../../platformHold/platformHoldState'
import MaintenancePage from '../MaintenancePage.vue'

vi.mock('../../platformHold/platformHoldApi', async (original) => ({
  ...(await original<typeof import('../../platformHold/platformHoldApi')>()),
  statusRefreshInterval: 40,
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined
let held = true

beforeEach(() => {
  held = true
  notePlatformHold(true)
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  notePlatformHold(false)
})

async function mountAt(location: string) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/maintenance', name: 'maintenance', component: { template: '<div/>' } },
      { path: '/cases', name: 'cases', component: { template: '<div/>' } },
      { path: '/ask-jooby', name: 'askJooby', component: { template: '<div/>' } },
      { path: '/', name: 'login', component: { template: '<div/>' } },
    ],
  })

  await router.push(location)
  await router.isReady()

  api = stubApi([
    ['GET', /^\/api\/PlatformHold\/Status$/, () => ({ status: 200, body: { held } })],
    ['POST', /^\/api\/Authentication\/Logout$/, () => ({ status: 204 })],
  ])
  harness = await mountWith(MaintenancePage, {}, [], [router])

  return router
}

async function until(condition: () => boolean): Promise<void> {
  for (let attempt = 0; attempt < 60 && !condition(); attempt += 1) await harness!.settle()
}

describe('MaintenancePage', () => {
  it('says the platform is in a hold state for maintenance and offers to sign out', async () => {
    await mountAt('/maintenance?redirect=/cases')

    expect(harness!.root.textContent).toContain('The platform is in a hold state for maintenance')
    expect(harness!.byTestId('maintenance-sign-out')).not.toBeNull()
  })

  it('polls the anonymous status and stays while the platform is held', async () => {
    const router = await mountAt('/maintenance?redirect=/cases')

    await harness!.settle()
    await harness!.settle()

    expect(api!.calls.every((call) => call.path === '/api/PlatformHold/Status')).toBe(true)
    expect(api!.calls.length).toBeGreaterThan(1)
    expect(router.currentRoute.value.name).toBe('maintenance')
    expect(platformHeld.value).toBe(true)
  })

  it('returns the user to where they were as soon as the hold is released', async () => {
    const router = await mountAt('/maintenance?redirect=/cases')

    held = false
    await until(() => router.currentRoute.value.name !== 'maintenance')

    expect(router.currentRoute.value.fullPath).toBe('/cases')
    expect(platformHeld.value).toBe(false)
  })

  it('goes home when there is nowhere to return to', async () => {
    const router = await mountAt('/maintenance')

    held = false
    await until(() => router.currentRoute.value.name !== 'maintenance')

    expect(router.currentRoute.value.name).toBe('askJooby')
  })

  it('will not be sent to another site by the address it was given', async () => {
    const router = await mountAt('/maintenance?redirect=//evil.example/x')

    held = false
    await until(() => router.currentRoute.value.name !== 'maintenance')

    expect(router.currentRoute.value.name).toBe('askJooby')
  })

  it('signs out through the open logout endpoint and goes to sign in', async () => {
    const router = await mountAt('/maintenance')

    ;(harness!.byTestId('maintenance-sign-out') as HTMLButtonElement).click()
    await until(() => router.currentRoute.value.name === 'login')

    expect(api!.calls.some((call) => call.path === '/api/Authentication/Logout')).toBe(true)
    expect(router.currentRoute.value.name).toBe('login')
  })
})
