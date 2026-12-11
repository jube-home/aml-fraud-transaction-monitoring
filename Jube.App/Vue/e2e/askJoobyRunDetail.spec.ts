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
import { setTheme, settleAnimations } from './support'

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [89, 90, 91] as number[],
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
  await page.route('**/api/AskJoobyConversationSearch', (route) =>
    route.fulfill({
      json: {
        landlord: false,
        hasMore: false,
        nextAfterId: null,
        liveCount: 0,
        canReadTranscript: true,
        canReadTurns: true,
        canControl: true,
        rows: [conversation],
      },
    }),
  )
  await page.route('**/api/AskJoobyConversationSearch/301', (route) =>
    route.fulfill({
      json: {
        summary: conversation,
        canReadTranscript: true,
        canReadTurns: true,
        canControl: true,
        entries: [],
        turns: [row()],
      },
    }),
  )
}

const conversation = {
  id: 301,
  guid: null,
  title: 'Limit breaches',
  createdUser: 'sam',
  runAsUser: null,
  origin: 'User',
  createdDate: '2026-11-10T09:00:00',
  lastActivityDate: '2026-11-10T09:05:00',
  deleted: false,
  deletedDate: null,
  deletedUser: null,
  messages: 2,
  turns: 1,
  flagged: false,
  guardRejected: false,
  excerpt: null,
  caseId: null,
  processInstanceId: null,
  liveTurns: 0,
  healthLevel: 'OnTrack',
  healthEffort: 'Proportionate',
  health: [],
  inputTokens: 1500,
  outputTokens: 400,
  cachedInputTokens: 0,
}

const health = (patch: Record<string, unknown> = {}) => ({
  level: 'OnTrack',
  effort: 'Proportionate',
  advice: 'Continue',
  summary: '',
  reasons: [],
  meters: [],
  peakLevel: 'OnTrack',
  peakEffort: 'Proportionate',
  ...patch,
})

const row = (patch: Record<string, unknown> = {}) => ({
  rootRunId: 101,
  createdUser: 'sam',
  createdDate: '2026-11-10T09:00:00Z',
  lastActivityDate: '2026-11-10T09:00:30Z',
  ask: 'Which accounts breached the limit?',
  agent: 'Investigator',
  routingStage: null,
  stateId: 2,
  stopReasonId: null,
  stopReason: null,
  durationMs: 12500,
  inputTokens: 1500,
  outputTokens: 400,
  cachedInputTokens: 0,
  cost: 0.0123,
  agents: 2,
  toolCalls: 3,
  modelCalls: 4,
  planSteps: 0,
  planStepsDelegated: 0,
  offPlan: 0,
  health: [],
  settingsStamp: 'abc123',
  promptAdditionsHash: 'ff00aa11',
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
  failedToolCalls: 1,
  repeatedToolCalls: 0,
  guardRejections: 1,
  verdict: null,
  flagged: false,
  resumeFromRunId: null,
  compacted: false,
  settingsChanged: false,
  ...patch,
})

