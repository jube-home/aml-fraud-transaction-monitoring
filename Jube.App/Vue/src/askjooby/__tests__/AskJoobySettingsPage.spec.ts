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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import {
  draftIssue,
  groupByCategory,
  isOverridden,
  matchesFilter,
  type AskJoobySetting,
  type AskJoobySettingList,
} from '../askJoobySettingsApi'
import AskJoobySettingsPage from '../AskJoobySettingsPage.vue'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-askjooby-settings-test'], queryFn: () => me() },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

function setting(patch: Partial<AskJoobySetting> = {}): AskJoobySetting {
  return {
    key: 'AskJoobyRootWallClockSeconds',
    categoryId: 1,
    label: 'Time allowed for one turn',
    description: 'The longest a single message may take.',
    typeId: 1,
    unit: 'seconds',
    min: '10',
    max: '3600',
    default: '600',
    effectiveValue: '600',
    source: 'Default',
    tenantValue: null,
    globalValue: null,
    environmentValue: null,
    overrideModeId: 2,
    restartRequired: false,
    secret: false,
    isSet: false,
    version: 0,
    latestVersion: 0,
    note: 'None',
    editable: true,
    ceiling: null,
    ...patch,
  }
}

const wall = setting()
const topK = setting({
  key: 'AskJoobyRagTopK',
  categoryId: 2,
  label: 'Documents returned',
  min: '1',
  max: '20',
  default: '3',
  effectiveValue: '7',
  source: 'Global',
  globalValue: '7',
  version: 2,
  latestVersion: 2,
  overrideModeId: 3,
  unit: 'documents',
})
const apiKey = setting({
  key: 'AskJoobyApiKey',
  categoryId: 8,
  label: 'Chat model key',
  typeId: 4,
  min: null,
  max: null,
  unit: '',
  default: null,
  effectiveValue: null,
  source: 'Environment',
  secret: true,
  isSet: true,
  overrideModeId: 4,
  restartRequired: true,
  editable: false,
})
const model = setting({
  key: 'AskJoobyModel',
  categoryId: 8,
  label: 'Chat model',
  typeId: 4,
  min: null,
  max: null,
  unit: '',
  default: 'deepseek-v4.1-flash',
  effectiveValue: 'deepseek-v4.1-flash',
  overrideModeId: 4,
  restartRequired: true,
  editable: false,
})

function list(patch: Partial<AskJoobySettingList> = {}): AskJoobySettingList {
  return {
    scope: 'Global',
    tenantRegistryId: null,
    canWrite: true,
    landlord: false,
    cacheSeconds: 30,
    settings: [wall, topK, apiKey, model],
    ...patch,
  }
}

