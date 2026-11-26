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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import {
  emptyFilter,
  excerptParts,
  filterQuery,
  type ConversationDetail,
  type ConversationList,
  type ConversationRow,
} from '../conversationSearchApi'
import ConversationSearchPage from '../ConversationSearchPage.vue'
import { decodeConversationAddress, encodeConversationAddress } from '../conversationStoryPath'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-askjooby-conversations-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `conversations-${action}-action-${row.id}`,
  ),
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

function row(patch: Partial<ConversationRow> = {}): ConversationRow {
  return {
    id: 21,
    guid: null,
    tenantRegistryId: 1,
    tenantName: null,
    title: 'Velocity rules',
    createdUser: 'analyst',
    runAsUser: null,
    origin: 'User',
    createdDate: '2026-11-19T10:00:00',
    lastActivityDate: '2026-11-19T10:05:00',
    deleted: false,
    deletedDate: null,
    deletedUser: null,
    messages: 4,
    turns: 2,
    flagged: false,
    guardRejected: false,
    excerpt: 'How do I count [[velocity]] events?',
    caseId: null,
    processInstanceId: null,
    ...patch,
  }
}

function list(rows: ConversationRow[], patch: Partial<ConversationList> = {}): ConversationList {
  return { landlord: false, hasMore: false, nextAfterId: null, rows, ...patch }
}

function detail(summary: ConversationRow): ConversationDetail {
  return {
    summary,
    entries: [
      {
        kind: 'Message',
        id: 1,
        role: 'User',
        text: 'How do I count velocity events?',
        createdDate: '2026-11-19T10:00:00+00:00',
        attachments: null,
      },
      {
        kind: 'Step',
        text: 'Grazing the Pasture',
        detail: null,
        iconId: null,
        createdDate: '2026-11-19T10:00:01+00:00',
      },
      {
        kind: 'Message',
        id: 2,
        role: 'Assistant',
        text: 'Use a **TTL counter** <script>alert(1)</script>',
        createdDate: '2026-11-19T10:00:05+00:00',
        attachments: null,
      },
    ],
  }
}

async function routerAt(location: string) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      {
        path: '/administration/ask-jooby/conversations',
        name: 'adminAskJoobyConversations',
        component: { template: '<div/>' },
      },
      {
        path: '/administration/processes/instances/:id',
        name: 'adminProcessInstance',
        component: { template: '<div/>' },
      },
      { path: '/cases/:caseId', name: 'caseDetail', component: { template: '<div/>' } },
    ],
  })

  await router.push(location)
  await router.isReady()

  return router
}

function routes(body: ConversationList, opened?: ConversationDetail): StubRoute[] {
  return [
    ['POST', /\/api\/AskJoobyConversationSearch$/, () => ({ status: 200, body })],
    [
      'GET',
      /\/api\/AskJoobyConversationSearch\/\d+$/,
      () => (opened ? { status: 200, body: opened } : { status: 404 }),
    ],
  ]
}

