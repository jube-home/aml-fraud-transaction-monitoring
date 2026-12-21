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
import { activeCommands, clearCommands } from '../../hotkeys/commands'
import LoginPage from '../../pages/LoginPage.vue'
import AccountMenu from '../AccountMenu.vue'
import AppLayout from '../AppLayout.vue'

const stub = vi.hoisted(() => async () => {
  const { defineComponent, h } = await import('vue')

  return { default: defineComponent({ render: () => h('span') }) }
})

vi.mock('../../auth/SignInWizard.vue', stub)
vi.mock('../../hotkeys/CommandPalette.vue', stub)
vi.mock('../../hotkeys/HotkeyHost.vue', stub)
vi.mock('../NotificationBell.vue', stub)
vi.mock('../TenantSwitcher.vue', stub)
vi.mock('../ThemeSwitcher.vue', stub)
vi.mock('../LocaleSwitcher.vue', stub)
vi.mock('../../askjooby/JoobyLauncher.vue', stub)
vi.mock('../../askjooby/JoobyWidget.vue', stub)
vi.mock('../../platformHold/usePlatformHoldWatch', () => ({
  usePlatformHoldWatch: () => ({ clear: { value: false } }),
}))
vi.mock('../../events/appEvents', () => ({
  startAppEvents: () => {},
  stopAppEvents: () => {},
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  clearCommands()
  vi.restoreAllMocks()
})

async function mount(component: object, props: Record<string, unknown> = {}) {
  const empty = { render: () => null }
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', name: 'login', component: empty },
      { path: '/ask', name: 'askJooby', component: empty },
    ],
  })

  await router.push('/')
  await router.isReady()

  api = stubApi([['GET', /.*/, () => ({ status: 500 })]])
  harness = await mountWith(component, props, [], [router])
  await harness.settle()
}

const full = 'Jube®. © Jube Holdings Limited 2022 to present.'
const registeredNotice =
  'Jube® is a registered trade mark of Jube Holdings Limited. Cyprus No. 92682, registered 11 January 2023.'

describe('the legal notice', () => {
  it('stands beside the logo in the signed-in shell and is never hidden', async () => {
    await mount(AppLayout)

    const mark = harness!.byTestId('legal-mark')!

    expect(mark.textContent!.trim()).toBe('®')
    expect(mark.getAttribute('title')).toBe(registeredNotice)
    expect(mark.getAttribute('aria-label')).toBe(registeredNotice)
    expect(mark.closest('.navbar-start')).not.toBeNull()
    expect(mark.className).not.toMatch(/hidden|sr-only|invisible/)
  })

  it('carries the copyright in a footer row of its own beneath the page', async () => {
    await mount(AppLayout)

    const footer = harness!.byTestId('shell-footer')!

    expect(footer.querySelector('[data-testid="legal-holder"]')!.textContent!.trim()).toBe(
      '© Jube Holdings Limited 2022 to present',
    )
    expect(footer.className).toMatch(/flex-none/)
    expect(footer.className).not.toMatch(/absolute|fixed|sticky|hidden|sr-only/)
    expect(footer.previousElementSibling!.querySelector('#main')).not.toBeNull()
  })

  it('is written in full on the sign-in page', async () => {
    await mount(LoginPage)

    const notice = harness!.byTestId('legal-notice')!

    expect(notice.textContent!.trim()).toBe(full)
    expect(notice.className).not.toMatch(/hidden|sr-only|invisible/)
  })

  it('sits below the sign-in card on the sign-in page', async () => {
    await mount(LoginPage)

    const notice = harness!.byTestId('legal-notice')!
    const card = harness!.root.querySelector('main .card')!

    expect(card.contains(notice)).toBe(false)
    expect(card.compareDocumentPosition(notice) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  })
})

describe('the documentation link', () => {
  it('has left the top bar and is a command in the palette', async () => {
    const opened = vi.spyOn(window, 'open').mockReturnValue(null)

    await mount(AppLayout)

    expect(harness!.root.querySelector('[popovertarget="resources-menu"]')).toBeNull()

    const command = activeCommands().find((candidate) => candidate.id === 'documentation')!

    expect(command.title).toBe('Documentation')
    command.run()
    expect(opened).toHaveBeenCalledWith('https://www.jube.io', '_blank', 'noopener')
  })

  it('is in the account menu', async () => {
    await mount(AccountMenu, { me: { userName: 'analyst' } })

    const link = harness!.byTestId('account-documentation')!

    expect(link.getAttribute('href')).toBe('https://www.jube.io')
    expect(link.getAttribute('rel')).toBe('noopener')
    expect(link.textContent!.trim()).toBe('Documentation')
  })
})
