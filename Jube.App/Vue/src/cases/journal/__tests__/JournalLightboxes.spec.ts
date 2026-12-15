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
import { createMemoryHistory, createRouter, type Router } from 'vue-router'
import { useConfirmStore } from '../../../stores/confirm'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  view,
  type Harness,
  type StubRoute,
} from '../../checklist/__tests__/support'
import CanvasPlacementsHarness from '../../detail/__tests__/CanvasPlacementsHarness.vue'
import { record } from '../../detail/__tests__/caseActionsSupport'
import type { CaseDetail } from '../../detail/types'
import CaseKeyJournal from '../CaseKeyJournal.vue'
import { journalHost, resetJournalHost } from '../journalHost'

const workflow = 'workflow'

const columns = [
  ['Id', 'number'],
  ['EntityAnalysisModelInstanceEntryGuid', 'string'],
  ['ReferenceDate', 'date'],
  ['CreatedDate', 'date'],
  ['Activations', 'string'],
  ['ActivationCount', 'number'],
  ['Tag', 'array'],
].map(([name, type]) => ({
  name,
  title: name,
  type,
  roleId: 1,
  roleInferred: true,
  lens: 'base',
  group: 'base',
  drill: false,
}))

const rowsBody = {
  meta: {
    key: 'AccountId',
    value: 'ACC-441',
    caseWorkflowGuid: workflow,
    lens: 'payload',
    rowCount: 2,
    total: 2,
    drillKeys: [],
    limit: 1000,
    truncated: false,
    location: null,
    from: '2026-07-26T00:00:00Z',
    to: '2026-10-24T00:00:00Z',
  },
  columns,
  lenses: [{ lens: 'payload', rows: 2 }],
  rows: [
    {
      Id: 1,
      EntityAnalysisModelInstanceEntryGuid: 'tx-1',
      ReferenceDate: '2026-10-19T09:00:00Z',
      CreatedDate: '2026-10-19T09:00:00Z',
      Activations: '',
      ActivationCount: 0,
      Tag: ['mule'],
    },
    {
      Id: 2,
      EntityAnalysisModelInstanceEntryGuid: 'tx-2',
      ReferenceDate: '2026-10-20T09:00:00Z',
      CreatedDate: '2026-10-20T09:00:00Z',
      Activations: '',
      ActivationCount: 0,
      Tag: [],
    },
  ],
}

const analyticsBody = {
  meta: { rowCount: 0, limit: 2000, truncated: false, lowConfidence: false, sections: [] },
  fields: [],
  summary: null,
  notable: null,
  novelty: null,
  peers: null,
}

const savedViews = [
  {
    guid: 'v-1',
    caseId: 9041,
    name: 'Last week',
    days: 7,
    merge: null,
    filter: null,
    limitKmh: null,
    minimumKilometres: null,
    impossibleOnly: false,
    showAll: false,
    lens: null,
    createdUser: 'alex',
    createdDate: '2026-11-01T09:00:00Z',
  },
  {
    guid: 'v-2',
    caseId: 9041,
    name: 'Month',
    days: 30,
  },
]

let tagFailure = false

