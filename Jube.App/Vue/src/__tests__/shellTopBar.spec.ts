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
import { createPinia } from 'pinia'
import { createMemoryHistory } from 'vue-router'
import { VueQueryPlugin } from '@tanstack/vue-query'
import App from '../App.vue'
import { createAppRouter } from '../router'
import { createI18nInstance, loadLocale } from '../i18n'
import { createQueryClient } from '../api/queryClient'
import { resetAntiforgeryToken, setApiHandlers } from '../api/useApi'
import { activeCommands, clearCommands } from '../hotkeys/commands'
import { helpRequests } from '../hotkeys/dispatcher'
import { installDialogStubs } from '../cases/checklist/__tests__/support'
import { mountVapor, type MountedVapor } from '../test-support/mountVapor'

vi.setConfig({ testTimeout: 90_000 })

let mounted: MountedVapor | undefined
let canChangePassword = true

async function mountApp() {
  const client = createQueryClient()
  const router = createAppRouter(createMemoryHistory(), client)
  const i18n = createI18nInstance()
  await loadLocale(i18n.global, 'en')

  setApiHandlers({})
  await router.push('/sanctions')
  await router.isReady()

  mounted = mountVapor(App, {
    plugins: [createPinia(), router, i18n, [VueQueryPlugin, { queryClient: client }]],
  })
  await vi.waitFor(
    () => expect(mounted!.root.querySelector('[data-testid="widget-launcher"]')).not.toBeNull(),
    { timeout: 60_000 },
  )

  return mounted.root
}

beforeEach(() => {
  installDialogStubs()
  localStorage.clear()
  clearCommands()
  canChangePassword = true
  vi.stubGlobal(
    'fetch',
    vi.fn<typeof fetch>((input) =>
      Promise.resolve(
        String(input).startsWith('/api/Me')
          ? new Response(
              JSON.stringify({
                userName: 'alex',
                landlord: false,
                permissions: [1, 6, 29],
                tenantRegistryId: 1,
                canChangePassword,
                askJoobyInference: true,
                sessionExpiry: null,
              }),
              { status: 200 },
            )
          : new Response(null, { status: 204 }),
      ),
    ),
  )
  vi.stubGlobal(
    'matchMedia',
    vi.fn().mockReturnValue({
      matches: false,
      addEventListener: vi.fn<() => void>(),
      removeEventListener: vi.fn<() => void>(),
    }),
  )
  resetAntiforgeryToken()
})

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
  vi.unstubAllGlobals()
})

describe('the top bar', () => {
  it('puts the assistant after the page name, ahead of the end controls', async () => {
    const root = await mountApp()
    const launcher = root.querySelector('[data-testid="widget-launcher"]')!
    const label = root.querySelector('[data-testid="page-label"]')!

    expect(root.querySelector('.navbar-end')!.contains(launcher)).toBe(false)
    expect(label.compareDocumentPosition(launcher) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  })

  it('has no keyboard button and reaches the shortcuts from the command palette', async () => {
    const root = await mountApp()

    expect(root.querySelector('[data-testid="palette"]')).not.toBeNull()
    expect(root.querySelector('[data-testid="hotkey-help-open"]')).toBeNull()

    const command = activeCommands().find((candidate) => candidate.id === 'shortcuts')!
    const before = helpRequests.value

    expect(command.hotkey).toBe('?')
    command.run()
    expect(helpRequests.value).toBe(before + 1)
  })

  it('offers Change password in the account menu when the server allows it', async () => {
    const root = await mountApp()
    const link = root.querySelector('#account-menu [data-testid="account-change-password"]')

    expect(link?.textContent?.trim()).toBe('Change password')
    expect(link?.getAttribute('href')).toBe('/account/password')
  })

  it('does not offer Change password under external authentication', async () => {
    canChangePassword = false
    const root = await mountApp()

    expect(root.querySelector('#account-menu')?.textContent).toContain('Sign out')
    expect(root.querySelector('[data-testid="account-change-password"]')).toBeNull()
  })
})
