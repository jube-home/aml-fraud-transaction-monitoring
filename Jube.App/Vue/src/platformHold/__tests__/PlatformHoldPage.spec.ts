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
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import PlatformHoldPage from '../PlatformHoldPage.vue'
import { notePlatformHold, platformHeld } from '../platformHoldState'

const me = vi.fn<() => Promise<unknown>>()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-platform-hold-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `platform-hold-${action}-action-${row.instance}`,
  ),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

function node(instance: string, quiesced: boolean) {
  return {
    instance,
    reportedDate: '2026-11-27T10:00:00Z',
    appliedVersion: 3,
    held: true,
    invokeInFlight: quiesced ? 0 : 4,
    jobsRunning: 0,
    requestsInFlight: 0,
    quiesced,
    stopped: false,
    notResponding: false,
  }
}

function state(patch: object = {}) {
  return {
    held: false,
    reason: null,
    version: 2,
    updatedDate: '2026-11-27T09:00:00Z',
    updatedUser: 'Administrator',
    nodes: [node('node-1', true)],
    ...patch,
  }
}

let current = state()

beforeEach(() => {
  installDialogStubs()
  current = state()
  notePlatformHold(false)
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

function routes(put?: (body: unknown) => { status: number; body?: unknown }): StubRoute[] {
  return [
    ['GET', /^\/api\/PlatformHold$/, () => ({ status: 200, body: current })],
    [
      'PUT',
      /^\/api\/PlatformHold$/,
      (call) => {
        if (put) return put(call.body)

        const request = call.body as { held: boolean; reason: string | null }

        current = state({
          held: request.held,
          reason: request.reason,
          version: current.version + 1,
        })

        return { status: 200, body: current }
      },
    ],
  ]
}

async function mount(landlord = true) {
  me.mockResolvedValue({ userName: 'x', permissions: [], landlord })
  harness = await mountWith(PlatformHoldPage, {})
  await harness.settle()
}

async function type(testId: string, text: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLTextAreaElement

  element.value = text
  element.dispatchEvent(new Event('input'))
  await harness!.settle()
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('PlatformHoldPage', () => {
  it('denies anyone who is not the landlord and asks the server for nothing', async () => {
    api = stubApi(routes())
    await mount(false)

    expect(harness!.byTestId('platform-hold-denied')).not.toBeNull()
    expect(harness!.byTestId('platform-hold-state')).toBeNull()
    expect(api.calls).toEqual([])
  })

  it('shows a running platform with who last changed it and no way to release', async () => {
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('platform-hold-state')!.textContent).toContain('Running')
    expect(harness!.byTestId('platform-hold-user')!.textContent).toContain('Administrator')
    expect(harness!.byTestId('platform-hold-release')).toBeNull()
    expect(harness!.byTestId('platform-hold-reason-input')).not.toBeNull()
    expect(platformHeld.value).toBe(false)
  })

  it('does not let the platform be held without a reason', async () => {
    api = stubApi(routes())
    await mount()

    expect((harness!.byTestId('platform-hold-hold') as HTMLButtonElement).disabled).toBe(true)

    await type('platform-hold-reason-input', 'Moving the database')

    expect((harness!.byTestId('platform-hold-hold') as HTMLButtonElement).disabled).toBe(false)
  })

  it('holds with the reason and the version it read, then shows the platform held', async () => {
    api = stubApi(routes())
    await mount()
    await type('platform-hold-reason-input', '  Moving the database  ')
    await click('platform-hold-hold')

    expect(api.calls.find((call) => call.method === 'PUT')!.body).toEqual({
      held: true,
      reason: 'Moving the database',
      version: 2,
    })
    expect(harness!.byTestId('platform-hold-state')!.textContent).toContain('Held')
    expect(harness!.byTestId('platform-hold-reason')!.textContent).toContain('Moving the database')
    expect(harness!.byTestId('platform-hold-release')).not.toBeNull()
    expect(harness!.byTestId('platform-hold-reason-input')).toBeNull()
    expect(platformHeld.value).toBe(true)
  })

  it('releases and keeps the reason it was held for', async () => {
    current = state({ held: true, reason: 'Moving the database', version: 3 })
    api = stubApi(routes())
    await mount()

    expect(platformHeld.value).toBe(true)

    await click('platform-hold-release')

    expect(api.calls.find((call) => call.method === 'PUT')!.body).toEqual({
      held: false,
      reason: 'Moving the database',
      version: 3,
    })
    expect(harness!.byTestId('platform-hold-state')!.textContent).toContain('Running')
    expect(platformHeld.value).toBe(false)
  })

  it('says it is safe to migrate when held and every node is quiesced', async () => {
    current = state({ held: true, reason: 'x', nodes: [node('a', true), node('b', true)] })
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('platform-hold-safe')).not.toBeNull()
    expect(harness!.byTestId('platform-hold-waiting')).toBeNull()
    expect(harness!.byTestId('grid-row-a')).not.toBeNull()
    expect(harness!.byTestId('grid-row-b')).not.toBeNull()
  })

  it('says how many nodes are still working while any node is not quiesced', async () => {
    current = state({ held: true, reason: 'x', nodes: [node('a', true), node('b', false)] })
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('platform-hold-safe')).toBeNull()
    expect(harness!.byTestId('platform-hold-waiting')!.textContent).toContain('1 of 2')
  })

  it('does not count a stopped node or a node that is not responding, and says so', async () => {
    current = state({
      held: true,
      reason: 'x',
      nodes: [
        node('a', true),
        { ...node('b', false), stopped: true },
        { ...node('c', false), notResponding: true },
      ],
    })
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('platform-hold-safe')).not.toBeNull()
    expect(harness!.byTestId('platform-hold-waiting')).toBeNull()
    expect(harness!.byTestId('platform-hold-ignored')!.textContent).toContain('2 nodes')
    expect(harness!.byTestId('grid-row-b')).not.toBeNull()
    expect(harness!.byTestId('grid-row-c')).not.toBeNull()
  })

  it('says no live node is reporting when every node is stopped', async () => {
    current = state({
      held: true,
      reason: 'x',
      nodes: [{ ...node('a', true), stopped: true }],
    })
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('platform-hold-safe')).toBeNull()
    expect(harness!.byTestId('platform-hold-no-live')).not.toBeNull()
  })

  it('does not call a released platform safe', async () => {
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('platform-hold-safe')).toBeNull()
    expect(harness!.byTestId('platform-hold-waiting')).toBeNull()
  })

  it('says so when no node has reported', async () => {
    current = state({ nodes: [] })
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('platform-hold-no-nodes')).not.toBeNull()
  })

  it('shows the latest state and a warning when someone else changed the hold first', async () => {
    api = stubApi(
      routes(() => {
        current = state({ held: true, reason: 'Someone else', version: 5 })

        return { status: 409, body: 'conflict' }
      }),
    )
    await mount()
    await type('platform-hold-reason-input', 'Mine')
    await click('platform-hold-hold')

    expect(harness!.byTestId('platform-hold-conflict')).not.toBeNull()
    expect(harness!.byTestId('platform-hold-reason')!.textContent).toContain('Someone else')
  })

  it('shows the reasons the server gave when it refuses the request', async () => {
    api = stubApi(
      routes(() => ({
        status: 400,
        body: { errors: [{ propertyName: 'Reason', errorMessage: 'A reason is needed.' }] },
      })),
    )
    await mount()
    await type('platform-hold-reason-input', 'x')
    await click('platform-hold-hold')

    expect(harness!.byTestId('platform-hold-reasons')!.textContent).toContain('A reason is needed.')
  })

  it('says it could not be read when the server fails', async () => {
    api = stubApi([['GET', /^\/api\/PlatformHold$/, () => ({ status: 500 })]])
    await mount()

    expect(harness!.byTestId('platform-hold-failed')).not.toBeNull()
  })
})