const routes = (): StubRoute[] => [
  [
    'GET',
    /^\/api\/Me$/,
    () => ({ status: 200, body: { userName: 'alex', permissions: [1], landlord: false } }),
  ],
  ['GET', /^\/api\/CaseChecklist\/9041$/, () => ({ status: 200, body: view([]) })],
  ['GET', /^\/api\/SessionCaseJournal\//, () => ({ status: 200, body: { json: null } })],
  ['POST', /^\/api\/CaseKeyJournal\/Rows$/, () => ({ status: 200, body: rowsBody })],
  ['POST', /^\/api\/CaseKeyJournal\/Analytics$/, () => ({ status: 200, body: analyticsBody })],
  [
    'POST',
    /^\/api\/CaseKeyJournal\/Activations$/,
    () => ({
      status: 200,
      body: {
        meta: {
          key: 'AccountId',
          value: 'ACC-441',
          rowCount: 0,
          limit: 1000,
          truncated: false,
          from: '2026-07-26T00:00:00Z',
          to: '2026-10-24T00:00:00Z',
        },
        cards: [],
      },
    }),
  ],
  ['POST', /\/ByKey$/, () => ({ status: 200, body: { current: null, history: [] } })],
  ['GET', /^\/api\/CaseKeyJournal\/Pins\//, () => ({ status: 200, body: { pinned: [] } })],
  [
    'GET',
    /^\/api\/CaseKeyJournal\/Tags\/ByCaseWorkflowGuid\//,
    () => ({ status: 200, body: { tag: ['mule', 'review'] } }),
  ],
  [
    'GET',
    /^\/api\/CaseKeyJournal\/Replays\/ByCaseId\/9041$/,
    () => ({ status: 200, body: { replays: savedViews } }),
  ],
  ['POST', /^\/api\/CaseKeyJournal\/Replays$/, () => ({ status: 200, body: savedViews[0] })],
  [
    'PUT',
    /^\/api\/CaseKeyJournal\/Tags$/,
    () =>
      tagFailure
        ? { status: 422, body: 'The workflow refuses this tagging.' }
        : {
            status: 200,
            body: {
              previous: [{ transaction: 'tx-1', tag: ['mule'] }],
              current: [{ transaction: 'tx-1', tag: ['review'] }],
              skipped: 0,
              locked: 0,
            },
          },
  ],
  [
    'POST',
    /^\/api\/CaseKeyJournal\/TagJobs\/Preview$/,
    () => ({ status: 200, body: { matching: 2340, limit: 5000, tooMany: false } }),
  ],
  [
    'GET',
    /^\/api\/CaseKeyJournal\/TagJobs\/ByCaseWorkflowGuid\//,
    () => ({ status: 200, body: [] }),
  ],
]

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined
let router: Router | undefined
let held: string | null = null

beforeEach(() => {
  installDialogStubs()
  resetJournalHost()
  tagFailure = false
  held = null
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
  resetJournalHost()
})

async function mount(url = '/'): Promise<Harness> {
  stub = stubApi(routes())

  router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: { template: '<div></div>' } }],
  })

  await router.push(url)
  await router.isReady()

  harness = await mountWith(
    CanvasPlacementsHarness,
    {
      detail: {
        ...record,
        caseKey: 'AccountId',
        caseKeyValue: 'ACC-441',
        locked: held !== null,
        lockedUser: held,
      } as unknown as CaseDetail,
      row: null,
      userName: 'alex',
      target: CaseKeyJournal,
      targetProps: {
        workflow,
        caseKey: 'AccountId',
        caseKeyValue: 'ACC-441',
        caseId: 9041,
      },
    },
    [],
    [router],
  )

  for (let turn = 0; turn < 4; turn++) await harness.settle()

  return harness
}

const launcher = (id: string): HTMLButtonElement | null =>
  harness!.byTestId(`case-launch-${id}-journal`) as HTMLButtonElement | null

const isOpen = (testid: string): boolean => harness!.byTestId(testid)?.hasAttribute('open') ?? false

async function selectAll(): Promise<void> {
  ;(harness!.byTestId('journal-select-all') as HTMLButtonElement).click()
  await harness!.settle()
}

function check(testid: string, index: number): void {
  const boxes = harness!.root.querySelectorAll<HTMLInputElement>(`[data-testid="${testid}"]`)

  boxes[index]!.click()
}

function type(testid: string, text: string): void {
  const field = harness!.byTestId(testid) as HTMLInputElement

  field.value = text
  field.dispatchEvent(new Event('input', { bubbles: true }))
}

function dismiss(testid: string): void {
  ;(harness!.byTestId(testid)!.querySelector('.modal-backdrop button') as HTMLButtonElement).click()
}

function asking(answer: boolean) {
  return vi.spyOn(useConfirmStore(harness!.pinia), 'ask').mockResolvedValue(answer)
}

