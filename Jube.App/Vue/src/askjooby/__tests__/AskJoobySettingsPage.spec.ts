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

import { createComponent, defineVaporComponent } from 'vue'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { forgetViewStates } from '../../story/viewState'
import { createMemoryHistory, createRouter, RouterView, type Router } from 'vue-router'
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import { useConfirmStore } from '../../stores/confirm'
import {
  decodeSettingAddress,
  draftIssue,
  encodeSettingAddress,
  groupByCategory,
  isOverridden,
  matchesFilter,
  sourceTone,
  type AskJoobySetting,
  type AskJoobySettingList,
} from '../askJoobySettingsApi'
import { settingColumns, settingVersionColumns } from '../askJoobySettingsGrid'
import AskJoobySettingsPage from '../AskJoobySettingsPage.vue'

const me = vi.fn<() => Promise<unknown>>()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-askjooby-settings-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `grid-${action}-${String(row.key ?? row.guid ?? row.version)}`,
  ),
}))

const routerHost = defineVaporComponent(() => createComponent(RouterView as never))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined
let router: Router | undefined

afterEach(() => {
  forgetViewStates()
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  router = undefined
  vi.clearAllMocks()
})

async function mount(query = ''): Promise<Harness> {
  router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: AskJoobySettingsPage as never },
      {
        path: '/administration/environment-settings',
        name: 'adminEnvironmentSettings',
        component: {},
      },
    ],
  })

  await router.push(`/${query}`)
  await router.isReady()

  harness = await mountWith(routerHost, {}, [], [router])

  return harness
}

function setting(patch: Partial<AskJoobySetting> = {}): AskJoobySetting {
  return {
    key: 'AskJoobyRootWallClockSeconds',
    categoryId: 1,
    label: 'Time allowed for one run',
    description: 'The longest a single message may take.',
    typeId: 1,
    unit: 'seconds',
    min: '10',
    max: '3600',
    default: '600',
    effectiveValue: '600',
    source: 'Default',
    tenantValue: null,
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
  source: 'Tenant',
  tenantValue: '7',
  version: 2,
  latestVersion: 2,
  overrideModeId: 3,
  unit: 'documents',
})
const locked = setting({
  key: 'AskJoobyEnableThinking',
  categoryId: 4,
  label: 'Reasoning mode',
  typeId: 3,
  min: null,
  max: null,
  unit: '',
  default: 'False',
  effectiveValue: 'False',
  overrideModeId: 1,
  editable: false,
})

function list(patch: Partial<AskJoobySettingList> = {}): AskJoobySettingList {
  return {
    tenantRegistryId: 5,
    canWrite: true,
    landlord: false,
    cacheSeconds: 30,
    settings: [wall, topK, locked],
    ...patch,
  }
}

function routes(body: AskJoobySettingList = list(), extra: StubRoute[] = []): StubRoute[] {
  return [...extra, ['GET', /\/api\/AskJoobySetting$/, () => ({ status: 200, body })]]
}

function writer(landlord = false): void {
  me.mockResolvedValue({ userName: 'x', permissions: [88], landlord })
}

function versions(): StubRoute {
  return [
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
        {
          version: 0,
          actionId: 2,
          value: null,
          revertedFromVersion: null,
          changeNote: null,
          createdUser: 'ann',
          createdDate: '2026-11-17T10:00:00Z',
        },
      ],
    }),
  ]
}

