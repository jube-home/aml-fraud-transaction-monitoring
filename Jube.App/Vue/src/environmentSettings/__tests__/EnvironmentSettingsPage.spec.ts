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
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import {
  decodeEnvironmentSettingAddress,
  encodeEnvironmentSettingAddress,
} from '../environmentSettingsApi'
import EnvironmentSettingsPage from '../EnvironmentSettingsPage.vue'

const me = vi.fn<() => Promise<unknown>>()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-environment-settings-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `environment-settings-${action}-action-${row.key}`,
  ),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

function setting(key: string, patch: object = {}) {
  return {
    guid: `0a000000-0000-4000-8000-${key.length.toString().padStart(12, '0')}`,
    instance: 'node-1',
    key,
    value: 'Host=db;Password=[@DbPassword@]',
    sourceId: 2,
    overrideValue: null,
    reportedDate: '2026-11-27T10:00:00Z',
    version: 0,
    updatedDate: null,
    updatedUser: null,
    ...patch,
  }
}

let rows = fresh()

function fresh() {
  return [
    setting('ConnectionString'),
    setting('RespConnectionString', { sourceId: 3, overrideValue: 'host:6379', version: 2 }),
  ]
}

beforeEach(() => {
  installDialogStubs()
  rows = fresh()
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
    [
      'GET',
      /^\/api\/EnvironmentSetting\/Instances$/,
      () => ({
        status: 200,
        body: [
          {
            instance: 'node-1',
            reportedDate: '2026-11-27T10:00:00Z',
            settingCount: 2,
            overrideCount: 1,
          },
          {
            instance: 'node-2',
            reportedDate: '2026-11-27T10:00:00Z',
            settingCount: 2,
            overrideCount: 0,
          },
        ],
      }),
    ],
    ['GET', /^\/api\/EnvironmentSetting\?instance=node-1$/, () => ({ status: 200, body: rows })],
    [
      'GET',
      /^\/api\/EnvironmentSetting\?instance=node-2$/,
      () => ({ status: 200, body: rows.map((row) => ({ ...row, instance: 'node-2' })) }),
    ],
    [
      'PUT',
      /^\/api\/EnvironmentSetting$/,
      (call) => (put ? put(call.body) : { status: 200, body: rows[0] }),
    ],
  ]
}

async function mount(landlord = true) {
  me.mockResolvedValue({ userName: 'x', permissions: [], landlord })
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: { template: '<div />' } }],
  })

  await router.push('/')
  harness = await mountWith(EnvironmentSettingsPage, {}, [], [router])
  await harness.settle()
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(testId: string, text: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLTextAreaElement

  element.value = text
  element.dispatchEvent(new Event('input'))
  await harness!.settle()
}