describe('journal tagging lightbox', () => {
  it('draws the Tag launcher in the journal only once rows are selected, and opens the lightbox', async () => {
    await mount()

    expect(launcher('journalTags')).toBeNull()

    await selectAll()

    const button = launcher('journalTags')!

    expect(button).not.toBeNull()
    expect(harness!.byTestId('case-journal')!.contains(button)).toBe(true)
    expect(isOpen('journal-tag-dialog')).toBe(false)

    button.click()
    await harness!.settle()

    expect(isOpen('journal-tag-dialog')).toBe(true)
    expect(harness!.byTestId('journal-tag-dialog-subtitle')?.textContent).toContain('ACC-441')
    expect(
      harness!.root.querySelector('dialog[data-testid="journal-tag-dialog"] dialog'),
    ).toBeNull()
  })

  it('keeps Apply disabled until a tag is picked, then sends the change and closes with the undo line', async () => {
    await mount()
    await selectAll()
    launcher('journalTags')!.click()
    await harness!.settle()

    const apply = harness!.byTestId('journal-tag-apply') as HTMLButtonElement

    expect(apply.disabled).toBe(true)

    check('journal-tag-add', 1)
    check('journal-tag-remove', 0)
    await harness!.settle()
    expect(apply.disabled).toBe(false)

    apply.click()
    await harness!.settle()

    const put = stub!.calls.find((call) => call.method === 'PUT' && call.path.endsWith('/Tags'))

    expect(put?.body).toMatchObject({
      transactions: ['tx-1', 'tx-2'],
      add: ['review'],
      remove: ['mule'],
    })
    expect(isOpen('journal-tag-dialog')).toBe(false)
    expect(harness!.byTestId('journal-tag-undo')?.textContent).toContain('Tagged 1 transactions.')
  })

  it('stays open with the problem line when the server refuses', async () => {
    tagFailure = true

    await mount()
    await selectAll()
    launcher('journalTags')!.click()
    await harness!.settle()
    check('journal-tag-add', 0)
    await harness!.settle()
    ;(harness!.byTestId('journal-tag-apply') as HTMLButtonElement).click()
    await harness!.settle()

    expect(isOpen('journal-tag-dialog')).toBe(true)
    expect(harness!.byTestId('journal-tag-dialog')?.textContent).toContain(
      'The workflow refuses this tagging.',
    )
  })

  it('asks before discarding a chosen tag and keeps the draft when the answer is no', async () => {
    await mount()
    await selectAll()
    launcher('journalTags')!.click()
    await harness!.settle()

    const ask = asking(false)

    dismiss('journal-tag-dialog')
    await harness!.settle()
    expect(ask).not.toHaveBeenCalled()
    expect(isOpen('journal-tag-dialog')).toBe(false)

    launcher('journalTags')!.click()
    await harness!.settle()
    check('journal-tag-add', 0)
    await harness!.settle()
    dismiss('journal-tag-dialog')
    await harness!.settle()

    expect(ask).toHaveBeenCalledTimes(1)
    expect(isOpen('journal-tag-dialog')).toBe(true)
    expect(
      (harness!.root.querySelectorAll('[data-testid="journal-tag-add"]')[0] as HTMLInputElement)
        .checked,
    ).toBe(true)
  })

  it('keeps the chosen tags when the rows are refetched while it is open', async () => {
    await mount()
    await selectAll()
    launcher('journalTags')!.click()
    await harness!.settle()
    check('journal-tag-add', 1)
    await harness!.settle()

    await harness!.client.invalidateQueries({ queryKey: ['service', 'Case', 'keyjournal'] })
    await harness!.settle()

    expect(isOpen('journal-tag-dialog')).toBe(true)
    expect(
      (harness!.root.querySelectorAll('[data-testid="journal-tag-add"]')[1] as HTMLInputElement)
        .checked,
    ).toBe(true)
  })

  it('does not open from the address while nothing is selected', async () => {
    await mount('/?action=journalTags')

    expect(isOpen('journal-tag-dialog')).toBe(false)
  })

  it('draws no launcher outside the Case page provider and the journal still renders', async () => {
    stub = stubApi(routes())
    router = createRouter({
      history: createMemoryHistory(),
      routes: [{ path: '/', component: { template: '<div></div>' } }],
    })
    await router.push('/')
    await router.isReady()
    harness = await mountWith(
      CaseKeyJournal,
      { workflow, caseKey: 'AccountId', caseKeyValue: 'ACC-441', caseId: 9041 },
      [],
      [router],
    )
    for (let turn = 0; turn < 4; turn++) await harness.settle()
    await selectAll()

    expect(launcher('journalTags')).toBeNull()
    expect(harness.byTestId('journal-selected')).not.toBeNull()
  })
})

describe('journal tag all lightbox', () => {
  it('opens from its launcher, counts the matching transactions and sends nothing until applied', async () => {
    await mount()

    launcher('journalTagAll')!.click()
    await harness!.settle()

    expect(isOpen('journal-tag-all-dialog')).toBe(true)
    expect(harness!.byTestId('journal-tag-all-count')?.textContent).toContain('2,340')
    expect((harness!.byTestId('journal-tag-all-apply') as HTMLButtonElement).disabled).toBe(true)
    expect(
      stub!.calls.some((call) => call.method === 'POST' && call.path.endsWith('/TagJobs')),
    ).toBe(false)
  })

  it('opens from the address and strips it', async () => {
    await mount('/?action=journalTagAll&keep=1')

    expect(isOpen('journal-tag-all-dialog')).toBe(true)
    expect({ ...router!.currentRoute.value.query }).toEqual({ keep: '1' })
  })

  it('submits the job and closes', async () => {
    await mount()
    launcher('journalTagAll')!.click()
    await harness!.settle()
    check('journal-tag-all-add', 1)
    await harness!.settle()
    ;(harness!.byTestId('journal-tag-all-apply') as HTMLButtonElement).click()
    await harness!.settle()

    const submit = stub!.calls.find(
      (call) => call.method === 'POST' && call.path.endsWith('/TagJobs'),
    )

    expect(submit?.body).toMatchObject({ add: ['review'], remove: [] })
    expect(isOpen('journal-tag-all-dialog')).toBe(false)
  })

  it('asks before discarding a chosen tag', async () => {
    await mount()
    launcher('journalTagAll')!.click()
    await harness!.settle()
    check('journal-tag-all-add', 0)
    await harness!.settle()

    const ask = asking(false)

    dismiss('journal-tag-all-dialog')
    await harness!.settle()

    expect(ask).toHaveBeenCalledTimes(1)
    expect(isOpen('journal-tag-all-dialog')).toBe(true)
  })

  it('disables the launcher with the reason while only pinned transactions are shown', async () => {
    await mount('/?jp=1')

    const button = launcher('journalTagAll')!

    expect(journalHost.taggable).toBe(false)
    expect(button.disabled).toBe(true)
    expect(button.parentElement!.getAttribute('data-tip')).toContain('pinned')

    button.click()
    await harness!.settle()

    expect(isOpen('journal-tag-all-dialog')).toBe(false)
  })
})