function additionsRoute(): StubRoute {
  return [
    'GET',
    /\/api\/AskJoobyPromptAddition$/,
    () => ({
      status: 200,
      body: {
        tenantRegistryId: 1,
        canWrite: true,
        landlord: false,
        hash: null,
        maximumBodyCharacters: 2000,
        maximumDescriptionCharacters: 500,
        maximumActive: 50,
        maximumTotalCharacters: 10000,
        activeCharacters: 0,
        scopes: ['All'],
        additions: [],
      },
    }),
  ]
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const input = harness!.byTestId(testId) as HTMLInputElement

  expect(input).not.toBeNull()
  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

async function open(key: string): Promise<void> {
  await click(`grid-edit-${key}`)
}

function text(testId: string): string {
  return harness!.byTestId(testId)?.textContent ?? ''
}

function unsaved(): boolean {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

describe('AskJoobySettingsPage list', () => {
  it('denies someone without permission 87 or 88, shows no tabs and requests nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('settings-denied')).not.toBeNull()
    expect(harness!.byTestId('settings-tabs')).toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/AskJooby'))).toEqual([])
  })

  it('lists every setting with its value, source and default, and totals them on the beat', async () => {
    writer()
    api = stubApi(routes())
    await mount()

    const row = harness!.byTestId('settings-row-AskJoobyRagTopK')!

    expect(row.textContent).toContain('Documents returned')
    expect(row.textContent).toContain('7')
    expect(row.textContent).toContain('Tenant')
    expect(row.textContent).toContain('3')
    expect(harness!.byTestId('settings-row-AskJoobyRootWallClockSeconds')).not.toBeNull()
    expect(harness!.byTestId('beat-settings')?.textContent).toContain('3 in total')
    expect(harness!.byTestId('settings-count')?.textContent).toBe('3')
  })

  it('shows how many are changed only when one is overridden', async () => {
    writer()
    api = stubApi(routes())
    await mount()

    expect(text('beat-settings')).toContain('1 changed')

    harness!.unmount()
    api.restore()
    api = stubApi(routes(list({ settings: [wall, locked] })))
    await mount()

    expect(text('beat-settings')).not.toMatch(/\d+ changed/)
  })

  it('never prints the tenant id or the old filter card and differ badge', async () => {
    writer()
    api = stubApi(routes())
    await mount()

    expect(harness!.root.textContent).not.toContain('tenant 5')
    expect(harness!.root.textContent).not.toContain('tenant 1')
    expect(harness!.byTestId('settings-scope')).toBeNull()
    expect(harness!.byTestId('settings-differ')).toBeNull()
  })

  it('puts the search box in the card header and filters by key, label, description and category', async () => {
    writer()
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('settings-card')!.contains(harness!.byTestId('settings-filter'))).toBe(
      true,
    )

    await type('settings-filter', 'documents')
    expect(harness!.byTestId('settings-row-AskJoobyRagTopK')).not.toBeNull()
    expect(harness!.byTestId('settings-row-AskJoobyRootWallClockSeconds')).toBeNull()

    await type('settings-filter', 'wallclock')
    expect(harness!.byTestId('settings-row-AskJoobyRootWallClockSeconds')).not.toBeNull()

    await type('settings-filter', 'longest')
    expect(harness!.byTestId('settings-row-AskJoobyRootWallClockSeconds')).not.toBeNull()

    await type('settings-filter', 'retrieval')
    expect(harness!.byTestId('settings-row-AskJoobyRagTopK')).not.toBeNull()
    expect(harness!.byTestId('settings-row-AskJoobyEnableThinking')).toBeNull()

    await type('settings-filter', 'nothing like it')
    expect(harness!.byTestId('settings-table')?.textContent).toContain('No setting matches.')
  })

  it('says it could not load inside the card when the server fails', async () => {
    writer()
    api = stubApi([['GET', /\/api\/AskJoobySetting$/, () => ({ status: 500 })]])
    await mount()

    expect(harness!.byTestId('settings-card')!.contains(harness!.byTestId('settings-failed'))).toBe(
      true,
    )
  })

  it('links a landlord to the environment settings from the card header and nobody else', async () => {
    writer(true)
    api = stubApi(routes(list({ landlord: true })))
    await mount()

    const link = harness!.byTestId('settings-environment-link')

    expect(link?.getAttribute('href')).toBe('/administration/environment-settings')
    expect(harness!.byTestId('settings-card')!.contains(link)).toBe(true)

    harness!.unmount()
    api.restore()
    writer()
    api = stubApi(routes())
    await mount()

    expect(harness!.byTestId('settings-environment-link')).toBeNull()
    expect(harness!.byTestId('settings-environment')).toBeNull()
  })

  it('opens on a setting named in the address and warns about an unknown one', async () => {
    writer()
    api = stubApi(routes())
    await mount('?path=setting:AskJoobyRagTopK')

    expect(harness!.byTestId('setting-record')).not.toBeNull()
    expect(harness!.byTestId('setting-input')).not.toBeNull()

    harness!.unmount()
    await mount('?path=setting:Nothing')

    expect(harness!.byTestId('setting-missing')?.textContent).toContain('No setting matches.')
  })
})

