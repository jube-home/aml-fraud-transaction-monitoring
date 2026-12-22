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

import AxeBuilder from '@axe-core/playwright'
import { expect, type Page } from '@playwright/test'
import { test } from './fixtures'
import { bodyParams, setTheme, settleAnimations } from './support'

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [91] as number[],
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

async function stub(page: Page, overrides: Record<string, unknown> = {}) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...base, ...overrides } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
}

const row = (patch: Record<string, unknown> = {}) => ({
  id: 301,
  guid: null,
  title: 'Velocity rules',
  createdUser: 'sam',
  runAsUser: null,
  origin: 'User',
  createdDate: '2026-11-10T09:00:00',
  lastActivityDate: '2026-11-10T09:05:00',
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
})

const list = (rows: unknown[], patch: Record<string, unknown> = {}) => ({
  landlord: false,
  hasMore: false,
  nextAfterId: null,
  liveCount: 0,
  canReadTranscript: true,
  canReadTurns: false,
  canControl: false,
  rows,
  ...patch,
})

const run = (patch: Record<string, unknown> = {}) => ({
  rootRunId: 101,
  createdUser: 'sam',
  createdDate: '2026-11-10T09:00:00Z',
  lastActivityDate: '2026-11-10T09:00:30Z',
  ask: 'Which accounts breached the limit?',
  agent: 'Investigator',
  routingStage: 'Embedding',
  stateId: 2,
  stopReasonId: null,
  stopReason: null,
  durationMs: 12500,
  inputTokens: 1500,
  outputTokens: 400,
  cachedInputTokens: 600,
  cost: 0.0123,
  agents: 2,
  toolCalls: 3,
  modelCalls: 4,
  planSteps: 3,
  planStepsDelegated: 2,
  offPlan: 0,
  health: [],
  settingsStamp: 'abc123',
  promptAdditionsHash: null,
  stopRequestedDate: null,
  healthLevel: 'OnTrack',
  healthEffort: 'Proportionate',
  peakHealthLevel: 'OnTrack',
  peakHealthEffort: 'Proportionate',
  processInstanceId: null,
  conversationId: 301,
  modelMs: 6000,
  toolMs: 1000,
  firstChunkMs: 400,
  slowestTool: 'QueryAccounts',
  slowestToolMs: 800,
  failedToolCalls: 0,
  repeatedToolCalls: 0,
  guardRejections: 0,
  verdict: null,
  flagged: false,
  resumeFromRunId: null,
  compacted: false,
  settingsChanged: false,
  ...patch,
})

const runs = () => [
  run({ verdict: 'Yes' }),
  run({
    rootRunId: 102,
    ask: 'Carry on with the rest',
    stateId: 3,
    stopReasonId: 4,
    stopReason: 'WallClock',
    health: ['WrapUp', 'OffPlan'],
    offPlan: 1,
    healthLevel: 'Watching',
    healthEffort: 'Heavy',
    peakHealthLevel: 'OffTrack',
    peakHealthEffort: 'Heavy',
    failedToolCalls: 2,
    repeatedToolCalls: 1,
    verdict: 'Partial',
    flagged: true,
    resumeFromRunId: 101,
    compacted: true,
    settingsChanged: true,
    processInstanceId: 9,
  }),
]

const opened = (summary: unknown, patch: Record<string, unknown> = {}) => ({
  summary,
  canReadTranscript: true,
  canReadTurns: true,
  canControl: false,
  entries: [
    {
      kind: 'Message',
      id: 1,
      role: 'User',
      text: 'Which accounts breached the limit?',
      createdDate: '2026-11-10T09:00:00+00:00',
      attachments: null,
    },
  ],
  turns: runs(),
  ...patch,
})

const runsOnly = { canReadTranscript: false, canReadTurns: true }

const isList = (url: URL) => url.pathname === '/api/AskJoobyConversationSearch'

const url = '/administration/ask-jooby/conversations'

