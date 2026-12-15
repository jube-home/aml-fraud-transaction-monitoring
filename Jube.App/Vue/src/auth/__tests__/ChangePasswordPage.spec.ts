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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { resetAntiforgeryToken, setApiHandlers } from '../../api/useApi'
import { meQueryOptions } from '../me'
import { sha256Hex } from '../authentication'
import { startAppEvents, stopAppEvents } from '../../events/appEvents'
import ChangePasswordPage from '../../pages/ChangePasswordPage.vue'
import { QueryClient } from '@tanstack/vue-query'

vi.mock('../../api/wire', async (original) => ({
  ...(await original<typeof import('../../api/wire')>()),
  loadWireSchema: () => Promise.resolve(),
  requestShape: () => undefined,
  wireEncryptionKey: () => undefined,
}))

let harness: Harness | undefined
let status = 200
let reply: unknown
let hashed = true
let sent: { body: unknown; headers: Record<string, string> }[] = []
const onUnauthorized = vi.fn<() => void>()

beforeEach(() => {
  status = 200
  reply = undefined
  hashed = true
  sent = []
  onUnauthorized.mockReset()
  setApiHandlers({ onUnauthorized })
  resetAntiforgeryToken()
  vi.stubGlobal(
    'fetch',
    vi.fn<typeof fetch>((input, init) => {
      const url = String(input)
      const json = (code: number, body?: unknown) =>
        Promise.resolve(
          new Response(body === undefined ? null : JSON.stringify(body), { status: code }),
        )

      if (url === '/api/AntiforgeryToken') return json(200, { token: 'token' })
      if (url === '/api/Authentication/Methods') return json(200, { passwordPublicKey: null })
      if (url === '/api/Authentication/WirePasswordHash')
        return json(200, { wirePasswordHash: hashed })

      if (url === '/api/Authentication/ChangePassword') {
        sent.push({
          body: JSON.parse(String(init!.body)),
          headers: init!.headers as Record<string, string>,
        })

        return json(status, reply)
      }

      return json(404)
    }),
  )
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  setApiHandlers({})
  vi.unstubAllGlobals()
})

async function open(canChangePassword = true): Promise<Harness> {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

  client.setQueryDefaults(meQueryOptions.queryKey, { staleTime: Infinity })
  client.setQueryData(meQueryOptions.queryKey, {
    userName: 'alex',
    canChangePassword,
  } as never)

  harness = await mountWith(ChangePasswordPage, {}, [], [], client)
  await harness.settle()

  return harness
}

async function fill(existing: string, next: string, repeat = next): Promise<void> {
  const values = { existing, new: next, repeat }

  for (const [name, value] of Object.entries(values)) {
    const input = harness!.byTestId(`password-change-${name}`) as HTMLInputElement

    input.value = value
    input.dispatchEvent(new Event('input'))
  }

  await harness!.settle()
}

const submit = () => harness!.byTestId('change-password-submit') as HTMLButtonElement

async function send(): Promise<void> {
  submit().click()
  await harness!.settle()
  await harness!.settle()
}

describe('changing your own password', () => {
  it('cannot be submitted until every field is filled', async () => {
    await open()

    expect(submit().disabled).toBe(true)
    await fill('Old-Password-1!', 'New-Password-1!')
    expect(submit().disabled).toBe(false)
  })

  it('protects both passwords as sign-in does and reports success', async () => {
    await open()
    await fill('Old-Password-1!', 'New-Password-1!')
    await send()

    expect(sent).toHaveLength(1)
    expect(sent[0]!.body).toEqual({
      password: await sha256Hex('Old-Password-1!alex'),
      newPassword: await sha256Hex('New-Password-1!alex'),
    })
    expect(sent[0]!.headers['X-XSRF-TOKEN']).toBe('token')
    expect(harness!.byTestId('change-password-done')).not.toBeNull()
    expect((harness!.byTestId('password-change-existing') as HTMLInputElement).value).toBe('')
  })

  it('refuses a repeat that does not match', async () => {
    await open()
    await fill('Old-Password-1!', 'New-Password-1!', 'New-Password-2!')
    await send()

    expect(harness!.byTestId('change-password-problem')?.textContent).toContain('do not match')
    expect(sent).toHaveLength(0)
  })

  it('applies the password rules before hashing', async () => {
    await open()
    await fill('Old-Password-1!', 'short')
    await send()

    expect(harness!.byTestId('change-password-problem')?.textContent).toContain('requirement')
    expect(sent).toHaveLength(0)
  })

  it('treats a refused existing password as an answer, not as an ended session', async () => {
    status = 401
    await open()
    await fill('Wrong-Password-1!', 'New-Password-1!')
    await send()

    expect(harness!.byTestId('change-password-problem')?.textContent).toContain('existing password')
    expect(harness!.byTestId('change-password-problem')?.textContent).toContain(
      'Repeated failed attempts lock the account',
    )
    expect(onUnauthorized).not.toHaveBeenCalled()
  })

  it('shows the rules the server says were broken', async () => {
    hashed = false
    status = 400
    reply = { errors: [{ errorMessage: 'At least 12 characters' }] }
    await open()
    await fill('Old-Password-1!', 'short')
    await send()

    expect(sent[0]!.body).toEqual({ password: 'Old-Password-1!', newPassword: 'short' })
    expect(harness!.byTestId('change-password-problem')?.textContent).toContain(
      'At least 12 characters',
    )
  })

  it('reopens the event stream so the rotated session is not signed out', async () => {
    const streams: { closed: boolean; sentBefore: number }[] = []

    vi.stubGlobal(
      'EventSource',
      class {
        static readonly CLOSED = 2
        readyState = 0
        record = { closed: false, sentBefore: sent.length }

        constructor() {
          streams.push(this.record)
        }

        addEventListener(): void {}

        close(): void {
          this.record.closed = true
        }
      },
    )
    await open()
    startAppEvents({ client: harness!.client, onNotification: vi.fn(), onRevoked: vi.fn() })
    await fill('Old-Password-1!', 'New-Password-1!')
    await send()

    expect(streams).toEqual([
      { closed: true, sentBefore: 0 },
      { closed: false, sentBefore: 1 },
    ])
    stopAppEvents()
  })

  it('offers no form under external authentication', async () => {
    await open(false)

    expect(harness!.byTestId('change-password-unavailable')).not.toBeNull()
    expect(harness!.byTestId('change-password-submit')).toBeNull()
  })
})