describe('the grid columns', () => {
  const t = (key: string): string => key
  const actionOf = (canWrite: boolean, row: AskJoobySetting) =>
    (settingColumns({ t, canWrite }).at(-1)!.actions!(row) as { label: string }[])[0]!.label

  it('reads Edit for an editable setting with the write permission and Open otherwise', () => {
    expect(actionOf(true, wall)).toBe('environmentSettings.edit')
    expect(actionOf(true, locked)).toBe('crud.open')
    expect(actionOf(false, wall)).toBe('crud.open')
  })

  it('badges the source with the tone the environment settings use', () => {
    const source = settingColumns({ t, canWrite: true }).find((c) => c.field === 'source')!

    expect(source.badge!('Tenant')).toEqual({
      label: 'askJoobySettings.sources.Tenant',
      tone: 'warning',
    })
    expect(source.badge!('Environment').tone).toBe('info')
    expect(source.badge!('Default').tone).toBe('neutral')
  })

  it('shows a dash for a default that is not set and offers Revert only on a revertable version', () => {
    const column = settingColumns({ t, canWrite: true }).find((c) => c.field === 'default')!

    expect(column.format!(null)).toBe('–')
    expect(column.format!('600')).toBe('600')

    const actions = settingVersionColumns({ t }).at(-1)!.actions!

    expect(actions({ revertable: true })).toHaveLength(1)
    expect(actions({ revertable: false })).toEqual([])
  })
})

