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
import type { SurfaceMessage } from '../controller'
import {
  emptyFilter,
  excerptParts,
  filterQuery,
  filtersTurns,
  matchingTurns,
  pollInterval,
  turnMatches,
  type ConversationDetail,
  type ConversationList,
  type ConversationRow,
} from '../conversationSearchApi'
import ConversationSearchPage from '../ConversationSearchPage.vue'
import { decodeConversationAddress, encodeConversationAddress } from '../conversationStoryPath'
import type { RunRow } from '../askJoobyRunMonitorApi'
import { runDetail, runRow } from './runFixtures'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-askjooby-conversations-test'], queryFn: () => me() },
}))

vi.mock('deep-chat', () => ({}))

if (!customElements.get('deep-chat')) {
  customElements.define(
    'deep-chat',
    class extends HTMLElement {
      messages: SurfaceMessage[] = []

      set onComponentRender(render: () => void) {
        queueMicrotask(render)
      }

      addMessage(message: SurfaceMessage): void {
        this.messages.push(message)
      }

      getMessages(): SurfaceMessage[] {
        return this.messages
      }

      updateMessage(): void {}

      clearMessages(): void {
        this.messages = []
      }

      scrollToBottom(): void {}
    },
  )
}

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub((action, row) =>
    row.rootRunId === undefined
      ? `conversations-${action}-action-${row.id}`
      : `turns-${action}-action-${row.rootRunId}`,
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
    liveTurns: 0,
    healthLevel: null,
    healthEffort: null,
    health: [],
    inputTokens: 0,
    outputTokens: 0,
    cachedInputTokens: 0,
    ...patch,
  }
}

function list(rows: ConversationRow[], patch: Partial<ConversationList> = {}): ConversationList {
  return {
    landlord: false,
    hasMore: false,
    nextAfterId: null,
    liveCount: 0,
    canReadTranscript: true,
    canReadTurns: false,
    canControl: false,
    rows,
    ...patch,
  }
}

const runsOnly = { canReadTranscript: false, canReadTurns: true }

function detail(
  summary: ConversationRow,
  patch: Partial<ConversationDetail> = {},
): ConversationDetail {
  return {
    summary,
    canReadTranscript: true,
    canReadTurns: false,
    canControl: false,
    turns: [],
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
    ...patch,
  }
}

function runsDetail(summary: ConversationRow, turns: RunRow[]): ConversationDetail {
  return detail(summary, { ...runsOnly, entries: [], turns })
}

