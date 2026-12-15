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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { useConfirmStore } from '../../stores/confirm'
import { useToastStore } from '../../stores/toasts'
import DefaultProvisionButton from '../DefaultProvisionButton.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

const notProvisioned = {
  areaId: 1,
  provisioned: false,
  provisionedDate: null,
  provisionedUser: null,
  resetDate: null,
  resetUser: null,
  templateCount: 23,
  pristineCount: 0,
  editedCount: 0,
  missingCount: 23,
}

const provisioned = {
  ...notProvisioned,
  provisioned: true,
  provisionedDate: '2026-12-07T09:00:00Z',
  provisionedUser: 'Administrator',
  pristineCount: 20,
  editedCount: 2,
  missingCount: 1,
}

const result = {
  areaId: 1,
  copied: 23,
  replaced: 0,
  kept: 0,
  renamed: 0,
  skipped: 0,
  keptNames: [] as string[],
  renamedNames: [] as string[],
  skippedNames: [] as string[],
}

interface Setup {
  permissions?: number[]
  state?: () => { status: number; body?: unknown }
  provision?: () => { status: number; body?: unknown }
  reset?: () => { status: number; body?: unknown }
  me?: () => { status: number; body?: unknown }
  areaId?: number
}

async function mountButton(setup: Setup = {}): Promise<Harness> {
  api = stubApi([
    [
      'GET',
      /\/api\/Me$/,
      setup.me ?? (() => ({ status: 200, body: { permissions: setup.permissions ?? [93] } })),
    ],
    [
      'GET',
      /\/api\/DefaultProvision\/\d$/,
      setup.state ?? (() => ({ status: 200, body: notProvisioned })),
    ],
    ['POST', /\/Provision$/, setup.provision ?? (() => ({ status: 200, body: result }))],
    ['POST', /\/Reset$/, setup.reset ?? (() => ({ status: 200, body: result }))],
  ])
  harness = await mountWith(DefaultProvisionButton, { areaId: setup.areaId ?? 1 })

  return harness
}

const defaultCalls = (method?: string) =>
  api!.calls.filter(
    (call) => call.path.includes('/api/DefaultProvision') && (!method || call.method === method),
  )

const toasts = () => useToastStore(harness!.pinia).items

async function click(id: string): Promise<void> {
  harness!.byTestId(id)!.click()
  await harness!.settle()
}

async function answer(value: boolean): Promise<void> {
  useConfirmStore(harness!.pinia).answer(value)
  await harness!.settle()
}