describe('AskJoobySettingsPage record', () => {
  it('opens a setting with its description, limits and history and reduces the list to its receipt', async () => {
    writer()
    api = stubApi(routes(list(), [versions()]))
    await mount()
    await open('AskJoobyRagTopK')

    expect(harness!.byTestId('receipt-settings')).not.toBeNull()
    expect(harness!.byTestId('settings-card')).toBeNull()
    expect(text('setting-record')).toContain('The longest a single message may take.')
    expect(text('settings-limits-AskJoobyRagTopK')).toContain('Default: 3')
    expect(text('settings-limits-AskJoobyRagTopK')).toContain('Allowed: 1 - 20 documents')
    expect(harness!.byTestId('settings-version-2')?.textContent).toContain('wider')
    expect(harness!.byTestId('settings-version-1')?.textContent).toContain('4')
    expect(router!.currentRoute.value.query.path).toBe('setting:AskJoobyRagTopK')
  })

  it('saves the typed value with the note and the version the editor saw, then returns to the list', async () => {
    writer()
    api = stubApi(
      routes(list(), [
        versions(),
        ['PUT', /\/api\/AskJoobySetting\/AskJoobyRagTopK$/, () => ({ status: 200, body: topK })],
      ]),
    )
    await mount()
    await open('AskJoobyRagTopK')
    await type('setting-input', '9')
    await type('setting-note-input', 'try nine')
    await click('setting-save')

    expect(api.calls.find((c) => c.method === 'PUT')?.body).toEqual({
      value: '9',
      changeNote: 'try nine',
      expectedVersion: 2,
    })
    expect(harness!.byTestId('settings-card')).not.toBeNull()
    expect(harness!.byTestId('setting-record')).toBeNull()
  })

  it('shows a true or false setting as a switch and saves True or False', async () => {
    writer()
    const thinking = { ...locked, editable: true, latestVersion: 0 }
    api = stubApi(
      routes(list({ settings: [thinking] }), [
        [
          'PUT',
          /\/api\/AskJoobySetting\/AskJoobyEnableThinking$/,
          () => ({ status: 200, body: thinking }),
        ],
      ]),
    )
    await mount()
    await open('AskJoobyEnableThinking')

    const input = harness!.byTestId('setting-input') as HTMLInputElement

    expect(input.type).toBe('checkbox')
    expect(input.checked).toBe(false)

    await click('setting-input')
    await click('setting-save')

    expect(api.calls.find((c) => c.method === 'PUT')?.body).toEqual({
      value: 'True',
      changeNote: '',
      expectedVersion: 0,
    })
  })

  it('refuses locally below the minimum, zero, not a number and above the ceiling, sending nothing', async () => {
    writer()
    const tenant = setting({
      ceiling: '200',
      effectiveValue: '200',
      source: 'Tenant',
      tenantValue: '200',
      version: 1,
      latestVersion: 1,
    })
    api = stubApi(routes(list({ settings: [tenant] })))
    await mount()
    await open('AskJoobyRootWallClockSeconds')

    await type('setting-input', '0')
    await click('setting-save')
    expect(text('setting-issue')).toContain('Zero does not mean unlimited')

    await type('setting-input', '5')
    await click('setting-save')
    expect(text('setting-issue')).toContain('at least 10')

    await type('setting-input', 'abc')
    await click('setting-save')
    expect(text('setting-issue')).toContain('Enter a number')

    await type('setting-input', '300')
    await click('setting-save')
    expect(text('setting-issue')).toContain('cannot be above 200')
    expect(api.calls.some((c) => c.method === 'PUT')).toBe(false)
  })

  it('shows a validation refusal and a conflict at the top of the setting and keeps the draft', async () => {
    writer()
    let answer = 0
    api = stubApi(
      routes(list(), [
        versions(),
        [
          'PUT',
          /\/api\/AskJoobySetting\/AskJoobyRagTopK$/,
          () =>
            answer++ === 0
              ? {
                  status: 400,
                  body: {
                    errors: [
                      {
                        propertyName: 'Value',
                        errorMessage: 'A tenant may only tighten this limit.',
                      },
                    ],
                  },
                }
              : { status: 409, body: 'The setting changed while you were editing.' },
        ],
      ]),
    )
    await mount()
    await open('AskJoobyRagTopK')
    await type('setting-input', '9')
    await click('setting-save')

    expect(text('setting-reasons')).toContain('only tighten')
    expect((harness!.byTestId('setting-input') as HTMLInputElement).value).toBe('9')

    await click('setting-save')

    expect(text('setting-reasons')).toContain('changed while you were editing')
    expect((harness!.byTestId('setting-input') as HTMLInputElement).value).toBe('9')
  })

  it('toasts and shows no reasons when the server fails outright', async () => {
    writer()
    api = stubApi(
      routes(list(), [
        versions(),
        ['PUT', /\/api\/AskJoobySetting\/AskJoobyRagTopK$/, () => ({ status: 500 })],
      ]),
    )
    await mount()
    await open('AskJoobyRagTopK')
    await type('setting-input', '9')
    await click('setting-save')

    expect(harness!.byTestId('setting-reasons')).toBeNull()
    expect(harness!.byTestId('setting-record')).not.toBeNull()
  })

  it('offers reset only for an overridden setting and posts it with the latest version', async () => {
    writer()
    api = stubApi(
      routes(list(), [
        versions(),
        [
          'POST',
          /\/api\/AskJoobySetting\/AskJoobyRagTopK\/Reset$/,
          () => ({ status: 200, body: topK }),
        ],
      ]),
    )
    await mount()
    await open('AskJoobyRootWallClockSeconds')
    expect(harness!.byTestId('setting-reset')).toBeNull()

    await click('setting-close')
    await open('AskJoobyRagTopK')
    await click('setting-reset')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toEqual({
      changeNote: '',
      expectedVersion: 2,
    })
  })

  it('lists the history, reverts to an earlier value and offers no revert for a version with no value', async () => {
    writer()
    api = stubApi(
      routes(list(), [
        versions(),
        [
          'POST',
          /\/api\/AskJoobySetting\/AskJoobyRagTopK\/Revert$/,
          () => ({ status: 200, body: topK }),
        ],
      ]),
    )
    await mount()
    await open('AskJoobyRagTopK')

    expect(harness!.byTestId('grid-revert-0')).toBeNull()

    await click('grid-revert-1')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toEqual({
      version: 1,
      changeNote: '',
      expectedVersion: 2,
    })
  })

  it('says there is no history when none has been made', async () => {
    writer()
    api = stubApi(
      routes(list(), [['GET', /\/AskJoobyRagTopK\/Versions$/, () => ({ status: 200, body: [] })]]),
    )
    await mount()
    await open('AskJoobyRagTopK')

    expect(text('settings-version')).toContain('No changes have been made.')
  })

  it('opens read only for someone with permission 87 only, with no input to save, reset or revert', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [87], landlord: false })
    api = stubApi(routes(list({ canWrite: false, settings: [topK] }), [versions()]))
    await mount()
    await open('AskJoobyRagTopK')

    expect((harness!.byTestId('setting-input') as HTMLInputElement).disabled).toBe(true)
    expect(harness!.byTestId('setting-save')).toBeNull()
    expect(harness!.byTestId('setting-reset')).toBeNull()
    expect(harness!.byTestId('setting-note-input')).toBeNull()
    expect(harness!.byTestId('grid-revert-1')).toBeNull()
    expect(harness!.byTestId('settings-version-1')).not.toBeNull()
  })

  it('shows a locked setting with a badge, a disabled value and its history', async () => {
    writer()
    api = stubApi(
      routes(list(), [
        ['GET', /\/AskJoobyEnableThinking\/Versions$/, () => ({ status: 200, body: [] })],
      ]),
    )
    await mount()
    await open('AskJoobyEnableThinking')

    expect(harness!.byTestId('setting-locked')).not.toBeNull()
    expect((harness!.byTestId('setting-input') as HTMLInputElement).disabled).toBe(true)
    expect(harness!.byTestId('setting-save')).toBeNull()
    expect(harness!.byTestId('settings-version')).not.toBeNull()
  })

  it('shows the ceiling and the note about a stored value that is ignored', async () => {
    writer()
    api = stubApi(routes(list({ settings: [setting({ ceiling: '600', note: 'InvalidIgnored' })] })))
    await mount()
    await open('AskJoobyRootWallClockSeconds')

    expect(text('settings-ceiling-AskJoobyRootWallClockSeconds')).toContain('600')
    expect(text('setting-note')).toContain('ignored')
  })

  it('keeps Save disabled until something changes and then flags the record as unsaved', async () => {
    writer()
    api = stubApi(routes(list(), [versions()]))
    await mount()
    await open('AskJoobyRagTopK')

    expect((harness!.byTestId('setting-save') as HTMLButtonElement).disabled).toBe(true)
    expect(harness!.root.textContent).toContain('No unsaved changes')
    expect(unsaved()).toBe(false)

    await type('setting-input', '9')

    expect((harness!.byTestId('setting-save') as HTMLButtonElement).disabled).toBe(false)
    expect(harness!.root.textContent).toContain('Unsaved changes')
    expect(harness!.byTestId('beat-setting')?.textContent).toContain('Unsaved')
    expect(unsaved()).toBe(true)

    await type('setting-input', '7')
    await type('setting-note-input', 'why')
    expect(unsaved()).toBe(true)
  })

  it('asks before Close and the receipt bar drop unsaved changes, and keeps the draft on no', async () => {
    writer()
    api = stubApi(routes(list(), [versions()]))
    await mount()
    await open('AskJoobyRagTopK')
    await type('setting-input', '9')

    const confirm = useConfirmStore(harness!.pinia)

    await click('setting-close')
    expect(confirm.request).toBeDefined()
    confirm.answer(false)
    await harness!.settle()
    expect((harness!.byTestId('setting-input') as HTMLInputElement).value).toBe('9')

    await click('receipt-settings')
    expect(confirm.request).toBeDefined()
    confirm.answer(true)
    await harness!.settle()
    expect(harness!.byTestId('settings-card')).not.toBeNull()
  })
})