test.describe('Ask Jooby conversation search', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('lists conversations with owner, origin, marks and the matched words', async ({ page }) => {
    await stub(page)
    await page.route(isList, (route) =>
      route.fulfill({
        json: list([
          row(),
          row({
            id: 302,
            title: null,
            origin: 'CaseNarrative',
            createdUser: 'AskJooby',
            runAsUser: 'Administrator',
            deleted: true,
            deletedUser: 'Administrator',
            flagged: true,
            excerpt: null,
            caseId: 77,
          }),
        ]),
      }),
    )
    await page.goto(url)

    await expect(page.getByTestId('adminAskJoobyConversations-page')).toBeVisible()
    await expect(page.getByTestId('conversations-open-301')).toHaveText('Velocity rules')
    await expect(page.getByTestId('conversations-origin-302')).toHaveText('Case narrative')
    await expect(page.getByTestId('conversations-marks-302')).toContainText('Deleted')
    await expect(page.locator('mark')).toHaveText('velocity')
    await expect(page.getByTestId('conversations-filter-tenant')).toHaveCount(0)
  })

  test('is denied to someone without the permission', async ({ page }) => {
    let asked = 0

    await stub(page, { permissions: [65, 87] })
    await page.route(isList, (route) => {
      asked++

      return route.fulfill({ json: list([]) })
    })
    await page.goto(url)

    await expect(page.getByTestId('conversations-denied')).toBeVisible()
    await expect(page.getByTestId('conversations-list')).toHaveCount(0)
    expect(asked).toBe(0)
  })

  test('shows the health of each conversation, the live count and the run filters to a reader of runs', async ({
    page,
  }) => {
    const seen: URLSearchParams[] = []

    await stub(page, { permissions: [89, 91] })
    await page.route(isList, (route) => {
      seen.push(bodyParams(route))

      return route.fulfill({
        json: list(
          [
            row({
              liveTurns: 1,
              healthLevel: 'OffTrack',
              healthEffort: 'Heavy',
              health: ['WrapUp', 'OffPlan'],
              inputTokens: 3000,
              outputTokens: 800,
              cachedInputTokens: 1200,
            }),
            row({ id: 302, title: 'Quiet one', healthLevel: 'OnTrack' }),
          ],
          { canReadTurns: true, liveCount: 1 },
        ),
      })
    })
    await page.goto(url)

    await expect(page.getByTestId('conversations-health-301')).toContainText('Off track')
    await expect(page.getByTestId('conversations-health-301')).toContainText('Heavy effort')
    await expect(page.getByTestId('conversations-health-302')).toHaveText('On track')
    await expect(page.getByTestId('conversations-badge-301-WrapUp')).toBeVisible()
    await expect(page.getByTestId('conversations-marks-301')).toContainText('Live')
    await expect(page.getByTestId('conversations-live-count')).toContainText('1')
    await expect(page.getByRole('grid').first()).toContainText('3.0k / 800 / 1.2k')

    await page.getByTestId('conversations-filter-turn-state').selectOption({ value: '3' })
    await page.getByTestId('conversations-filter-stop').selectOption({ value: '4' })
    await page.getByTestId('conversations-filter-level').selectOption({ value: '2' })
    await page.getByTestId('conversations-filter-effort').selectOption({ value: '3' })
    await page.getByTestId('conversations-filter-health').selectOption({ value: '8' })
    await page.getByTestId('conversations-filter-agent').fill('Investigator')
    await page.getByTestId('conversations-apply').click()

    await expect.poll(() => seen.at(-1)?.get('turnStateId')).toBe('3')
    expect(Object.fromEntries(seen.at(-1)!.entries())).toMatchObject({
      turnStateId: '3',
      stopReasonId: '4',
      healthLevelId: '2',
      healthEffortId: '3',
      healthFlagId: '8',
      agent: 'Investigator',
    })

    await page.getByTestId('conversations-clear').click()
    await expect(page.getByTestId('conversations-filter-turn-state')).toHaveValue('')
    await expect(page.getByTestId('conversations-filter-agent')).toHaveValue('')
    await expect.poll(() => seen.at(-1)?.has('turnStateId')).toBe(false)
  })

  test('keeps run health, run filters and the runs grid from someone who reads only what was said', async ({
    page,
  }) => {
    await stub(page)
    await page.route(isList, (route) => route.fulfill({ json: list([row()]) }))
    await page.route('**/api/AskJoobyConversationSearch/301', (route) =>
      route.fulfill({ json: opened(row(), { canReadTurns: false, turns: [] }) }),
    )
    await page.goto(url)

    await expect(page.getByTestId('conversations-open-301')).toBeVisible()
    await expect(page.getByTestId('conversations-filter-text')).toBeVisible()
    await expect(page.getByTestId('conversations-filter-turn-state')).toHaveCount(0)
    await expect(page.getByTestId('conversations-live-count')).toHaveCount(0)
    await expect(page.getByTestId('conversations-health-301')).toHaveCount(0)

    await page.getByTestId('conversations-open-301').click()
    await expect(page.getByTestId('conversation-entries')).toBeVisible()
    await expect(page.getByTestId('conversation-health')).toHaveCount(0)
    await expect(page.getByTestId('turns-table')).toHaveCount(0)
  })

  test('shows a reader of runs the runs of a conversation and nothing that was said', async ({
    page,
  }) => {
    const listed = row({
      title: null,
      excerpt: 'Which accounts breached the limit?',
      healthLevel: 'OffTrack',
    })

    await stub(page, { permissions: [89] })
    await page.route(isList, (route) => route.fulfill({ json: list([listed], runsOnly) }))
    await page.route('**/api/AskJoobyConversationSearch/301', (route) =>
      route.fulfill({ json: opened(listed, { ...runsOnly, entries: [] }) }),
    )
    await page.goto(url)

    await expect(page.getByTestId('conversations-open-301')).toHaveText('Conversation 301')
    await expect(page.getByTestId('conversations-filter-text')).toHaveCount(0)
    await expect(page.getByTestId('conversations-filter-turn-state')).toBeVisible()

    await page.getByTestId('conversations-open-301').click()
    await expect(page.getByTestId('conversation-no-transcript')).toBeVisible()
    await expect(page.getByTestId('conversation-entries')).toHaveCount(0)
    await expect(page.getByTestId('conversation-download')).toHaveCount(0)
    await expect(page.getByTestId('turns-open-101')).toBeVisible()
  })

  test('shows the health strip and one row for each run on the conversation, with the matching runs marked', async ({
    page,
  }) => {
    await stub(page, { permissions: [89, 91] })
    await page.route(isList, (route) =>
      route.fulfill({ json: list([row()], { canReadTurns: true }) }),
    )
    await page.route('**/api/AskJoobyConversationSearch/301', (route) =>
      route.fulfill({ json: opened(row({ turns: 450 })) }),
    )
    await page.goto(url)

    await page.getByTestId('conversations-filter-turn-state').selectOption({ value: '3' })
    await page.getByTestId('conversations-apply').click()
    await page.getByTestId('conversations-open-301').click()

    await expect(page.getByTestId('conversation-health-level')).toHaveText('Off track')
    await expect(page.getByTestId('conversation-health-effort')).toHaveText('Heavy effort')
    await expect(page.getByTestId('conversation-health-turns')).toContainText('2')
    await expect(page.getByTestId('conversation-health-states')).toContainText('1 Completed')
    await expect(page.getByTestId('conversation-health-states')).toContainText('1 Wrapped up')
    await expect(page.getByTestId('conversation-health-tokens')).toContainText('3.0k / 800 / 1.2k')
    await expect(page.getByTestId('conversation-health-cost')).toContainText('0.0246')
    await expect(page.getByTestId('conversation-health-time')).toContainText('25.0 s')
    await expect(page.getByTestId('conversation-health-split')).toContainText(
      'Model 12.0 s · tools 2.0 s',
    )
    await expect(page.getByTestId('conversation-health-calls')).toContainText('6')
    await expect(page.getByTestId('conversation-health-reliability')).toContainText(
      '2 failed · 1 repeated',
    )
    await expect(page.getByTestId('conversation-health-badges')).toContainText('Off plan')
    await expect(page.getByTestId('conversation-health-badges')).toContainText(
      'Answers that did not fully address the request: 1',
    )

    await expect(page.getByTestId('turns-count')).toHaveText('2')
    await expect(page.getByTestId('turns-matching')).toContainText('1')
    await expect(page.getByTestId('turns-latest')).toContainText('The latest 2 of 450')
    await expect(page.getByTestId('turns-open-101')).toHaveText(
      'Which accounts breached the limit?',
    )
    await expect(page.getByTestId('turns-state-101')).toHaveText('Completed')
    await expect(page.getByTestId('turns-state-102')).toHaveText('Wrapped up')
    await expect(page.getByTestId('turns-health-102')).toContainText('Watching')
    await expect(page.getByTestId('turns-badge-102-OffPlan')).toBeVisible()
    await expect(page.getByTestId('turns-continuity-102')).toContainText('Continued from run 101')
    await expect(page.getByTestId('turns-continuity-102')).toContainText('Settings changed')
    await expect(page.getByTestId('turns-continuity-101')).toHaveCount(0)

    const grid = page.getByTestId('turns-table')

    await expect(grid.locator('[aria-current="true"]')).toHaveCount(1)
    await expect(grid.locator('[aria-current="true"]')).toContainText('Carry on with the rest')
    await expect(page.getByTestId('conversation-entries')).toBeVisible()

    await grid.evaluate((element) => {
      for (const node of element.querySelectorAll('*')) node.scrollLeft = 100_000
    })
    await page.getByTestId('turns-process-102').scrollIntoViewIfNeeded()

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }
  })

  test('links a run started by a process to its instance', async ({ page }) => {
    await stub(page, { permissions: [89] })
    await page.route(isList, (route) => route.fulfill({ json: list([row()], runsOnly) }))
    await page.route('**/api/AskJoobyConversationSearch/301', (route) =>
      route.fulfill({ json: opened(row(), { ...runsOnly, entries: [] }) }),
    )
    await page.goto(`${url}?path=conversation:301`)

    await page.getByTestId('turns-process-102').click()
    await expect(page).toHaveURL(/\/administration\/processes\/instances\/9/)
  })

  test('sends the former runs address to the conversations and the address of one run to that run', async ({
    page,
  }) => {
    await stub(page, { permissions: [89] })
    await page.route(isList, (route) => route.fulfill({ json: list([row()], runsOnly) }))
    await page.route('**/api/AskJoobyConversationSearch/301', (route) =>
      route.fulfill({ json: opened(row(), { ...runsOnly, entries: [] }) }),
    )
    await page.route('**/api/AskJoobyConversationSearch/Turns/101', (route) =>
      route.fulfill({ json: { rootRunId: 101, conversationId: 301 } }),
    )
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({ status: 500, json: {} }),
    )

    await page.goto('/administration/ask-jooby/runs')
    await expect(page).toHaveURL(/section:askJoobyConversations$/)
    await expect(page.getByTestId('conversations-open-301')).toBeVisible()

    await page.goto('/administration/ask-jooby/runs/101')
    await expect(page).toHaveURL(
      /path=section:askJoobyConversations~conversation(:|%3A)301(\/|%2F)run(:|%3A)101/,
    )
    await expect(page.getByTestId('beat-run')).toContainText('101')
    await expect(page.getByTestId('adminAskJoobyRun-page')).toBeVisible()

    await page.goto('/administration/ask-jooby/runs/999')
    await expect(page).toHaveURL(/section:askJoobyConversations$/)
    await expect(page.getByTestId('conversations-open-301')).toBeVisible()
  })

  test('sends the applied filters to the server', async ({ page }) => {
    const seen: string[] = []

    await stub(page, { landlord: true })
    await page.route(isList, (route) => {
      seen.push(bodyParams(route).toString())

      return route.fulfill({ json: list([row()], { landlord: true }) })
    })
    await page.goto(url)
    await expect(page.getByTestId('conversations-open-301')).toBeVisible()

    await page.getByTestId('conversations-filter-text').fill('fraud ring')
    await page.getByTestId('conversations-filter-origin').selectOption('CaseTriage')
    await page.getByTestId('conversations-filter-state').selectOption('Both')
    await page.getByTestId('conversations-filter-flagged').check()
    await page.getByTestId('conversations-apply').click()

    await expect.poll(() => seen.at(-1)).toContain('origin=CaseTriage')

    const sent = new URLSearchParams(seen.at(-1))

    expect(sent.get('text')).toBe('fraud ring')
    expect(sent.get('state')).toBe('Both')
    expect(sent.get('flagged')).toBe('true')
  })

  test('opens a conversation as a read only transcript', async ({ page }) => {
    const opened = row({
      deleted: true,
      deletedUser: 'sam',
      deletedDate: '2026-11-11T08:00:00',
      origin: 'CaseTriage',
      caseId: 77,
    })

    await stub(page)
    await page.route(isList, (route) => route.fulfill({ json: list([opened]) }))
    await page.route('**/api/AskJoobyConversationSearch/301', (route) =>
      route.fulfill({
        json: {
          summary: opened,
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
              createdDate: '2026-11-10T09:00:00+00:00',
              attachments: null,
            },
            {
              kind: 'Step',
              text: 'Grazing the Pasture',
              detail: null,
              iconId: null,
              createdDate: '2026-11-10T09:00:01+00:00',
            },
            {
              kind: 'Message',
              id: 2,
              role: 'Assistant',
              text: 'Use a TTL counter.',
              createdDate: '2026-11-10T09:00:05+00:00',
              attachments: null,
            },
          ],
        },
      }),
    )
    await page.goto(url)
    await page.getByTestId('conversations-open-301').click()

    await expect(page.getByTestId('adminAskJoobyConversation-record')).toBeVisible()
    await expect(page).toHaveURL(/path=section:askJoobyConversations~conversation(:|%3A)301/)
    await expect(page.getByTestId('conversation-deleted')).toContainText('sam')
    const chat = page.getByTestId('conversation-entries').locator('deep-chat')

    await expect(chat.getByText('How do I count velocity events?')).toBeVisible()
    await expect(chat.getByText('Use a TTL counter.')).toBeVisible()
    await expect(chat.locator('#text-input')).toHaveAttribute('aria-disabled', 'true')
    await expect(page.getByTestId('conversation-case')).toHaveAttribute('href', '/cases/77')
    await expect(chat.getByText('Grazing the Pasture')).toBeVisible()

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stub(page)
    await page.route(isList, (route) =>
      route.fulfill({ json: list([row(), row({ id: 302, deleted: true, flagged: true })]) }),
    )
    await page.goto(url)
    await expect(page.getByTestId('conversations-open-301')).toBeVisible()

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }
  })
})