describe('DefaultProvisionButton', () => {
  it('renders nothing and asks for nothing without the permission', async () => {
    const page = await mountButton({ permissions: [28, 31] })

    expect(page.root.querySelector('button')).toBeNull()
    expect(defaultCalls()).toHaveLength(0)
  })

  it('renders nothing while the user is still loading', async () => {
    const page = await mountButton({ me: () => ({ status: 500 }) })

    expect(page.root.querySelector('button')).toBeNull()
    expect(defaultCalls()).toHaveLength(0)
  })

  it('offers Provision when the tenant has not been provisioned', async () => {
    const page = await mountButton()

    expect(page.root.querySelectorAll('button')).toHaveLength(1)
    expect(page.byTestId('default-provision-1')!.textContent!.trim()).toBe(
      'Provision default reports',
    )
    expect(page.byTestId('default-reset-1')).toBeNull()
  })

  it('becomes Reset once the tenant is provisioned', async () => {
    const page = await mountButton({ state: () => ({ status: 200, body: provisioned }) })

    expect(page.root.querySelectorAll('button')).toHaveLength(1)
    expect(page.byTestId('default-reset-1')!.textContent!.trim()).toBe('Reset default reports')
    expect(page.byTestId('default-provision-1')).toBeNull()
  })

  it('renders nothing when the state fails and says so once', async () => {
    const page = await mountButton({ state: () => ({ status: 500 }) })

    expect(page.root.querySelector('button')).toBeNull()
    expect(toasts()).toHaveLength(1)
  })

  it('renders nothing while the state is loading', async () => {
    api = stubApi([['GET', /\/api\/Me$/, () => ({ status: 200, body: { permissions: [93] } })]])

    const pending = new Promise<Response>(() => undefined)
    const original = globalThis.fetch

    globalThis.fetch = ((input: RequestInfo | URL, init?: RequestInit) =>
      String(input).includes('/api/DefaultProvision')
        ? pending
        : original(input, init)) as typeof fetch
    harness = await mountWith(DefaultProvisionButton, { areaId: 1 })

    expect(harness.root.querySelector('button')).toBeNull()

    globalThis.fetch = original
  })

  it('provisions with one body-less POST and no confirmation', async () => {
    const page = await mountButton()
    const confirm = useConfirmStore(page.pinia)
    const ask = vi.spyOn(confirm, 'ask')

    await click('default-provision-1')

    const posts = defaultCalls('POST')

    expect(posts).toHaveLength(1)
    expect(posts[0]!.path).toBe('/api/DefaultProvision/1/Provision')
    expect(posts[0]!.body).toBeUndefined()
    expect(ask).not.toHaveBeenCalled()
  })

  it('disables the button while provisioning so a second click sends nothing', async () => {
    let release: () => void = () => undefined
    const gate = new Promise<void>((resolve) => (release = resolve))

    api = stubApi([
      ['GET', /\/api\/Me$/, () => ({ status: 200, body: { permissions: [93] } })],
      ['GET', /\/api\/DefaultProvision\/1$/, () => ({ status: 200, body: notProvisioned })],
    ])

    const stubbed = globalThis.fetch
    let posts = 0

    globalThis.fetch = (async (input: RequestInfo | URL, init?: RequestInit) => {
      if (String(input).endsWith('/Provision')) {
        posts += 1
        await gate

        return new Response(JSON.stringify(result), { status: 200 })
      }

      return stubbed(input, init)
    }) as typeof fetch
    harness = await mountWith(DefaultProvisionButton, { areaId: 1 })

    const button = harness.byTestId('default-provision-1') as HTMLButtonElement

    button.click()
    await harness.settle()

    expect(button.disabled).toBe(true)
    expect(button.getAttribute('aria-busy')).toBe('true')
    expect(button.querySelector('.loading')).not.toBeNull()

    button.click()
    await harness.settle()
    release()
    await harness.settle()

    expect(posts).toBe(1)
    globalThis.fetch = stubbed
  })

  it('reports the count, refreshes the state and the directory after provisioning', async () => {
    const page = await mountButton()
    const invalidate = vi.spyOn(page.client, 'invalidateQueries')

    await click('default-provision-1')

    expect(toasts().map((toast) => toast.text)).toContain('Defaults provisioned: 23.')
    expect(invalidate).toHaveBeenCalledWith({ queryKey: ['defaultProvision', 1] })
    expect(invalidate).toHaveBeenCalledWith({ queryKey: ['visualisation'] })
  })

  it('names the defaults that took another name', async () => {
    await mountButton({
      provision: () => ({
        status: 200,
        body: { ...result, renamed: 1, renamedNames: ['Cases: Registers (default)'] },
      }),
    })
    await click('default-provision-1')

    const info = toasts().find((toast) => toast.kind === 'info')

    expect(info?.text).toContain('Cases: Registers (default)')
  })

  it('shows the conflict and turns into Reset when someone else provisioned first', async () => {
    let calls = 0
    const page = await mountButton({
      state: () => ({ status: 200, body: calls++ === 0 ? notProvisioned : provisioned }),
      provision: () => ({ status: 409, body: 'Already provisioned.' }),
    })

    await click('default-provision-1')
    await page.settle()

    expect(toasts().some((toast) => toast.kind === 'error')).toBe(true)
    expect(page.byTestId('default-reset-1')).not.toBeNull()
  })

  it('shows the forbidden toast and keeps the button when permission was revoked', async () => {
    const page = await mountButton({ provision: () => ({ status: 403 }) })

    await click('default-provision-1')

    expect(toasts().some((toast) => toast.kind === 'error')).toBe(true)
    expect(page.byTestId('default-provision-1')).not.toBeNull()
    expect((page.byTestId('default-provision-1') as HTMLButtonElement).disabled).toBe(false)
  })

  it('refetches the state and asks for confirmation before a reset, with nothing posted yet', async () => {
    const page = await mountButton({ state: () => ({ status: 200, body: provisioned }) })
    const reads = () => defaultCalls('GET').length

    const before = reads()

    await click('default-reset-1')

    const request = useConfirmStore(page.pinia).request

    expect(reads()).toBe(before + 1)
    expect(request?.title).not.toBe('')
    expect(request?.body).not.toBe('')
    expect(request?.confirmLabel).toBe('Reset')
    expect(request?.cancelLabel).toBe('Cancel')
    expect(defaultCalls('POST')).toHaveLength(0)

    await answer(false)
  })

  it('tells the truth in the dialog: the three counts and that edited defaults are kept', async () => {
    const page = await mountButton({ state: () => ({ status: 200, body: provisioned }) })

    await click('default-reset-1')

    const body = useConfirmStore(page.pinia).request!.body

    expect(body).toContain('20')
    expect(body).toContain('2')
    expect(body).toContain('1')
    expect(body).toMatch(/kept as your own/)
    expect(body).toMatch(/Nothing you changed is lost/)

    await answer(false)
  })

  it('posts nothing and says nothing when the dialog is cancelled', async () => {
    const page = await mountButton({ state: () => ({ status: 200, body: provisioned }) })

    await click('default-reset-1')
    await answer(false)

    expect(defaultCalls('POST')).toHaveLength(0)
    expect(toasts()).toHaveLength(0)
    expect((page.byTestId('default-reset-1') as HTMLButtonElement).disabled).toBe(false)
  })

  it('resets once on confirmation and reports replaced and kept', async () => {
    const page = await mountButton({
      state: () => ({ status: 200, body: provisioned }),
      reset: () => ({
        status: 200,
        body: {
          ...result,
          copied: 1,
          replaced: 20,
          kept: 2,
          keptNames: ['A (kept 2026-12-07 10:00)'],
        },
      }),
    })
    const invalidate = vi.spyOn(page.client, 'invalidateQueries')

    await click('default-reset-1')
    await answer(true)

    const posts = defaultCalls('POST')

    expect(posts).toHaveLength(1)
    expect(posts[0]!.path).toBe('/api/DefaultProvision/1/Reset')

    const texts = toasts().map((toast) => toast.text)

    expect(texts).toContain('Reset complete: 20 replaced, 2 kept as your own.')
    expect(texts.some((text) => text.includes('A (kept 2026-12-07 10:00)'))).toBe(true)
    expect(invalidate).toHaveBeenCalledWith({ queryKey: ['defaultProvision', 1] })
    expect(invalidate).toHaveBeenCalledWith({ queryKey: ['visualisation'] })
  })

  it('shows the conflict and refetches the state when the reset is refused as stale', async () => {
    const page = await mountButton({
      state: () => ({ status: 200, body: provisioned }),
      reset: () => ({ status: 409, body: 'Not provisioned.' }),
    })
    const before = defaultCalls('GET').length

    await click('default-reset-1')
    await answer(true)
    await page.settle()

    expect(toasts().some((toast) => toast.kind === 'error')).toBe(true)
    expect(defaultCalls('GET').length).toBeGreaterThan(before + 1)
  })

  it('recovers from a network error on the POST', async () => {
    const page = await mountButton()
    const stubbed = globalThis.fetch

    globalThis.fetch = ((input: RequestInfo | URL, init?: RequestInit) =>
      String(input).endsWith('/Provision')
        ? Promise.reject(new TypeError('network'))
        : stubbed(input, init)) as typeof fetch

    await click('default-provision-1')

    expect(toasts().some((toast) => toast.kind === 'error')).toBe(true)
    expect((page.byTestId('default-provision-1') as HTMLButtonElement).disabled).toBe(false)

    globalThis.fetch = stubbed
  })

  it.each([
    [2, 94, 'Provision default processes', ['service', 'ProcessDefinition']],
    [3, 95, 'Provision default roles', ['service', 'RoleRegistry']],
    [4, 96, 'Provision default working calendar', ['service', 'WorkingCalendar']],
  ])(
    'serves area %i from the table: permission %i, label %s',
    async (areaId, permission, label, family) => {
      const page = await mountButton({ areaId, permissions: [permission] })
      const invalidate = vi.spyOn(page.client, 'invalidateQueries')

      expect(page.byTestId(`default-provision-${areaId}`)!.textContent!.trim()).toBe(label)

      await click(`default-provision-${areaId}`)

      expect(defaultCalls('POST')[0]!.path).toBe(`/api/DefaultProvision/${areaId}/Provision`)
      expect(invalidate).toHaveBeenCalledWith({ queryKey: family })
    },
  )

  it('shows nothing for an area that is not in the table', async () => {
    const page = await mountButton({ areaId: 9 })

    expect(page.root.querySelector('button')).toBeNull()
    expect(defaultCalls()).toHaveLength(0)
  })

  it('is a native button with visible text and logical classes only', async () => {
    const page = await mountButton()
    const button = page.byTestId('default-provision-1') as HTMLButtonElement

    expect(button.tagName).toBe('BUTTON')
    expect(button.type).toBe('button')
    expect(button.textContent!.trim().length).toBeGreaterThan(0)
    expect(button.className).not.toMatch(
      /(^|\s)(ml-|mr-|left-|right-|pl-|pr-|text-left|text-right)/,
    )
  })
})