describe('AskJoobySettingsPage tabs', () => {
  it('opens on Settings and shows the additions on the second tab', async () => {
    writer()
    api = stubApi([...routes(), additionsRoute()])
    await mount()

    expect(harness!.byTestId('settings-card')).not.toBeNull()
    expect(harness!.byTestId('prompt-additions-list')).toBeNull()

    await click('tab-additions')
    expect(harness!.byTestId('prompt-additions-list')).not.toBeNull()
    expect(router!.currentRoute.value.query.tab).toBe('additions')

    await click('tab-settings')
    expect(harness!.byTestId('settings-card')).not.toBeNull()
  })

  it('leaves the asking to the route guard while a record is open, so a switch asks once', async () => {
    writer()
    api = stubApi([...routes(list(), [versions()]), additionsRoute()])
    await mount()
    await open('AskJoobyRagTopK')
    await type('setting-input', '9')

    expect(harness!.byTestId('tab-additions')).toBeNull()

    await click('receipt-settings')
    useConfirmStore(harness!.pinia).answer(true)
    await harness!.settle()

    const asked = vi.spyOn(useConfirmStore(harness!.pinia), 'ask')

    await click('tab-additions')

    expect(asked).not.toHaveBeenCalled()
    expect(router!.currentRoute.value.query.tab).toBe('additions')
    expect(router!.currentRoute.value.query.path).toBeUndefined()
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
    expect(isOverridden(locked)).toBe(false)
  })

  it('matches a filter on key, label, description or category, ignoring case', () => {
    expect(matchesFilter(wall, 'WALLCLOCK')).toBe(true)
    expect(matchesFilter(wall, 'longest')).toBe(true)
    expect(matchesFilter(wall, 'nothing like it')).toBe(false)
    expect(matchesFilter(wall, '  ')).toBe(true)
    expect(matchesFilter(wall, 'run limits', 'Run limits')).toBe(true)
    expect(matchesFilter(wall, 'run limits')).toBe(false)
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

  it('round trips a setting address and falls back to the list for anything else', () => {
    expect(encodeSettingAddress({ kind: 'list' })).toBe('')
    expect(encodeSettingAddress({ kind: 'setting', key: 'A B' })).toBe('setting:A%20B')
    expect(decodeSettingAddress('setting:A%20B')).toEqual({ kind: 'setting', key: 'A B' })
    expect(decodeSettingAddress(undefined)).toEqual({ kind: 'list' })
    expect(decodeSettingAddress('setting:')).toEqual({ kind: 'list' })
    expect(decodeSettingAddress('other:x')).toEqual({ kind: 'list' })
    expect(decodeSettingAddress('setting:%E0%A4%A')).toEqual({ kind: 'list' })
  })

  it('maps the source to the environment settings tones', () => {
    expect(sourceTone('Tenant')).toBe('warning')
    expect(sourceTone('Environment')).toBe('info')
    expect(sourceTone('Default')).toBe('neutral')
  })
})
