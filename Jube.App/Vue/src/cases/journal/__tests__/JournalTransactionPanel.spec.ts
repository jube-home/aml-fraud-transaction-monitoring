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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { createMemoryHistory, createRouter, type Router } from 'vue-router'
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

const transactionCard = (id: number) => ({
  id,
  entityAnalysisModelInstanceEntryGuid: `tx-${id}`,
  referenceDate: '2026-10-20T09:00:00Z',
  createdDate: '2026-10-20T09:00:00Z',
  responseElevation: 0,
  hold: null,
  entryKeyValue: 'ACC-441',
  modelName: null,
  tags: [],
  activations: [],
  values: [],
  keys: [],
  adaptations: [],
})

const routes = (): StubRoute[] => [
  [
    'GET',
    /^\/api\/Me$/,
    () => ({ status: 200, body: { userName: 'alex', permissions: [1], landlord: false } }),
  ],
  ['GET', /^\/api\/CaseChecklist\/9041$/, () => ({ status: 200, body: view([]) })],
  ['GET', /^\/api\/SessionCaseJournal\//, () => ({ status: 200, body: { json: null } })],
  [
    'POST',
    /^\/api\/CaseKeyJournal\/Transaction$/,
    (call) => ({ status: 200, body: transactionCard((call.body as { id: number }).id) }),
  ],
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
    'PUT',
    /^\/api\/CaseKeyJournal\/Tags$/,
    () => ({
      status: 200,
      body: { previous: [], current: [], skipped: 0, locked: 0 },
    }),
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

const sizes = ['offsetHeight', 'offsetWidth', 'clientHeight', 'clientWidth'] as const
const originals = sizes.map((name) => Object.getOwnPropertyDescriptor(HTMLElement.prototype, name))

beforeEach(() => {
  for (const name of sizes) {
    Object.defineProperty(HTMLElement.prototype, name, { configurable: true, value: 600 })
  }

  installDialogStubs()
  resetJournalHost()
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
  resetJournalHost()

  sizes.forEach((name, index) => {
    const original = originals[index]

    if (original) Object.defineProperty(HTMLElement.prototype, name, original)
    else delete (HTMLElement.prototype as unknown as Record<string, unknown>)[name]
  })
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
        locked: false,
        lockedUser: null,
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

const panels = (): HTMLElement[] => [
  ...harness!.root.querySelectorAll<HTMLElement>('[data-testid="journal-drawer"]'),
]

describe('journal transaction panel placement', () => {
  it('opens a deep linked transaction inside its row of the grid', async () => {
    await mount('/?jt=2')

    expect(panels()).toHaveLength(1)
    expect(panels()[0]!.closest('[data-testid="journal-row-2"]')).not.toBeNull()
    expect(panels()[0]!.textContent).toContain('Transaction 2')
  })

  it('opens a transaction that is not among the rows above the grid', async () => {
    await mount('/?jt=7')

    expect(panels()).toHaveLength(1)
    expect(panels()[0]!.closest('.tabulator-row')).toBeNull()
    expect(panels()[0]!.textContent).toContain('Transaction 7')
  })

  it('writes the expanded row to the address and clears it when the panel closes', async () => {
    await mount()

    expect(panels()).toHaveLength(0)

    harness!
      .byTestId('journal-row-1')!
      .querySelector<HTMLElement>('[data-testid="grid-expand"]')!
      .click()
    for (let turn = 0; turn < 3; turn++) await harness!.settle()

    expect(router!.currentRoute.value.query.jt).toBe('1')
    expect(panels()[0]!.closest('[data-testid="journal-row-1"]')).not.toBeNull()

    harness!.byTestId('journal-drawer-close')!.click()
    for (let turn = 0; turn < 3; turn++) await harness!.settle()

    expect(router!.currentRoute.value.query.jt).toBeUndefined()
    expect(panels()).toHaveLength(0)
  })

  it('opens a tab of the panel from the address and keeps it in the address', async () => {
    await mount('/?jt=2&jr=m')

    expect(harness!.byTestId('journal-facts-drawer')).not.toBeNull()

    harness!.byTestId('tab-journal-transaction')!.click()
    for (let turn = 0; turn < 3; turn++) await harness!.settle()

    expect(router!.currentRoute.value.query.jr).toBeUndefined()
    expect(router!.currentRoute.value.query.jt).toBe('2')
    expect(harness!.byTestId('journal-facts-drawer')).toBeNull()
  })
})