const detail = (patch: Record<string, unknown> = {}) => ({
  summary: row(),
  canControl: true,
  payloadLimit: 4000,
  nodes: [
    {
      runId: 101,
      parentRunId: null,
      agent: 'Investigator',
      depth: 0,
      stateId: 2,
      durationMs: 12500,
      createdDate: '2026-11-10T09:00:00Z',
      inputTokens: 1000,
      outputTokens: 300,
      cachedInputTokens: 0,
      toolCalls: 2,
      modelCalls: 3,
      task: 'Find breaches',
      result: 'Found two accounts',
      truncated: false,
      alignment: 'None',
      planStepNumber: null,
    },
    {
      runId: 102,
      parentRunId: 101,
      agent: 'Sanctions specialist',
      depth: 1,
      stateId: 2,
      durationMs: 3000,
      createdDate: '2026-11-10T09:00:05Z',
      inputTokens: 500,
      outputTokens: 100,
      cachedInputTokens: 0,
      toolCalls: 1,
      modelCalls: 1,
      task: 'Screen the names',
      result: 'No hits',
      truncated: false,
      alignment: 'OnPlan',
      planStepNumber: 1,
    },
  ],
  toolCalls: [
    {
      id: 7,
      runId: 101,
      tool: 'QueryAccounts',
      statusId: 1,
      durationMs: 800,
      createdDate: '2026-11-10T09:00:02Z',
      arguments: '{"limit":5}',
      result: 'cut result',
      truncated: true,
    },
    {
      id: 8,
      runId: 102,
      tool: 'ScreenName',
      statusId: 2,
      durationMs: 200,
      createdDate: '2026-11-10T09:00:06Z',
      arguments: '{"name":"x"}',
      result: 'timeout',
      truncated: false,
    },
  ],
  modelCalls: [
    {
      id: 1,
      runId: 101,
      inputTokens: 700,
      outputTokens: 120,
      cachedInputTokens: 0,
      finishReason: 'stop',
      durationMs: 2100,
      firstChunkMs: 400,
      createdDate: '2026-11-10T09:00:01Z',
    },
  ],
  findings: [{ flag: 'Bounce', runId: 102, subject: 'Sanctions specialist', count: 2 }],
  guardRejections: [{ ruleName: 'NoPii', pipeline: 'answer', createdDate: '2026-11-10T09:00:20Z' }],
  path: {
    hasPlan: true,
    stepStatusFromEvents: false,
    revisions: [],
    steps: [
      {
        number: 1,
        step: 'Screen the names',
        specialist: 'Sanctions specialist',
        stable: null,
        check: null,
        statusId: 5,
        delegations: 1,
      },
    ],
    items: [
      {
        sequence: 1,
        kindId: 1,
        name: null,
        runId: null,
        toolCallId: null,
        statusId: 1,
        durationMs: null,
        startedDate: '2026-11-10T09:00:00Z',
        alignment: 'None',
        planStepNumber: null,
        descendants: 0,
      },
      {
        sequence: 2,
        kindId: 3,
        name: 'Sanctions specialist',
        runId: 102,
        toolCallId: null,
        statusId: 1,
        durationMs: 3000,
        startedDate: '2026-11-10T09:00:05Z',
        alignment: 'OnPlan',
        planStepNumber: 1,
        descendants: 0,
      },
    ],
    marker: null,
  },
  events: [
    { id: 1, kindId: 9, detail: null, createdUser: 'sam', createdDate: '2026-11-10T09:00:10Z' },
    {
      id: 2,
      kindId: 15,
      detail: '{"messages":12,"kept":4}',
      createdUser: null,
      createdDate: '2026-11-10T09:00:12Z',
    },
  ],
  turnHealth: health(),
  ...patch,
})