function searches(): Record<string, unknown>[] {
  return api!.calls
    .filter((c) => c.method === 'POST' && /\/api\/AskJoobyConversationSearch$/.test(c.path))
    .map((c) => c.body as Record<string, unknown>)
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(testId: string, value: string): Promise<void> {
  const input = harness!.byTestId(testId) as HTMLInputElement | HTMLSelectElement

  input.value = value
  input.dispatchEvent(new Event(input instanceof HTMLSelectElement ? 'change' : 'input'))
  await harness!.settle()
}

const page = '/administration/ask-jooby/conversations'

describe('conversation search helpers', () => {
  it('builds the query from only the filters that were filled in', () => {
    expect(filterQuery(emptyFilter, null)).toEqual({})
    expect(
      filterQuery(
        {
          ...emptyFilter,
          text: ' fraud ring ',
          origin: 'CaseTriage',
          state: 'Both',
          tenant: '5',
          flagged: true,
        },
        42,
      ),
    ).toEqual({
      text: 'fraud ring',
      origin: 'CaseTriage',
      state: 'Both',
      tenantRegistryId: 5,
      flagged: true,
      afterId: 42,
    })
  })

  it('splits an excerpt at its match markers and leaves a broken marker as text', () => {
    expect(excerptParts('count [[velocity]] events [[now]]')).toEqual([
      { text: 'count ', match: false },
      { text: 'velocity', match: true },
      { text: ' events ', match: false },
      { text: 'now', match: true },
    ])
    expect(excerptParts('open [[marker')).toEqual([{ text: 'open [[marker', match: false }])
    expect(excerptParts(null)).toEqual([])
  })

  it('reads back only an address it could have written', () => {
    expect(decodeConversationAddress(encodeConversationAddress(21))).toBe(21)
    expect(encodeConversationAddress(undefined)).toBe('')
    expect(decodeConversationAddress('conversation:0')).toBeUndefined()
    expect(decodeConversationAddress('run:21')).toBeUndefined()
    expect(decodeConversationAddress('conversation:21;drop')).toBeUndefined()
  })
})

describe('ConversationSearchPage', () => {
  it('denies someone without permission 91 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [65, 89, 90], landlord: false })
    api = stubApi(routes(list([])))
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    expect(harness.byTestId('conversations-denied')).not.toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/AskJoobyConversationSearch'))).toEqual(
      [],
    )
  })

  it('lists each conversation with its owner, origin, marks and the matched words marked', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [91], landlord: false })
    api = stubApi(
      routes(
        list([
          row(),
          row({
            id: 22,
            title: null,
            origin: 'CaseNarrative',
            deleted: true,
            deletedUser: 'analyst',
            flagged: true,
            guardRejected: true,
            excerpt: null,
          }),
        ]),
      ),
    )
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    expect(harness.byTestId('grid-row-21')?.textContent).toContain('Velocity rules')
    expect(harness.byTestId('grid-row-21')?.textContent).toContain('analyst')
    expect(harness.byTestId('grid-row-21')?.querySelector('mark')?.textContent).toBe('velocity')
    expect(harness.byTestId('conversations-origin-21')?.textContent).toBe('A person')
    expect(harness.byTestId('conversations-origin-22')?.textContent).toBe('Case narrative')
    expect(harness.byTestId('grid-row-22')?.textContent).toContain('Untitled conversation')
    expect(harness.byTestId('conversations-marks-22')?.textContent).toContain('Deleted')
    expect(harness.byTestId('conversations-marks-22')?.textContent).toContain('Not what was asked')
    expect(harness.byTestId('conversations-marks-22')?.textContent).toContain('Guard refusal')
    expect(harness.byTestId('conversations-marks-21')?.textContent).toBe('')
    expect(harness.byTestId('conversations-open-21')?.getAttribute('href')).toBe(
      `${page}?path=conversation:21`,
    )
    expect(harness.byTestId('conversations-filter-tenant')).toBeNull()
  })

  it('sends the filters only when applied and starts again from the first page', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [91], landlord: true })
    api = stubApi(routes(list([row()], { hasMore: true, nextAfterId: 21, landlord: true })))
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    await click('conversations-older')
    expect(searches().at(-1)?.afterId).toBe(21)

    await type('conversations-filter-text', 'fraud ring')
    await type('conversations-filter-origin', 'CaseTriage')
    await type('conversations-filter-state', 'Both')
    await type('conversations-filter-tenant', '7')

    const before = searches().length

    expect(searches().at(-1)).not.toHaveProperty('text')

    await click('conversations-apply')

    expect(searches().length).toBe(before + 1)

    const sent = searches().at(-1)!

    expect(sent.text).toBe('fraud ring')
    expect(sent.origin).toBe('CaseTriage')
    expect(sent.state).toBe('Both')
    expect(sent.tenantRegistryId).toBe(7)
    expect(sent).not.toHaveProperty('afterId')

    await click('conversations-clear')
    expect(searches().at(-1)).toEqual({})
  })

  it('says so when nothing matches and when the search fails', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [91], landlord: false })
    api = stubApi(routes(list([])))
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    expect(harness.byTestId('conversations-empty')).not.toBeNull()
    harness.unmount()
    api.restore()

    api = stubApi([['POST', /\/api\/AskJoobyConversationSearch$/, () => ({ status: 500 })]])
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    expect(harness.byTestId('conversations-failed')).not.toBeNull()
  })

  it('opens a conversation as a read only transcript of plain text with the working hidden until asked for', async () => {
    const opened = row({
      createdUser: 'AskJooby',
      runAsUser: 'Administrator',
      deleted: true,
      deletedUser: 'analyst',
      deletedDate: '2026-11-20T09:00:00',
      caseId: 77,
      processInstanceId: 44,
      origin: 'CaseTriage',
    })

    me.mockResolvedValue({ userName: 'x', permissions: [91], landlord: false })
    api = stubApi(routes(list([opened]), detail(opened)))
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    await click('conversations-open-action-21')

    expect(api.calls.some((c) => c.path === '/api/AskJoobyConversationSearch/21')).toBe(true)
    expect(harness.byTestId('conversation-deleted')?.textContent).toContain('analyst')
    expect(harness.byTestId('conversation-user')?.textContent).toBe('AskJooby')
    expect(harness.byTestId('conversation-run-as')?.textContent).toContain('Administrator')
    expect(harness.byTestId('conversation-origin')?.textContent).toBe('Case triage')
    expect(harness.byTestId('conversation-case')?.getAttribute('href')).toBe('/cases/77')
    expect(harness.byTestId('conversation-process')?.getAttribute('href')).toBe(
      '/administration/processes/instances/44',
    )
    expect(harness.byTestId('conversation-download')?.getAttribute('href')).toBe(
      '/api/AskJoobyConversationSearch/21/Transcript',
    )

    expect(harness.byTestId('conversation-message-1')?.textContent).toContain(
      'How do I count velocity events?',
    )
    expect(harness.byTestId('conversation-message-2')?.textContent).toContain(
      'Use a **TTL counter** <script>alert(1)</script>',
    )
    expect(harness.byTestId('conversation-message-2')?.querySelector('script')).toBeNull()
    expect(harness.byTestId('conversation-activity')).toBeNull()
    expect(harness.root.querySelector('textarea, [contenteditable="true"]')).toBeNull()

    await click('conversation-working')
    expect(harness.byTestId('conversation-activity')?.textContent).toContain('Grazing the Pasture')
  })

  it('opens the conversation named in the address and says so when it cannot be read', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [91], landlord: false })
    api = stubApi(routes(list([row()])))
    harness = await mountWith(
      ConversationSearchPage,
      {},
      [],
      [await routerAt(`${page}?path=conversation:999`)],
    )
    await harness.settle()

    expect(api.calls.some((c) => c.path === '/api/AskJoobyConversationSearch/999')).toBe(true)
    expect(harness.byTestId('conversation-failed')).not.toBeNull()
  })
})