function routes(body: AskJoobySettingList = list(), extra: StubRoute[] = []): StubRoute[] {
  return [
    ...extra,
    ['GET', /\/api\/AskJoobySetting(\/ByTenantRegistryId\/\d+)?$/, () => ({ status: 200, body })],
  ]
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const input = harness!.byTestId(testId) as HTMLInputElement

  expect(input, testId).not.toBeNull()
  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

describe('AskJoobySettingsPage', () => {
  it('denies someone without permission 87 or 88 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(harness.byTestId('settings-denied')).not.toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/AskJoobySetting'))).toEqual([])
  })

  it('shows each setting in its category with its source chip, the overridden dot and the differ count', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(harness.byTestId('settings-group-TurnLimits')).not.toBeNull()
    expect(harness.byTestId('settings-group-Retrieval')).not.toBeNull()
    expect(harness.byTestId('settings-source-AskJoobyRootWallClockSeconds')?.textContent).toContain(
      'Default',
    )
    expect(harness.byTestId('settings-source-AskJoobyRagTopK')?.textContent).toContain(
      'Every tenant',
    )
    expect(harness.byTestId('settings-dot-AskJoobyRagTopK')).not.toBeNull()
    expect(harness.byTestId('settings-dot-AskJoobyRootWallClockSeconds')).toBeNull()
    expect(harness.byTestId('settings-differ')?.textContent).toContain('1')
    expect(harness.byTestId('settings-scope')?.textContent).toContain('30 seconds')
  })

  it('shows a secret only as set, never its value, and marks environment settings as locked and needing a restart', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(harness.byTestId('settings-value-AskJoobyApiKey')?.textContent).toContain(
      'set (never shown)',
    )
    expect(harness.byTestId('settings-lock-AskJoobyApiKey')).not.toBeNull()
    expect(harness.byTestId('settings-restart-AskJoobyModel')).not.toBeNull()
    expect(harness.byTestId('settings-input-AskJoobyModel')).toBeNull()
    expect(harness.byTestId('settings-value-AskJoobyModel')?.textContent).toContain(
      'deepseek-v4.1-flash',
    )
  })

  it('filters by name, label or description', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(AskJoobySettingsPage, {})

    await type('settings-filter', 'documents')

    expect(harness.byTestId('settings-row-AskJoobyRagTopK')).not.toBeNull()
    expect(harness.byTestId('settings-row-AskJoobyRootWallClockSeconds')).toBeNull()
  })

  it('saves the typed value with the note and the version the editor saw', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(
      routes(list(), [
        ['PUT', /\/api\/AskJoobySetting\/AskJoobyRagTopK$/, () => ({ status: 200, body: topK })],
      ]),
    )
    harness = await mountWith(AskJoobySettingsPage, {})

    await type('settings-input-AskJoobyRagTopK', '9')
    await type('settings-note-input-AskJoobyRagTopK', 'try nine')
    await click('settings-save-AskJoobyRagTopK')

    const put = api.calls.find((c) => c.method === 'PUT')

    expect(put?.body).toEqual({ value: '9', changeNote: 'try nine', expectedVersion: 2 })
  })

  it('refuses locally a value outside the range, zero, and a tenant value above the ceiling, without calling the server', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    const tenantList = list({
      scope: 'Tenant',
      tenantRegistryId: 5,
      settings: [
        setting({
          ceiling: '200',
          effectiveValue: '200',
          source: 'Global',
          globalValue: '200',
          version: 1,
          latestVersion: 1,
        }),
      ],
    })
    api = stubApi(routes(tenantList))
    harness = await mountWith(AskJoobySettingsPage, {})

    await type('settings-input-AskJoobyRootWallClockSeconds', '0')
    await click('settings-save-AskJoobyRootWallClockSeconds')

    expect(harness.byTestId('settings-issue-AskJoobyRootWallClockSeconds')?.textContent).toContain(
      'Zero does not mean unlimited',
    )

    await type('settings-input-AskJoobyRootWallClockSeconds', '300')
    await click('settings-save-AskJoobyRootWallClockSeconds')

    expect(harness.byTestId('settings-issue-AskJoobyRootWallClockSeconds')?.textContent).toContain(
      'cannot be above 200',
    )
    expect(api.calls.some((c) => c.method === 'PUT')).toBe(false)
  })

  it('shows the ceiling on a tenant view', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(
      routes(
        list({ scope: 'Tenant', tenantRegistryId: 5, settings: [setting({ ceiling: '600' })] }),
      ),
    )
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(
      harness.byTestId('settings-ceiling-AskJoobyRootWallClockSeconds')?.textContent,
    ).toContain('600')
    expect(harness.byTestId('settings-scope')?.textContent).toContain('tenant 5')
  })

  it('shows the server refusal text beside the setting when a save is rejected', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(
      routes(list(), [
        [
          'PUT',
          /\/api\/AskJoobySetting\/AskJoobyRagTopK$/,
          () => ({
            status: 400,
            body: {
              errors: [
                { propertyName: 'Value', errorMessage: 'A tenant may only tighten this limit.' },
              ],
            },
          }),
        ],
      ]),
    )
    harness = await mountWith(AskJoobySettingsPage, {})

    await type('settings-input-AskJoobyRagTopK', '9')
    await click('settings-save-AskJoobyRagTopK')

    expect(harness.byTestId('settings-error-AskJoobyRagTopK')?.textContent).toContain(
      'only tighten',
    )
  })

  it('offers reset only for an overridden setting and posts it with the latest version', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(
      routes(list(), [
        [
          'POST',
          /\/api\/AskJoobySetting\/AskJoobyRagTopK\/Reset$/,
          () => ({ status: 200, body: topK }),
        ],
      ]),
    )
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(harness.byTestId('settings-reset-AskJoobyRootWallClockSeconds')).toBeNull()

    await click('settings-reset-AskJoobyRagTopK')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toEqual({
      changeNote: '',
      expectedVersion: 2,
    })
  })

  it('opens the version history and reverts to an earlier value', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(
      routes(list(), [
        [
          'GET',
          /\/api\/AskJoobySetting\/AskJoobyRagTopK\/Versions$/,
          () => ({
            status: 200,
            body: [
              {
                version: 2,
                actionId: 1,
                value: '7',
                revertedFromVersion: null,
                changeNote: 'wider',
                createdUser: 'ann',
                createdDate: '2026-11-19T10:00:00Z',
              },
              {
                version: 1,
                actionId: 1,
                value: '4',
                revertedFromVersion: null,
                changeNote: null,
                createdUser: 'ann',
                createdDate: '2026-11-18T10:00:00Z',
              },
            ],
          }),
        ],
        [
          'POST',
          /\/api\/AskJoobySetting\/AskJoobyRagTopK\/Revert$/,
          () => ({ status: 200, body: topK }),
        ],
      ]),
    )
    harness = await mountWith(AskJoobySettingsPage, {})

    await click('settings-history-AskJoobyRagTopK')

    expect(harness.byTestId('settings-version-AskJoobyRagTopK-2')?.textContent).toContain('wider')
    expect(harness.byTestId('settings-version-AskJoobyRagTopK-1')?.textContent).toContain('4')

    await click('settings-revert-AskJoobyRagTopK-1')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toEqual({
      version: 1,
      changeNote: '',
      expectedVersion: 2,
    })
  })

  it('shows a read only view without edit controls to someone with permission 87 only', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [87], landlord: false })
    api = stubApi(
      routes(list({ canWrite: false, settings: [setting({ editable: false }), model] })),
    )
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(harness.byTestId('settings-row-AskJoobyRootWallClockSeconds')).not.toBeNull()
    expect(harness.byTestId('settings-input-AskJoobyRootWallClockSeconds')).toBeNull()
    expect(harness.byTestId('settings-save-AskJoobyRootWallClockSeconds')).toBeNull()
  })

  it('lets a landlord pick a tenant and asks for that tenant only', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: true })
    api = stubApi(routes(list({ landlord: true })))
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(harness.byTestId('settings-tenant')).not.toBeNull()

    await type('settings-tenant', '12')

    expect(api.calls.some((c) => c.path === '/api/AskJoobySetting/ByTenantRegistryId/12')).toBe(
      true,
    )
  })

  it('does not show the tenant box to anyone but a landlord', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(harness.byTestId('settings-tenant')).toBeNull()
  })

  it('flags a stored value that is ignored', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [88], landlord: false })
    api = stubApi(routes(list({ settings: [setting({ note: 'InvalidIgnored' })] })))
    harness = await mountWith(AskJoobySettingsPage, {})

    expect(harness.byTestId('settings-note-AskJoobyRootWallClockSeconds')?.textContent).toContain(
      'ignored',
    )
  })
})