function runRoute(body: RunRow): StubRoute {
  return [
    'GET',
    /\/api\/AskJoobyRunMonitor\/\d+(\?.*)?$/,
    () => ({ status: 200, body: runDetail(body) }),
  ]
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
    .filter((c) => c.method === 'POST' && c.path.endsWith('/api/AskJoobyConversationSearch'))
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
          flagged: true,
        },
        42,
      ),
    ).toEqual({
      text: 'fraud ring',
      origin: 'CaseTriage',
      state: 'Both',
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
    expect(decodeConversationAddress(encodeConversationAddress(21))).toEqual({
      conversationId: 21,
    })
    expect(encodeConversationAddress(21, 11)).toBe('conversation:21/run:11')
    expect(decodeConversationAddress('conversation:21/run:11')).toEqual({
      conversationId: 21,
      rootRunId: 11,
    })
    expect(encodeConversationAddress(undefined)).toBe('')
    expect(encodeConversationAddress(undefined, 11)).toBe('')
    expect(decodeConversationAddress(undefined)).toBeUndefined()
    expect(decodeConversationAddress('conversation:0')).toBeUndefined()
    expect(decodeConversationAddress('run:21')).toBeUndefined()
    expect(decodeConversationAddress('conversation:21;drop')).toBeUndefined()
    expect(decodeConversationAddress('conversation:21/run:0')).toEqual({ conversationId: 21 })
    expect(decodeConversationAddress('conversation:21/turn:11')).toEqual({ conversationId: 21 })
  })

  it('adds only the run filters that were chosen to the query', () => {
    expect(
      filterQuery(
        {
          ...emptyFilter,
          turnState: 3,
          stopReason: 4,
          health: 8,
          agent: ' general ',
          level: 2,
          effort: 3,
        },
        null,
      ),
    ).toEqual({
      agent: 'general',
      turnStateId: 3,
      stopReasonId: 4,
      healthFlagId: 8,
      healthLevelId: 2,
      healthEffortId: 3,
    })
  })

  it('polls only while a live filter or a conversation with a live run is present', () => {
    expect(pollInterval(undefined, emptyFilter)).toBe(false)
    expect(pollInterval(list([row()]), emptyFilter)).toBe(false)
    expect(pollInterval(list([row({ liveTurns: 1 })]), emptyFilter)).toBe(3000)
    expect(pollInterval(undefined, { ...emptyFilter, turnState: 1 })).toBe(3000)
    expect(pollInterval(undefined, { ...emptyFilter, turnState: 2 })).toBe(false)
  })

  it('knows when a filter is about runs', () => {
    expect(filtersTurns(emptyFilter)).toBe(false)
    expect(filtersTurns({ ...emptyFilter, text: 'x', flagged: true })).toBe(false)
    expect(filtersTurns({ ...emptyFilter, agent: '  ' })).toBe(false)

    for (const patch of [
      { turnState: 2 },
      { stopReason: 4 },
      { health: 8 },
      { level: 2 },
      { effort: 2 },
      { agent: 'general' },
    ])
      expect(filtersTurns({ ...emptyFilter, ...patch })).toBe(true)
  })

  it('matches a run against every run filter at once, grades by the peak', () => {
    const run = runRow({
      stateId: 3,
      stopReasonId: 4,
      health: ['OffPlan'],
      peakHealthLevel: 'Watching',
      peakHealthEffort: 'Heavy',
    })

    expect(turnMatches(run, emptyFilter)).toBe(true)
    expect(turnMatches(run, { ...emptyFilter, turnState: 3, stopReason: 4, health: 8 })).toBe(true)
    expect(turnMatches(run, { ...emptyFilter, turnState: 2 })).toBe(false)
    expect(turnMatches(run, { ...emptyFilter, stopReason: 5 })).toBe(false)
    expect(turnMatches(run, { ...emptyFilter, health: 1 })).toBe(false)
    expect(turnMatches(run, { ...emptyFilter, agent: ' general ' })).toBe(true)
    expect(turnMatches(run, { ...emptyFilter, agent: 'gen' })).toBe(false)
    expect(turnMatches(run, { ...emptyFilter, level: 2, effort: 2 })).toBe(true)
    expect(turnMatches(run, { ...emptyFilter, level: 3 })).toBe(false)
    expect(turnMatches(run, { ...emptyFilter, effort: 3 })).toBe(false)
  })

  it('marks no run unless a run filter is applied', () => {
    const runs = [runRow(), runRow({ rootRunId: 12, stateId: 3 })]

    expect(matchingTurns(runs, undefined)).toEqual([])
    expect(matchingTurns(runs, { ...emptyFilter, text: 'x' })).toEqual([])
    expect(matchingTurns(runs, { ...emptyFilter, turnState: 3 })).toEqual([12])
  })
})

