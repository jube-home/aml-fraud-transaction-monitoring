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
import { createMemoryHistory, createRouter } from 'vue-router'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { notePlatformHold, platformHeld } from '../../platformHold/platformHoldState'
import LoginPage from '../LoginPage.vue'

vi.mock('../../auth/SignInWizard.vue', async () => {
  const { defineComponent, h } = await import('vue')

  return {
    default: defineComponent({ render: () => h('div', { 'data-testid': 'sign-in-wizard-stub' }) }),
  }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  notePlatformHold(false)
})

async function mountLogin(status: { status: number; body?: unknown }) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', name: 'login', component: { template: '<div/>' } }],
  })

  await router.push('/')
  await router.isReady()

  api = stubApi([['GET', /^\/api\/PlatformHold\/Status$/, () => status]])
  harness = await mountWith(LoginPage, {}, [], [router])
  await harness.settle()
}

describe('the sign-in page and the platform hold', () => {
  it('shows a notice when the platform is held, and still shows the sign-in', async () => {
    await mountLogin({ status: 200, body: { held: true } })

    expect(harness!.byTestId('login-platform-hold')!.textContent).toContain(
      'hold state for maintenance',
    )
    expect(harness!.byTestId('sign-in-wizard-stub')).not.toBeNull()
    expect(platformHeld.value).toBe(true)
  })

  it('shows no notice when the platform is running and clears the client state', async () => {
    notePlatformHold(true)
    await mountLogin({ status: 200, body: { held: false } })

    expect(harness!.byTestId('login-platform-hold')).toBeNull()
    expect(platformHeld.value).toBe(false)
  })

  it('shows no notice, and leaves the sign-in alone, when the status cannot be read', async () => {
    await mountLogin({ status: 500 })

    expect(harness!.byTestId('login-platform-hold')).toBeNull()
    expect(harness!.byTestId('sign-in-wizard-stub')).not.toBeNull()
  })
})