describe('journal saved views lightbox', () => {
  it('draws one Saved views launcher with the count and opens the lightbox listing the views', async () => {
    await mount()

    const button = launcher('journalViews')!

    expect(harness!.byTestId('case-journal')!.contains(button)).toBe(true)
    expect(harness!.byTestId('case-launch-journalViews-journal-badge')?.textContent).toBe('2')

    button.click()
    await harness!.settle()

    expect(isOpen('journal-views-dialog')).toBe(true)
    expect(harness!.root.querySelectorAll('[data-testid="journal-views-item"]')).toHaveLength(2)
  })

  it('opens from the address and strips it', async () => {
    await mount('/?action=journalViews&keep=1')

    expect(isOpen('journal-views-dialog')).toBe(true)
    expect({ ...router!.currentRoute.value.query }).toEqual({ keep: '1' })
  })

  it('saves the current view under the typed name and closes', async () => {
    await mount()
    launcher('journalViews')!.click()
    await harness!.settle()

    const save = harness!.byTestId('journal-views-apply') as HTMLButtonElement

    expect(save.disabled).toBe(true)

    type('journal-views-name', 'Weekend')
    await harness!.settle()
    expect(save.disabled).toBe(false)

    save.click()
    await harness!.settle()

    const post = stub!.calls.find(
      (call) => call.method === 'POST' && call.path === '/api/CaseKeyJournal/Replays',
    )

    expect(post?.body).toMatchObject({ caseId: 9041, name: 'Weekend', days: 90 })
    expect(isOpen('journal-views-dialog')).toBe(false)
  })

  it('loads a saved view into the address and closes', async () => {
    await mount()
    launcher('journalViews')!.click()
    await harness!.settle()
    ;(
      harness!.root.querySelectorAll('[data-testid="journal-views-load"]')[0] as HTMLElement
    ).click()
    await harness!.settle()

    expect(isOpen('journal-views-dialog')).toBe(false)
    expect(router!.currentRoute.value.query.jw).toBe('7')
  })

  it('removes a saved view and stays open', async () => {
    await mount()
    launcher('journalViews')!.click()
    await harness!.settle()
    ;(
      harness!.root.querySelectorAll('[data-testid="journal-views-delete"]')[0] as HTMLElement
    ).click()
    await harness!.settle()

    expect(
      stub!.calls.some((call) => call.method === 'DELETE' && call.path.endsWith('/Replays/v-1')),
    ).toBe(true)
    expect(isOpen('journal-views-dialog')).toBe(true)
  })

  it('asks before discarding a typed name', async () => {
    await mount()
    launcher('journalViews')!.click()
    await harness!.settle()
    type('journal-views-name', 'Weekend')
    await harness!.settle()

    const ask = asking(false)

    dismiss('journal-views-dialog')
    await harness!.settle()

    expect(ask).toHaveBeenCalledTimes(1)
    expect(isOpen('journal-views-dialog')).toBe(true)
    expect((harness!.byTestId('journal-views-name') as HTMLInputElement).value).toBe('Weekend')
  })

  it('keeps the typed name when the list is refetched while it is open', async () => {
    await mount()
    launcher('journalViews')!.click()
    await harness!.settle()
    type('journal-views-name', 'Weekend')
    await harness!.settle()

    await harness!.client.invalidateQueries({
      queryKey: ['service', 'Case', 'keyjournal', 'replays'],
    })
    await harness!.settle()

    expect((harness!.byTestId('journal-views-name') as HTMLInputElement).value).toBe('Weekend')
  })

  it('is not blocked when the case is held by someone else', async () => {
    held = 'sam'

    await mount()

    expect(launcher('journalViews')!.disabled).toBe(false)
  })
})