describe('EnvironmentSettingsPage', () => {
  it('denies anyone who is not the landlord and asks the server for nothing', async () => {
    api = stubApi(routes())
    await mount(false)

    expect(harness!.byTestId('environment-settings-denied')).not.toBeNull()
    expect(api.calls).toEqual([])
  })

  it('lists the instances and the settings of the first, every value as configured', async () => {
    api = stubApi(routes())
    await mount()

    const instance = harness!.byTestId('environment-settings-instance') as HTMLSelectElement

    expect(instance.options.length).toBe(2)
    expect(instance.value).toBe('node-1')
    expect(harness!.byTestId('grid-row-ConnectionString')!.textContent).toContain(
      'Host=db;Password=[@DbPassword@]',
    )
    expect(harness!.byTestId('grid-row-RespConnectionString')).not.toBeNull()
  })

  it('shows the settings of the instance that is chosen', async () => {
    api = stubApi(routes())
    await mount()

    const instance = harness!.byTestId('environment-settings-instance') as HTMLSelectElement

    instance.value = 'node-2'
    instance.dispatchEvent(new Event('change'))
    await harness!.settle()

    expect(api.calls.some((call) => call.path.endsWith('?instance=node-2'))).toBe(true)
  })

  it('says so when no instance has reported', async () => {
    api = stubApi([
      ['GET', /^\/api\/EnvironmentSetting\/Instances$/, () => ({ status: 200, body: [] })],
    ])
    await mount()

    expect(harness!.byTestId('environment-settings-empty')).not.toBeNull()
  })

  it('says it could not be read when the server fails', async () => {
    api = stubApi([['GET', /^\/api\/EnvironmentSetting\/Instances$/, () => ({ status: 500 })]])
    await mount()

    expect(harness!.byTestId('environment-settings-failed')).not.toBeNull()
  })

  it('sets an override for the instance with the version it read', async () => {
    api = stubApi(routes())
    await mount()
    await click('environment-settings-edit-action-ConnectionString')
    await type('environment-setting-input', 'Host=new')
    await click('environment-setting-save')

    expect(api.calls.find((call) => call.method === 'PUT')!.body).toEqual({
      instance: 'node-1',
      key: 'ConnectionString',
      overrideValue: 'Host=new',
      allInstances: false,
      version: 0,
    })
    expect(harness!.byTestId('environment-setting-input')).toBeNull()
  })

  it('applies an override to every instance when asked', async () => {
    api = stubApi(routes())
    await mount()
    await click('environment-settings-edit-action-ConnectionString')
    await type('environment-setting-input', 'Host=new')
    await click('environment-setting-all')
    await click('environment-setting-save')

    expect(
      (api.calls.find((call) => call.method === 'PUT')!.body as { allInstances: boolean })
        .allInstances,
    ).toBe(true)
  })

  it('does not offer to save an empty override, and clears one only where there is one', async () => {
    api = stubApi(routes())
    await mount()
    await click('environment-settings-edit-action-ConnectionString')

    expect((harness!.byTestId('environment-setting-save') as HTMLButtonElement).disabled).toBe(true)
    expect((harness!.byTestId('environment-setting-clear') as HTMLButtonElement).disabled).toBe(
      true,
    )

    await click('environment-setting-close')
    await click('environment-settings-edit-action-RespConnectionString')

    expect((harness!.byTestId('environment-setting-input') as HTMLTextAreaElement).value).toBe(
      'host:6379',
    )
    expect((harness!.byTestId('environment-setting-clear') as HTMLButtonElement).disabled).toBe(
      false,
    )
  })

  it('opens a setting as a record of its own and returns to the list on close', async () => {
    api = stubApi(routes())
    await mount()
    await click('environment-settings-edit-action-ConnectionString')

    expect(harness!.byTestId('beat-setting')).not.toBeNull()
    expect(harness!.byTestId('environment-settings-table')).toBeNull()

    await click('environment-setting-close')

    expect(harness!.byTestId('beat-setting')).toBeNull()
    expect(harness!.byTestId('environment-settings-table')).not.toBeNull()
  })

  it('clears an override by sending no value', async () => {
    api = stubApi(routes())
    await mount()
    await click('environment-settings-edit-action-RespConnectionString')
    await click('environment-setting-clear')

    expect(api.calls.find((call) => call.method === 'PUT')!.body).toEqual({
      instance: 'node-1',
      key: 'RespConnectionString',
      overrideValue: null,
      allInstances: false,
      version: 2,
    })
  })

  it('keeps the editor open and says why when the server refuses the override', async () => {
    api = stubApi(
      routes(() => ({
        status: 400,
        body: { errors: [{ propertyName: 'Key', errorMessage: 'That setting is not known.' }] },
      })),
    )
    await mount()
    await click('environment-settings-edit-action-ConnectionString')
    await type('environment-setting-input', 'x')
    await click('environment-setting-save')

    expect(harness!.byTestId('environment-setting-reasons')!.textContent).toContain(
      'That setting is not known.',
    )
    expect(harness!.byTestId('environment-setting-input')).not.toBeNull()
  })

  it('says the override changed under the landlord on a version conflict', async () => {
    api = stubApi(routes(() => ({ status: 409, body: 'conflict' })))
    await mount()
    await click('environment-settings-edit-action-ConnectionString')
    await type('environment-setting-input', 'x')
    await click('environment-setting-save')

    expect(harness!.byTestId('environment-setting-reasons')!.textContent).toContain(
      'Someone else changed this override',
    )
  })
})

describe('environment setting address', () => {
  it('round trips an instance and key, and falls back to the list', () => {
    const address = { kind: 'setting' as const, instance: 'node:1', key: 'ConnectionString' }

    expect(decodeEnvironmentSettingAddress(encodeEnvironmentSettingAddress(address))).toEqual(
      address,
    )
    expect(decodeEnvironmentSettingAddress('setting:%:x')).toEqual({ kind: 'list' })
    expect(decodeEnvironmentSettingAddress(undefined)).toEqual({ kind: 'list' })
  })
})