describe('askJoobySettingsApi helpers', () => {
  it('groups by category in catalogue order and drops empty groups', () => {
    expect(groupByCategory([topK, wall]).map((g) => g.category)).toEqual([
      'TurnLimits',
      'Retrieval',
    ])
  })

  it('knows an override from a default and an environment value', () => {
    expect(isOverridden(topK)).toBe(true)
    expect(isOverridden(wall)).toBe(false)
    expect(isOverridden(apiKey)).toBe(false)
  })

  it('matches a filter on key, label or description, ignoring case', () => {
    expect(matchesFilter(wall, 'WALLCLOCK')).toBe(true)
    expect(matchesFilter(wall, 'longest')).toBe(true)
    expect(matchesFilter(wall, 'nothing like it')).toBe(false)
    expect(matchesFilter(wall, '  ')).toBe(true)
  })

  it('judges a draft against type, range and ceiling', () => {
    expect(draftIssue(wall, '')).toBe('empty')
    expect(draftIssue(wall, 'abc')).toBe('notNumber')
    expect(draftIssue(wall, '1.5')).toBe('notNumber')
    expect(draftIssue(wall, '5')).toBe('low')
    expect(draftIssue(wall, '0')).toBe('low')
    expect(draftIssue(wall, '4000')).toBe('high')
    expect(draftIssue(wall, '300')).toBeNull()
    expect(draftIssue(setting({ ceiling: '200' }), '300')).toBe('ceiling')
    expect(draftIssue(setting({ typeId: 3, min: null, max: null }), 'True')).toBeNull()
    expect(draftIssue(setting({ typeId: 3, min: null, max: null }), 'yes')).toBe('empty')
  })
})