test.describe('Ask Jooby run detail', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  const url = '/administration/ask-jooby/conversations?path=conversation:301/run:101'

  test('shows the summary, routing, stamps, health, tree and path of a run', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({
        json: detail({
          summary: row({
            routingStage: 'Router',
            processInstanceId: 9,
            health: ['OffPlan'],
            cost: 0.0123,
          }),
        }),
      }),
    )
    await page.goto(url)

    await expect(page.getByTestId('adminAskJoobyRun-page')).toBeVisible()
    await expect(page.getByTestId('beat-run')).toContainText('101')
    await expect(page.getByTestId('run-time-split')).toContainText('Model 6.0 s · tools 1.0 s')
    await expect(page.getByTestId('run-slowest-tool')).toContainText('QueryAccounts')
    await expect(page.getByTestId('run-work')).toContainText('2 / 3')
    await expect(page.getByTestId('run-reliability')).toContainText('1 failed')
    await expect(page.getByTestId('run-summary')).toContainText(
      'Which accounts breached the limit?',
    )
    await expect(page.getByTestId('run-routing')).toContainText('Investigator')
    await expect(page.getByTestId('run-stamp')).toHaveText('abc123')
    await expect(page.getByTestId('run-prompt-additions')).toHaveText('ff00aa11')
    await expect(page.getByTestId('run-process')).toContainText('9')
    await expect(page.getByTestId('run-tokens')).toContainText('1.5k')
    await expect(page.getByTestId('run-health')).toBeVisible()
    await expect(page.getByTestId('run-healthy')).toHaveCount(0)
    await expect(page.getByTestId('run-turn-health')).toBeVisible()
    await expect(page.getByTestId('run-node-101')).toBeVisible()
    await expect(page.getByTestId('run-node-102')).toContainText('Sanctions specialist')
    await expect(page.getByTestId('path-view')).toBeVisible()
    await expect(page.getByTestId('path-step-1')).toBeVisible()
    await expect(page.getByTestId('run-controls')).toHaveCount(0)
  })

  test('says a clean run has no health flags', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => route.fulfill({ json: detail() }))
    await page.goto(url)
    await expect(page.getByTestId('run-healthy')).toBeVisible()
    await expect(page.getByTestId('turn-health-quiet')).toBeVisible()
  })

  test('shows turn health reasons, advice and meters for a run that is off track', async ({
    page,
  }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({
        json: detail({
          turnHealth: health({
            level: 'OffTrack',
            effort: 'Heavy',
            advice: 'AnswerNow',
            peakLevel: 'OffTrack',
            peakEffort: 'Heavy',
            reasons: [
              {
                code: 'MeterNearLimit',
                severity: 'OffTrack',
                value: 95,
                limit: 100,
                text: '',
                subject: 'ToolCalls',
              },
            ],
            meters: [{ key: 'ToolCalls', used: 95, limit: 100, percent: 95 }],
          }),
        }),
      }),
    )
    await page.goto(url)
    await expect(page.getByTestId('turn-health-level')).toBeVisible()
    await expect(page.getByTestId('turn-health-advice')).toBeVisible()
    await expect(page.getByTestId('turn-health-reasons')).toBeVisible()
    await expect(page.getByTestId('turn-health-meters')).toBeVisible()
    await expect(page.getByTestId('turn-health-quiet')).toHaveCount(0)
    await expect(page.getByTestId('turn-health-measures')).toHaveCount(0)
  })

  test('shows every effort measure against what counts as heavy', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({
        json: detail({
          turnHealth: health({
            effort: 'Heavy',
            peakEffort: 'Heavy',
            measures: [
              { code: 'EffortToolCalls', value: 3, heavy: 20, grade: 'Proportionate' },
              { code: 'EffortRagSearches', value: 7, heavy: 6, grade: 'Heavy' },
            ],
          }),
        }),
      }),
    )
    await page.goto(url)
    await expect(page.getByTestId('turn-health-measures')).toContainText(
      'Effort against what counts as heavy',
    )
    await expect(page.getByTestId('turn-health-measure-EffortToolCalls')).toContainText('3 of 20')
    await expect(page.getByTestId('turn-health-measure-EffortRagSearches')).toContainText('7 of 6')
  })

  test('switches between tools, model calls, health and events, and filters by a node', async ({
    page,
  }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => route.fulfill({ json: detail() }))
    await page.goto(url)

    await page.getByTestId('run-tab-tools').click()
    await expect(page.getByTestId('run-tool-7')).toContainText('QueryAccounts')
    await expect(page.getByTestId('run-tool-8')).toContainText('ScreenName')
    await expect(page.getByTestId('run-task')).toBeVisible()

    await page.getByTestId('run-node-102').click()
    await expect(page.getByTestId('run-tool-7')).toHaveCount(0)
    await expect(page.getByTestId('run-tool-8')).toBeVisible()
    await expect(page.getByTestId('run-task')).toContainText('Screen the names')
    await page.getByTestId('run-node-102').click()
    await expect(page.getByTestId('run-tool-7')).toBeVisible()

    await page.getByTestId('run-tab-models').click()
    await expect(page.getByTestId('run-models')).toContainText('stop')

    await page.getByTestId('run-tab-health').click()
    await expect(page.getByTestId('run-findings')).toContainText('Sanctions specialist')
    await expect(page.getByTestId('run-findings')).toContainText('x2')
    await expect(page.getByTestId('run-findings')).toContainText('NoPii')

    await page.getByTestId('run-tab-events').click()
    await expect(page.getByTestId('run-event-1')).toBeVisible()
    await expect(page.getByTestId('run-event-note-2')).toContainText('12')
  })

  test('shows the empty tool, model, event and finding states', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({
        json: detail({
          toolCalls: [],
          modelCalls: [],
          events: [],
          findings: [],
          guardRejections: [],
        }),
      }),
    )
    await page.goto(url)
    await page.getByTestId('run-tab-tools').click()
    await expect(page.getByTestId('run-tools')).toContainText('No')
    await page.getByTestId('run-tab-events').click()
    await expect(page.getByTestId('run-events')).toContainText('No')
    await page.getByTestId('run-tab-health').click()
    await expect(page.getByTestId('run-findings')).toContainText('No')
  })

  test('fetches the full text of a truncated tool call for a controller', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => route.fulfill({ json: detail() }))
    await page.route('**/api/AskJoobyRunMonitor/101/ToolCalls/7', (route) =>
      route.fulfill({
        json: {
          id: 7,
          runId: 101,
          tool: 'QueryAccounts',
          statusId: 1,
          durationMs: 800,
          createdDate: '2026-11-10T09:00:02Z',
          arguments: '{"limit":5}',
          result: 'the complete result text',
          truncated: false,
        },
      }),
    )
    await page.goto(url)
    await page.getByTestId('run-tab-tools').click()
    await page.getByTestId('run-tool-full-7').click()
    await expect(page.getByTestId('run-tool-7')).toContainText('the complete result text')
    await expect(page.getByTestId('run-tool-full-7')).toHaveCount(0)
  })

  test('offers no full-text button to a reader without control', async ({ page }) => {
    await stub(page, { permissions: [89] })
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({ json: detail({ canControl: false }) }),
    )
    await page.goto(url)
    await page.getByTestId('run-tab-tools').click()
    await expect(page.getByTestId('run-tool-7')).toBeVisible()
    await expect(page.getByTestId('run-tool-full-7')).toHaveCount(0)
  })

  const live = () => detail({ summary: row({ stateId: 1, durationMs: null, stopReason: null }) })

  test('stops a live turn after confirming, and can cancel the confirmation', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => route.fulfill({ json: live() }))
    await page.route('**/api/AskJoobyRunMonitor/101/Stop', (route) =>
      route.fulfill({
        json: { rootRunId: 101, outcome: 'Accepted', stateId: 1, stopReason: null },
      }),
    )
    await page.goto(url)

    await page.getByTestId('run-stop').click()
    await expect(page.getByTestId('run-stop-confirm-text')).toBeVisible()
    await page.getByTestId('run-stop-cancel').click()
    await expect(page.getByTestId('run-stop')).toBeVisible()

    await page.getByTestId('run-stop').click()
    const post = page.waitForRequest((request) => request.url().endsWith('/101/Stop'))
    await page.getByTestId('run-stop-confirm').click()
    expect((await post).method()).toBe('POST')
    await expect(page.getByTestId('toasts')).toContainText(/./)
  })

  test('shows a stopping turn and offers force stop', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({
        json: detail({ summary: row({ stateId: 1, stopRequestedDate: '2026-11-10T09:00:40Z' }) }),
      }),
    )
    await page.goto(url)
    await expect(page.getByTestId('run-stopping')).toBeVisible()
    await page.getByTestId('run-stop').click()
    await expect(page.getByTestId('run-stop-confirm-text')).toBeVisible()
  })

  test('steers a live turn with the typed text and refuses blank text', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => route.fulfill({ json: live() }))
    await page.route('**/api/AskJoobyRunMonitor/101/Steer', (route) =>
      route.fulfill({
        json: { rootRunId: 101, outcome: 'Accepted', stateId: 1, stopReason: null },
      }),
    )
    await page.goto(url)

    await expect(page.getByTestId('run-steer-send')).toBeDisabled()
    await page.getByTestId('run-steer-text').fill('   ')
    await expect(page.getByTestId('run-steer-send')).toBeDisabled()
    await page.getByTestId('run-steer-text').fill('Focus on card accounts')
    const post = page.waitForRequest((request) => request.url().endsWith('/101/Steer'))
    await page.getByTestId('run-steer-send').click()
    expect((await post).postDataJSON()).toEqual({ text: 'Focus on card accounts' })
    await expect(page.getByTestId('run-steer-text')).toHaveValue('')
  })

  test('toasts the refusal when stopping fails (500) and when it is forbidden (403)', async ({
    page,
  }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => route.fulfill({ json: live() }))
    let status = 500
    await page.route('**/api/AskJoobyRunMonitor/101/Stop', (route) =>
      route.fulfill({ status, json: {} }),
    )
    await page.goto(url)

    await page.getByTestId('run-stop').click()
    await page.getByTestId('run-stop-confirm').click()
    await expect(page.getByTestId('toasts')).toContainText(/./)
    status = 403
    await page.getByTestId('run-stop-confirm').click()
    await expect(page.getByTestId('toasts').getByText(/./).nth(1)).toBeVisible()
  })

  test('offers no controls on a finished run or to a reader', async ({ page }) => {
    await stub(page, { permissions: [89] })
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({ json: detail({ canControl: false, summary: row({ stateId: 1 }) }) }),
    )
    await page.goto(url)
    await expect(page.getByTestId('run-summary')).toBeVisible()
    await expect(page.getByTestId('run-controls')).toHaveCount(0)
  })

  test('shows the failure when the run cannot be loaded (500) and for an unknown run (404)', async ({
    page,
  }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) =>
      route.fulfill({ status: 500, json: {} }),
    )
    await page.goto(url)
    await expect(page.getByTestId('run-failed')).toBeVisible()
    await expect(page.getByTestId('run-summary')).toHaveCount(0)

    await page.route('**/api/AskJoobyRunMonitor/999', (route) =>
      route.fulfill({ status: 404, json: {} }),
    )
    await page.goto('/administration/ask-jooby/conversations?path=conversation:301/run:999')
    await expect(page.getByTestId('run-failed')).toBeVisible()
  })

  test('is denied without a runs permission and never loads the run', async ({ page }) => {
    await stub(page, { permissions: [91] })
    let asked = 0
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => {
      asked++

      return route.fulfill({ json: detail() })
    })
    await page.goto(url)
    await expect(page.getByTestId('run-denied')).toBeVisible()
    expect(asked).toBe(0)
  })

  test('goes back to the conversation from the run and on to the list', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => route.fulfill({ json: detail() }))
    await page.goto(url)
    await expect(page.getByTestId('run-summary')).toBeVisible()

    await page.getByTestId('run-story-back').click()
    await expect(page).toHaveURL(/path=section:askJoobyConversations~conversation(:|%3A)301$/)
    await expect(page.getByTestId('turns-open-101')).toHaveText(
      'Which accounts breached the limit?',
    )
    await expect(page.getByTestId('adminAskJoobyRun-page')).toHaveCount(0)

    await page.getByTestId('turns-open-101').click()
    await expect(page).toHaveURL(
      /path=section:askJoobyConversations~conversation(:|%3A)301(\/|%2F)run(:|%3A)101/,
    )
    await expect(page.getByTestId('run-summary')).toBeVisible()

    await page.getByTestId('receipt-conversations').click()
    await expect(page.getByTestId('conversations-open-301')).toBeVisible()
    await expect(page).not.toHaveURL(/~/)
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stub(page)
    await page.route('**/api/AskJoobyRunMonitor/101', (route) => route.fulfill({ json: live() }))
    await page.goto(url)
    await expect(page.getByTestId('run-controls')).toBeVisible()
    await settleAnimations(page)

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }
  })
})