describe('ConversationSearchPage', () => {
  it('denies someone with none of permissions 89, 90 and 91 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [65, 87, 88], landlord: false })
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

    const before = searches().length

    expect(searches().at(-1)).not.toHaveProperty('text')

    await click('conversations-apply')

    expect(searches().length).toBe(before + 1)

    const sent = searches().at(-1)!

    expect(sent.text).toBe('fraud ring')
    expect(sent.origin).toBe('CaseTriage')
    expect(sent.state).toBe('Both')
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

    await harness.settle()
    const shown = (): string =>
      (harness!.byTestId('transcript-chat') as unknown as { messages: SurfaceMessage[] }).messages
        .map((message) => `${message.role} ${message.text ?? message.html ?? ''}`)
        .join('\n')

    expect(shown()).toContain('user How do I count velocity events?')
    expect(shown()).toContain('Use a **TTL counter**')
    expect(shown()).toContain('Grazing the Pasture')
    expect(harness.byTestId('conversation-audit')).toBeNull()
    expect(harness.root.querySelector('.chat-bubble')).toBeNull()
    expect(harness.root.querySelector('textarea, [contenteditable="true"]')).toBeNull()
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

describe('runs on the conversations page', () => {
  it('shows someone who reads only what was said no run health, no run filters and no runs grid', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [91], landlord: false })
    api = stubApi(routes(list([row()]), detail(row())))
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    expect(harness.byTestId('conversations-filter-text')).not.toBeNull()
    expect(harness.byTestId('conversations-filter-turn-state')).toBeNull()
    expect(harness.byTestId('conversations-filter-level')).toBeNull()
    expect(harness.byTestId('conversations-live-count')).toBeNull()
    expect(harness.byTestId('conversations-health-21')).toBeNull()

    await click('conversations-open-action-21')

    expect(harness.byTestId('conversation-entries')).not.toBeNull()
    expect(harness.byTestId('conversation-health')).toBeNull()
    expect(harness.byTestId('turns-table')).toBeNull()
    expect(harness.byTestId('turns-empty')).toBeNull()
    expect(harness.byTestId('conversation-no-transcript')).toBeNull()
  })

  it('shows someone who reads only runs the health of each conversation and nothing that was said', async () => {
    const listed = row({
      title: null,
      excerpt: 'How many cases are open?',
      liveTurns: 1,
      healthLevel: 'Watching',
      healthEffort: 'Heavy',
      health: ['OffAsk', 'NotWhatIAsked'],
      inputTokens: 3500,
      outputTokens: 250,
      cachedInputTokens: 1400,
    })

    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi(
      routes(
        list([listed], { ...runsOnly, liveCount: 1 }),
        runsDetail(listed, [
          runRow({ modelMs: 8000, toolMs: 3000, failedToolCalls: 1, health: ['OffAsk'] }),
          runRow({ rootRunId: 12, stateId: 1, stopReason: null, stopReasonId: null }),
        ]),
      ),
    )
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    expect(harness.byTestId('conversations-filter-text')).toBeNull()
    expect(harness.byTestId('conversations-filter-turn-state')).not.toBeNull()
    expect(harness.byTestId('conversations-open-21')?.textContent).toBe('Conversation 21')
    expect(harness.byTestId('grid-row-21')?.textContent).toContain('How many cases are open?')
    expect(harness.byTestId('conversations-health-21')?.textContent).toContain('Watching')
    expect(harness.byTestId('conversations-health-21')?.textContent).toContain('Heavy effort')
    expect(harness.byTestId('conversations-badge-21-OffAsk')?.textContent).toContain('Off ask')
    expect(harness.byTestId('conversations-badge-21-OffAsk')?.className).toContain('badge-warning')
    expect(harness.byTestId('conversations-badge-21-NotWhatIAsked')?.textContent).toContain(
      'Not what I asked',
    )
    expect(harness.byTestId('conversations-marks-21')?.textContent).toContain('Live')
    expect(harness.byTestId('grid-row-21')?.textContent).toContain('3.5k / 250 / 1.4k')
    expect(harness.byTestId('conversations-live-count')?.textContent).toContain('1')
    expect(harness.byTestId('conversations-live-count')?.className).toContain('badge-info')

    const options = [
      ...harness.byTestId('conversations-filter-health')!.querySelectorAll('option'),
    ].map((o) => o.textContent?.trim())

    expect(options).toContain('Off ask')
    expect(options).toContain('Not what I asked')

    await click('conversations-open-action-21')

    expect(harness.byTestId('conversation-no-transcript')).not.toBeNull()
    expect(harness.byTestId('conversation-entries')).toBeNull()
    expect(harness.byTestId('conversation-download')).toBeNull()
    expect(harness.byTestId('conversation-health-turns')?.textContent).toContain('2')
    expect(harness.byTestId('conversation-health-states')?.textContent).toContain('1 Live')
    expect(harness.byTestId('conversation-health-states')?.textContent).toContain('1 Completed')
    expect(harness.byTestId('conversation-health-split')?.textContent).toContain(
      'Model 8.0 s · tools 3.0 s',
    )
    expect(harness.byTestId('conversation-health-reliability')?.textContent).toContain('1 failed')
    expect(harness.byTestId('conversation-health-badges')?.textContent).toContain('Off ask')
    expect(harness.byTestId('turns-count')?.textContent).toBe('2')
    expect(harness.byTestId('turns-row-11')?.textContent).toContain('How many cases are open?')
    expect(harness.byTestId('turns-state-12')?.textContent).toContain('Live')
    expect(harness.byTestId('turns-open-11')?.getAttribute('href')).toBe(
      `${page}?path=conversation:21/run:11`,
    )
    expect(harness.byTestId('turns-matching')).toBeNull()
  })

  it('sends the run filters when applied and marks the runs that match in the conversation opened', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89, 91], landlord: false })
    api = stubApi(
      routes(
        list([row()], { canReadTurns: true }),
        detail(row(), {
          canReadTurns: true,
          turns: [
            runRow(),
            runRow({ rootRunId: 12, stateId: 3, stopReasonId: 4, stopReason: 'WallClock' }),
          ],
        }),
      ),
    )
    harness = await mountWith(ConversationSearchPage, {}, [], [await routerAt(page)])

    await type('conversations-filter-turn-state', '3')
    await type('conversations-filter-stop', '4')
    await type('conversations-filter-level', '2')
    await type('conversations-filter-effort', '3')
    await type('conversations-filter-health', '8')
    await type('conversations-filter-agent', 'general')

    expect(searches().at(-1)).toEqual({})

    await click('conversations-apply')

    expect(searches().at(-1)).toEqual({
      agent: 'general',
      turnStateId: 3,
      stopReasonId: 4,
      healthFlagId: 8,
      healthLevelId: 2,
      healthEffortId: 3,
    })

    await type('conversations-filter-stop', '')
    await type('conversations-filter-level', '')
    await type('conversations-filter-effort', '')
    await type('conversations-filter-health', '')
    await type('conversations-filter-agent', '')
    await click('conversations-apply')

    expect(searches().at(-1)).toEqual({ turnStateId: 3 })

    await click('conversations-open-action-21')

    expect(harness.byTestId('turns-matching')?.textContent).toContain('1')
    expect(harness.byTestId('conversation-entries')).not.toBeNull()
  })

  it('opens a run as a third beat, keeps it in the address and goes back to the conversation', async () => {
    const listed = row()

    me.mockResolvedValue({ userName: 'x', permissions: [89, 91], landlord: false })
    api = stubApi([
      runRoute(runRow({ stateId: 3, stopReason: 'WallClock', stopReasonId: 4 })),
      ...routes(
        list([listed], { canReadTurns: true }),
        detail(listed, { canReadTurns: true, turns: [runRow()] }),
      ),
    ])

    const router = await routerAt(`${page}?keep=1`)

    harness = await mountWith(ConversationSearchPage, {}, [], [router])

    await click('conversations-open-action-21')

    expect(router.currentRoute.value.query).toEqual({ keep: '1', path: 'conversation:21' })
    expect(harness.byTestId('beat-run')).toBeNull()

    await click('turns-open-11')

    expect(router.currentRoute.value.name).toBe('adminAskJoobyConversations')
    expect(router.currentRoute.value.query).toEqual({
      keep: '1',
      path: 'conversation:21/run:11',
    })
    expect(harness.byTestId('beat-run')?.getAttribute('data-state')).toBe('working')
    expect(harness.byTestId('beat-run')?.textContent).toContain('11')
    expect(harness.byTestId('beat-run')?.textContent).toContain('Wrapped up')
    expect(harness.byTestId('run-summary')?.textContent).toContain('How many cases are open?')
    expect(harness.byTestId('turns-table')).toBeNull()

    await click('run-story-back')

    expect(router.currentRoute.value.query).toEqual({ keep: '1', path: 'conversation:21' })
    expect(harness.byTestId('beat-run')).toBeNull()
    expect(harness.byTestId('turns-row-11')).not.toBeNull()

    await click('turns-open-action-11')

    expect(harness.byTestId('run-summary')).not.toBeNull()

    await click('receipt-conversations')

    expect(router.currentRoute.value.query).toEqual({ keep: '1' })
    expect(harness.byTestId('beat-run')).toBeNull()
    expect(harness.byTestId('beat-conversation')).toBeNull()
    expect(harness.byTestId('grid-row-21')).not.toBeNull()
  })

  it('goes straight to the run beat when the address names a run', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([
      runRoute(runRow()),
      ...routes(list([row()], runsOnly), runsDetail(row(), [runRow()])),
    ])
    harness = await mountWith(
      ConversationSearchPage,
      {},
      [],
      [await routerAt(`${page}?path=conversation:21/run:11`)],
    )
    await harness.settle()

    expect(harness.byTestId('beat-run')?.getAttribute('data-state')).toBe('working')
    expect(harness.byTestId('run-summary')).not.toBeNull()
    expect(harness.byTestId('grid-row-21')).toBeNull()
    expect(harness.byTestId('turns-table')).toBeNull()
  })

  it('says a conversation has no runs and keeps to the latest when there are more than are shown', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi(routes(list([row()], runsOnly), runsDetail(row({ turns: 0 }), [])))
    harness = await mountWith(
      ConversationSearchPage,
      {},
      [],
      [await routerAt(`${page}?path=conversation:21`)],
    )
    await harness.settle()

    expect(harness.byTestId('turns-empty')).not.toBeNull()
    expect(harness.byTestId('conversation-health')).toBeNull()
    expect(harness.byTestId('turns-latest')).toBeNull()

    harness.unmount()
    api.restore()
    api = stubApi(routes(list([row()], runsOnly), runsDetail(row({ turns: 450 }), [runRow()])))
    harness = await mountWith(
      ConversationSearchPage,
      {},
      [],
      [await routerAt(`${page}?path=conversation:21`)],
    )
    await harness.settle()

    expect(harness.byTestId('turns-latest')?.textContent).toContain('The latest 1 of 450')
  })
})
