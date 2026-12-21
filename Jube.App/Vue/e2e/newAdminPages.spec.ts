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
import { expect, type Page, type Request } from '@playwright/test'
import { test } from './fixtures'
import { settleAnimations } from './support'

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const iso = '2026-11-10T09:00:00Z'

async function stub(page: Page, permissions: number[]) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...base, permissions } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
}

function body(request: Request): Record<string, unknown> {
  return request.postDataJSON() as Record<string, unknown>
}

const erasure = (patch: Record<string, unknown> = {}) => ({
  guid: 'e0000000-0000-0000-0000-000000000001',
  keyName: 'AccountId',
  keyValue: 'ACC-1',
  reason: 'DSR-77',
  stateId: 1,
  refusalReasonId: null,
  archiveRowsFound: 4,
  archiveRowsRemoved: null,
  graphNodesRemoved: null,
  graphEdgesRemoved: null,
  casePayloadsNulled: null,
  requestedUser: 'sam',
  requestedDate: iso,
  decidedUser: null,
  decidedDate: null,
  decisionNote: null,
  executedDate: null,
  ...patch,
})

test.describe('Erasure and subject access page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('lists requests and lets a different approver approve one', async ({ page }) => {
    await stub(page, [78, 79])
    await page.route('**/api/Erasure', (route) => route.fulfill({ json: [erasure()] }))
    const approve = page.waitForRequest('**/api/Erasure/Approve')
    await page.route('**/api/Erasure/Approve', (route) =>
      route.fulfill({ json: erasure({ stateId: 2 }) }),
    )
    await page.goto('/administration/erasure')

    await expect(page.getByTestId('erasure-state-e0000000-0000-0000-0000-000000000001')).toHaveText(
      'Pending approval',
    )
    await page.getByTestId('erasure-approve-e0000000-0000-0000-0000-000000000001').click()
    expect(body(await approve)).toMatchObject({ guid: 'e0000000-0000-0000-0000-000000000001' })
  })

  test('never offers the requester approve or reject, only retract', async ({ page }) => {
    await stub(page, [78, 79])
    await page.route('**/api/Erasure', (route) =>
      route.fulfill({ json: [erasure({ requestedUser: 'alex' })] }),
    )
    await page.goto('/administration/erasure')

    await expect(
      page.getByTestId('erasure-retract-e0000000-0000-0000-0000-000000000001'),
    ).toBeVisible()
    await expect(
      page.getByTestId('erasure-approve-e0000000-0000-0000-0000-000000000001'),
    ).toHaveCount(0)
    await expect(
      page.getByTestId('erasure-reject-e0000000-0000-0000-0000-000000000001'),
    ).toHaveCount(0)
  })

  test('rejecting needs a reason', async ({ page }) => {
    await stub(page, [79])
    await page.route('**/api/Erasure', (route) => route.fulfill({ json: [erasure()] }))
    await page.goto('/administration/erasure')

    const reject = page.getByTestId('erasure-reject-e0000000-0000-0000-0000-000000000001')
    await expect(reject).toBeDisabled()
    await page.getByTestId('erasure-note-e0000000-0000-0000-0000-000000000001').fill('No grounds')
    await expect(reject).toBeEnabled()
  })

  test('previews a subject, shows the refusal reason and sends the request body', async ({
    page,
  }) => {
    await stub(page, [78])
    await page.route('**/api/Erasure', (route) => route.fulfill({ json: [] }))
    await page.route('**/api/Erasure/Preview', (route) =>
      route.fulfill({ json: { archiveRows: 3, refusalReasonId: 2 } }),
    )
    const request = page.waitForRequest('**/api/Erasure/Request')
    await page.route('**/api/Erasure/Request', (route) => route.fulfill({ json: erasure() }))
    await page.goto('/administration/erasure')

    await page.getByTestId('erasure-key-name').fill('AccountId')
    await page.getByTestId('erasure-key-value').fill('ACC-1')
    await expect(page.getByTestId('erasure-request')).toBeDisabled()
    await page.getByTestId('erasure-preview').click()
    await expect(page.getByTestId('erasure-preview-result')).toContainText(
      '3 archived transactions',
    )
    await expect(page.getByTestId('erasure-preview-result')).toContainText('In an open case')

    await page.getByTestId('erasure-reason').fill('DSR-77')
    await page.getByTestId('erasure-request').click()
    expect(body(await request)).toEqual({
      keyName: 'AccountId',
      keyValue: 'ACC-1',
      reason: 'DSR-77',
    })
  })

  test('hides the request form from an approver who cannot request', async ({ page }) => {
    await stub(page, [79])
    await page.route('**/api/Erasure', (route) => route.fulfill({ json: [] }))
    await page.goto('/administration/erasure')

    await expect(page.getByTestId('erasure-empty')).toBeVisible()
    await expect(page.getByTestId('erasure-subject')).toHaveCount(0)
  })
})

test.describe('Inbound queue page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  const dead = [
    {
      id: 7,
      entityAnalysisModelGuid: 'b0000000-0000-0000-0000-000000000001',
      attempts: 5,
      lastError: 'The model failed',
      enqueuedBy: 'integration',
      createdDate: iso,
    },
  ]

  test('shows the depth and the dead rows, and requeues and deletes them', async ({ page }) => {
    await stub(page, [6])
    await page.route('**/api/InboundQueue/Depth', (route) =>
      route.fulfill({ json: { pending: 12, processing: 3, dead: 1 } }),
    )
    await page.route('**/api/InboundQueue/Dead', (route) => route.fulfill({ json: dead }))
    const requeue = page.waitForRequest('**/api/InboundQueue/Dead/7/Requeue')
    await page.route('**/api/InboundQueue/Dead/7/Requeue', (route) => route.fulfill({ json: {} }))
    await page.goto('/administration/queue')

    await expect(page.getByTestId('queue-pending')).toHaveText('12')
    await expect(page.getByTestId('queue-dead-count')).toHaveText('1')
    await expect(page.getByTestId('queue-table')).toContainText('The model failed')
    await page.getByTestId('queue-requeue-7').click()
    expect((await requeue).method()).toBe('POST')
  })

  test('deletes a dead row with the DELETE verb', async ({ page }) => {
    await stub(page, [6])
    await page.route('**/api/InboundQueue/Depth', (route) =>
      route.fulfill({ json: { pending: 0, processing: 0, dead: 1 } }),
    )
    await page.route('**/api/InboundQueue/Dead', (route) => route.fulfill({ json: dead }))
    const removal = page.waitForRequest('**/api/InboundQueue/Dead/7')
    await page.route('**/api/InboundQueue/Dead/7', (route) => route.fulfill({ json: {} }))
    await page.goto('/administration/queue')

    await page.getByTestId('queue-delete-7').click()
    await page.getByTestId('confirm-host-confirm').click()
    expect((await removal).method()).toBe('DELETE')
  })

  test('says so when nothing is dead', async ({ page }) => {
    await stub(page, [6])
    await page.route('**/api/InboundQueue/Depth', (route) =>
      route.fulfill({ json: { pending: 0, processing: 0, dead: 0 } }),
    )
    await page.route('**/api/InboundQueue/Dead', (route) => route.fulfill({ json: [] }))
    await page.goto('/administration/queue')

    await expect(page.getByTestId('queue-empty')).toBeVisible()
  })
})

const replay = (guid: string, patch: Record<string, unknown> = {}) => ({
  guid,
  statusId: 3,
  agentDefinitionHash: 'abcdef0123456789',
  modelName: 'model-x',
  fromDate: iso,
  toDate: iso,
  asOfMinutes: 60,
  casesSelected: 50,
  scored: 48,
  unusable: 2,
  agreed: 40,
  missedRisk: 3,
  overEscalation: 5,
  inconclusive: 0,
  agreementRate: 0.8333,
  error: null,
  createdDate: iso,
  createdUser: 'sam',
  prompt: 'You triage a case from the facts supplied.',
  builtInPrompt: true,
  maximumCases: 50,
  caseWorkflowGuid: null,
  startedDate: iso,
  completedDate: iso,
  audited: 1,
  awaitingAudit: 7,
  recommendations: [
    { recommendationId: 3, cases: 3, value: 0.0625, threshold: 0 },
    { recommendationId: 8, cases: 7, value: null, threshold: null },
  ],
  ...patch,
})

const replayResult = (id: number, patch: Record<string, unknown> = {}) => ({
  id,
  caseId: 700 + id,
  caseWorkflowName: 'Card cases',
  caseKey: 'AccountId',
  caseKeyValue: `ACC-${id}`,
  humanOutcomeId: 1,
  recommendedOutcomeId: 2,
  verdictId: 2,
  asOfDate: iso,
  rationale: 'A single ordinary payment with no earlier history.',
  evidence: ['amount 12.50', 'no notes on the key'],
  dispositionId: null,
  dispositionUser: null,
  dispositionDate: null,
  notes: 0,
  caseCreatedDate: iso,
  closedDate: iso,
  closedUser: 'pat',
  ...patch,
})

test.describe('Case triage replay page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  const first = 'c0000000-0000-0000-0000-000000000001'
  const second = 'c0000000-0000-0000-0000-000000000002'
  const running = 'c0000000-0000-0000-0000-000000000003'

  const results = (rows: unknown[], withheld = 0) => ({
    replay: replay(first),
    results: rows,
    withheld,
  })

  test('starts a replay for a window from the button above the list', async ({ page }) => {
    await stub(page, [18])
    await page.route('**/api/CaseAgentReplay', (route) => route.fulfill({ json: [] }))
    const start = page.waitForRequest('**/api/CaseAgentReplay/Start')
    await page.route('**/api/CaseAgentReplay/Start', (route) => route.fulfill({ json: first }))
    await page.goto('/administration/replay')
    await expect(page.getByTestId('replay-lede')).toContainText('case triage agent')

    await expect(page.getByTestId('replay-empty')).toBeVisible()
    await page.getByTestId('replay-new').click()
    await expect(page.getByTestId('replay-start-guide')).toBeVisible()
    await expect(page.getByTestId('replay-start')).toBeDisabled()
    await page.getByTestId('replay-from').fill('2026-10-01')
    await page.getByTestId('replay-to').fill('2026-10-31')
    await page.getByTestId('replay-start').click()

    expect(body(await start)).toMatchObject({
      fromDate: '2026-10-01T00:00:00Z',
      toDate: '2026-10-31T23:59:59Z',
      maximumCases: 50,
      asOfMinutes: 60,
    })
    await expect(page.getByTestId('replay-form')).toHaveCount(0)
    await expect(page.getByTestId('replay-new')).toBeVisible()
  })

  test('cancelling the start form returns to the list without a request', async ({ page }) => {
    await stub(page, [18])
    await page.route('**/api/CaseAgentReplay', (route) => route.fulfill({ json: [] }))
    let started = false
    await page.route('**/api/CaseAgentReplay/Start', (route) => {
      started = true

      return route.fulfill({ json: first })
    })
    await page.goto('/administration/replay?path=start')

    await expect(page.getByTestId('replay-form')).toBeVisible()
    await page.getByTestId('replay-cancel').click()
    await expect(page.getByTestId('replay-empty')).toBeVisible()
    expect(started).toBe(false)
  })

  test('compares exactly two completed replays and lists where they differ', async ({ page }) => {
    await stub(page, [18])
    await page.route('**/api/CaseAgentReplay', (route) =>
      route.fulfill({
        json: [
          replay(first),
          replay(second),
          replay(running, { statusId: 2, agreementRate: null, recommendations: [] }),
        ],
      }),
    )
    await page.route(`**/api/CaseAgentReplay/Compare/${first}/${second}`, (route) =>
      route.fulfill({
        json: {
          first: replay(first),
          second: replay(second, { builtInPrompt: false }),
          commonCases: 45,
          sameRecommendation: 39,
          firstAgreed: 30,
          secondAgreed: 33,
          differences: [
            {
              caseId: 701,
              caseKey: 'AccountId',
              caseKeyValue: 'ACC-1',
              humanOutcomeId: 1,
              firstOutcomeId: 2,
              secondOutcomeId: 1,
              firstResultId: 1,
              secondResultId: 91,
            },
          ],
        },
      }),
    )
    await page.route(`**/api/CaseAgentReplay/${second}/Results`, (route) =>
      route.fulfill({
        json: {
          replay: replay(second),
          results: [replayResult(91, { recommendedOutcomeId: 1, verdictId: 1 })],
          withheld: 0,
        },
      }),
    )
    await page.route('**/api/CaseAgentReplay/Result/91/Notes', (route) =>
      route.fulfill({ json: [] }),
    )
    await page.goto('/administration/replay')

    await expect(page.getByTestId(`replay-select-${running}`)).toBeDisabled()
    await expect(page.getByTestId('replay-compare')).toBeDisabled()
    await expect(page.getByTestId(`replay-awaiting-${first}`)).toContainText('7')
    await page.getByTestId(`replay-select-${first}`).check()
    await expect(page.getByTestId('replay-compare')).toBeDisabled()
    await page.getByTestId(`replay-select-${second}`).check()
    await page.getByTestId('replay-compare').click()

    await expect(page.getByTestId('replay-comparison')).toContainText('45 cases in common')
    await expect(page.getByTestId('replay-comparison-verdict')).toContainText('The second agreed')
    await expect(page.getByTestId('replay-differences')).toContainText('ACC-1')

    await page.getByTestId('replay-difference-second-701').click()
    await expect(page.getByTestId('replay-result-agent')).toHaveText('Confirmed')
  })

  test('a replay shows what was run, its figures, what they suggest and the cases to audit', async ({
    page,
  }) => {
    await stub(page, [18])
    await page.route('**/api/CaseAgentReplay', (route) => route.fulfill({ json: [replay(first)] }))
    await page.route(`**/api/CaseAgentReplay/${first}/Results`, (route) =>
      route.fulfill({
        json: results(
          [
            replayResult(1, { humanOutcomeId: 2, recommendedOutcomeId: 2, verdictId: 1 }),
            replayResult(2),
            replayResult(3, {
              humanOutcomeId: 2,
              recommendedOutcomeId: 1,
              verdictId: 3,
              dispositionId: 2,
              notes: 2,
            }),
          ],
          4,
        ),
      }),
    )
    await page.goto('/administration/replay')
    await page.getByTestId(`replay-open-${first}`).click()

    await expect(page.getByTestId('replay-record-state')).toHaveText('Completed')
    await expect(page.getByTestId('replay-record-facts')).toContainText('model-x')
    await expect(page.getByTestId('replay-figure-rate')).toContainText('83.3%')
    await expect(page.getByTestId('replay-figure-missed')).toHaveText('3')
    await expect(page.getByTestId('replay-recommendation-3')).toContainText('Missed risk: 3')
    await expect(page.getByTestId('replay-recommendation-3')).toContainText(
      'Audit every missed case',
    )
    await expect(page.getByTestId('replay-recommendation-8')).toContainText('7')
    await expect(page.getByTestId('replay-results-withheld')).toContainText('4')

    await expect(page.getByTestId('replay-record-prompt')).toContainText('You triage a case')

    await expect(page.getByTestId('replay-results-count')).toHaveText('3')
    await expect(page.getByTestId('replay-result-open-2')).toBeVisible()
    await page.getByTestId('replay-results-verdict').selectOption('3')
    await expect(page.getByTestId('replay-results-count')).toHaveText('1')
    await expect(page.getByTestId('replay-result-audit-3')).toContainText('The analyst was right')
    await page.getByTestId('replay-results-waiting').check()
    await expect(page.getByTestId('replay-results-empty')).toBeVisible()
  })

  test('a failed replay shows its reason and offers no recommendation', async ({ page }) => {
    await stub(page, [18])
    await page.route(`**/api/CaseAgentReplay/${first}/Results`, (route) =>
      route.fulfill({
        json: {
          replay: replay(first, {
            statusId: 4,
            error: 'The replay could not be completed; see the server log.',
            recommendations: [],
          }),
          results: [],
          withheld: 0,
        },
      }),
    )
    await page.goto(`/administration/replay?path=replay:${first}`)

    await expect(page.getByTestId('replay-record-error')).toContainText('could not be completed')
    await expect(page.getByTestId('replay-recommendations')).toHaveCount(0)
    await expect(page.getByTestId('replay-results-empty')).toBeVisible()
  })

  test('a case of a replay is audited with a finding and any number of notes', async ({ page }) => {
    await stub(page, [18])
    let saved: Record<string, unknown> | null = null
    const noteRows: unknown[] = [
      { id: 1, note: 'First look.', createdUser: 'sam', createdDate: iso },
    ]

    await page.route(`**/api/CaseAgentReplay/${first}/Results`, (route) =>
      route.fulfill({
        json: results([
          replayResult(
            2,
            saved ? { dispositionId: 1, dispositionUser: 'alex', dispositionDate: iso } : {},
          ),
          replayResult(5, { humanOutcomeId: 2, recommendedOutcomeId: 1, verdictId: 3 }),
        ]),
      }),
    )
    await page.route('**/api/CaseAgentReplay/Result/*/Notes', (route) =>
      route.fulfill({ json: noteRows }),
    )
    await page.route('**/api/CaseAgentReplay/Result/Disposition', (route) => {
      saved = body(route.request())

      return route.fulfill({ json: replayResult(2, { dispositionId: 1 }) })
    })
    let peeks = 0

    await page.route('**/api/CaseSummary/702*', (route) => {
      peeks += 1

      return route.fulfill({ status: 403 })
    })
    const added = page.waitForRequest('**/api/CaseAgentReplay/Result/Note')
    await page.route('**/api/CaseAgentReplay/Result/Note', (route) => {
      noteRows.push({
        id: 2,
        note: 'The device was shared.',
        createdUser: 'alex',
        createdDate: iso,
      })

      return route.fulfill({ json: noteRows[1] })
    })
    await page.goto(`/administration/replay?path=replay:${first}/result:2`)

    await expect(page.getByTestId('replay-result-verdict')).toHaveText('Missed risk')
    await expect(page.getByTestId('replay-result-human')).toHaveText('Confirmed')
    await expect(page.getByTestId('replay-result-agent')).toHaveText('Not confirmed')
    await expect(page.getByTestId('replay-result-reason')).toContainText('single ordinary payment')
    await expect(page.getByTestId('replay-result-evidence')).toContainText('amount 12.50')
    await expect(page.getByTestId('replay-result-guide')).toContainText(
      'The analyst confirmed this case',
    )
    await expect(page.getByTestId('replay-result-case')).toHaveAttribute('href', '/cases/702')

    expect(peeks).toBe(0)
    await expect(page.getByTestId('cases-peek')).toHaveCount(0)
    await page.getByTestId('replay-result-peek').locator('summary').click()
    await expect(page.getByTestId('replay-result-peek-note')).toContainText('as it stands today')
    await expect(page.getByTestId('cases-peek').getByRole('alert')).toBeVisible()
    expect(peeks).toBe(1)
    await expect(page.getByTestId('cases-peek-diary')).toHaveCount(0)
    await page.getByTestId('replay-result-peek').locator('summary').click()
    await expect(page.getByTestId('cases-peek')).toHaveCount(0)

    await expect(page.getByTestId('replay-disposition-save')).toBeDisabled()
    await page.getByTestId('replay-disposition-1').check()
    await page.getByTestId('replay-disposition-save').click()
    await expect(page.getByTestId('replay-disposition-by')).toContainText('alex')
    expect(saved).toMatchObject({ resultId: 2, dispositionId: 1 })

    await expect(page.getByTestId('replay-notes')).toContainText('First look.')
    await expect(page.getByTestId('replay-note-add')).toBeDisabled()
    await page.getByTestId('replay-note').fill('  The device was shared.  ')
    await page.getByTestId('replay-note-add').click()
    expect(body(await added)).toMatchObject({ resultId: 2, note: 'The device was shared.' })
    await expect(page.getByTestId('replay-notes-count')).toHaveText('2')
    await expect(page.getByTestId('replay-note')).toHaveValue('')

    await page.getByTestId('replay-result-next').click()
    await expect(page.getByTestId('replay-result-verdict')).toHaveText('Over-escalated')
  })

  test('a result with nothing kept says so, and one that cannot be seen is refused', async ({
    page,
  }) => {
    await stub(page, [18])
    await page.route(`**/api/CaseAgentReplay/${first}/Results`, (route) =>
      route.fulfill({ json: results([replayResult(2, { rationale: null, evidence: [] })]) }),
    )
    await page.route('**/api/CaseAgentReplay/Result/*/Notes', (route) =>
      route.fulfill({ json: [] }),
    )
    await page.goto(`/administration/replay?path=replay:${first}/result:2`)

    await expect(page.getByTestId('replay-result-no-reason')).toContainText('not kept')
    await expect(page.getByTestId('replay-result-evidence')).toHaveCount(0)
    await expect(page.getByTestId('replay-notes-empty')).toBeVisible()

    await page.goto(`/administration/replay?path=replay:${first}/result:999`)
    await expect(page.getByTestId('replay-result-failed')).toBeVisible()
  })
})

const match = (id: number, patch: Record<string, unknown> = {}) => ({
  id,
  nodeIdA: 1,
  keyA: 'Account',
  valueA: 'ACC-1',
  nodeIdB: 2,
  keyB: 'Account',
  valueB: 'ACC-2',
  sourceId: 2,
  posterior: 0.92,
  evidence: 'Same name, similar address',
  decisionId: 1,
  decidedUser: null,
  decidedDate: null,
  decisionNote: null,
  resolvedEntityId: null,
  createdDate: iso,
  ...patch,
})

test.describe('Entity resolution page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('confirms a pending match with the confirmed decision', async ({ page }) => {
    await stub(page, [51])
    await page.route('**/api/GraphEntityMatch', (route) => route.fulfill({ json: [match(31)] }))
    const decide = page.waitForRequest('**/api/GraphEntityMatch/Decide')
    await page.route('**/api/GraphEntityMatch/Decide', (route) =>
      route.fulfill({ json: match(31, { decisionId: 2 }) }),
    )
    await page.goto('/administration/resolution')

    await expect(page.getByTestId('resolution-31')).toContainText('92.0%')
    await page.getByTestId('resolution-confirm-31').click()
    expect(body(await decide)).toMatchObject({ id: 31, decisionId: 2 })
  })

  test('rejects with the rejected decision and offers nothing on a decided match', async ({
    page,
  }) => {
    await stub(page, [51])
    await page.route('**/api/GraphEntityMatch', (route) => {
      const decision = (route.request().postDataJSON() as { decisionId?: number }).decisionId

      return route.fulfill({
        json: decision === 1 ? [match(32)] : [match(33, { decisionId: 2 })],
      })
    })
    const decide = page.waitForRequest('**/api/GraphEntityMatch/Decide')
    await page.route('**/api/GraphEntityMatch/Decide', (route) =>
      route.fulfill({ json: match(32, { decisionId: 3 }) }),
    )
    await page.goto('/administration/resolution')

    await page.getByTestId('resolution-reject-32').click()
    expect(body(await decide)).toMatchObject({ id: 32, decisionId: 3 })

    await page.getByTestId('resolution-filter').selectOption('2')
    await expect(page.getByTestId('resolution-33')).toBeVisible()
    await expect(page.getByTestId('resolution-confirm-33')).toHaveCount(0)
  })
})

const proposal = (patch: Record<string, unknown> = {}) => ({
  guid: 'd0000000-0000-0000-0000-000000000001',
  keyName: 'Account',
  keyValue: 'ACC-9',
  tierId: 3,
  score: null,
  reviewByDate: null,
  reason: 'Adverse media',
  basedOnVersion: 1,
  stateId: 1,
  resultingVersion: null,
  requestedUser: 'sam',
  requestedDate: iso,
  decidedUser: null,
  decidedDate: null,
  decisionNote: null,
  ...patch,
})

test.describe('Case key risk ratings page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  const guid = 'd0000000-0000-0000-0000-000000000001'

  async function lists(page: Page, requests: unknown[]) {
    await page.route('**/api/EntityRiskRating/Requests', (route) =>
      route.fulfill({ json: requests }),
    )
    await page.route('**/api/EntityRiskRating/Due', (route) => route.fulfill({ json: [] }))
  }

  test('an approver approves somebody elses proposal', async ({ page }) => {
    await stub(page, [80])
    await lists(page, [proposal()])
    const approve = page.waitForRequest('**/api/EntityRiskRating/Approve')
    await page.route('**/api/EntityRiskRating/Approve', (route) =>
      route.fulfill({ json: proposal({ stateId: 2 }) }),
    )
    await page.goto('/administration/entity-risk')

    await page.getByTestId(`entity-risk-approve-${guid}`).click()
    expect(body(await approve)).toMatchObject({ guid })
  })

  test('the proposer can retract but never approve their own proposal', async ({ page }) => {
    await stub(page, [18, 80])
    await lists(page, [proposal({ requestedUser: 'alex' })])
    await page.goto('/administration/entity-risk')

    await expect(page.getByTestId(`entity-risk-retract-${guid}`)).toBeVisible()
    await expect(page.getByTestId(`entity-risk-approve-${guid}`)).toHaveCount(0)
  })

  test('searches the register, which offers no proposal form', async ({ page }) => {
    await stub(page, [18])
    await lists(page, [])
    const search = page.waitForRequest('**/api/EntityRiskRating/Search')
    await page.route('**/api/EntityRiskRating/Search', (route) => route.fulfill({ json: [] }))
    await page.goto('/administration/entity-risk')

    await page.getByTestId('entity-risk-key-value').fill('ACC-9')
    await page.getByTestId('entity-risk-lookup').click()
    expect((await search).method()).toBe('POST')
    await expect(page.getByTestId('entity-risk-propose')).toHaveCount(0)
  })

  test('is named for the case keys it rates', async ({ page }) => {
    await stub(page, [18])
    await lists(page, [])
    await page.route('**/api/EntityRiskRating/Search', (route) => route.fulfill({ json: [] }))
    await page.goto('/administration/entity-risk')

    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Case key risk ratings')
  })

  test('opens a rated key in place with its evidence and history', async ({ page }) => {
    const rating = {
      keyName: 'AccountId',
      keyValue: 'ACC-441',
      version: 2,
      tierId: 3,
      score: null,
      sourceId: 2,
      reason: 'Adverse media',
      reviewByDate: '2026-11-01T00:00:00Z',
      createdUser: 'reviewer',
      createdDate: '2026-10-01T09:00:00Z',
    }
    let evidence = 0

    await stub(page, [18])
    await page.route('**/api/EntityRiskRating/Requests', (route) => route.fulfill({ json: [] }))
    await page.route('**/api/EntityRiskRating/Due', (route) => route.fulfill({ json: [] }))
    await page.route('**/api/EntityRiskRating/Search', (route) =>
      route.fulfill({ json: [rating, { ...rating, keyValue: 'ACC-778', tierId: 1 }] }),
    )
    await page.route('**/api/EntityRiskRating/Evidence', (route) => {
      evidence += 1

      return route.fulfill({
        json: {
          closedCases: 4,
          confirmedCases: 1,
          openCases: 1,
          distanceToConfirmed: 2,
          sanctionMatchesNotExempted: 0,
          suggestedTierId: 3,
          factorIds: [1],
          openCaseId: 9041,
        },
      })
    })
    await page.route('**/api/EntityRiskRating/ByKey', (route) =>
      route.fulfill({
        json: { current: rating, history: [rating, { ...rating, version: 1, tierId: 2 }] },
      }),
    )
    await page.goto('/administration/entity-risk')

    const register = page.getByTestId('entity-risk-register')

    await expect(register.getByTestId('grid-expand')).toHaveCount(2)
    expect(evidence).toBe(0)

    await register.getByTestId('grid-expand').first().click()

    const opened = page.getByTestId('entity-risk-opened')

    await expect(opened).toContainText('Set by hand')
    await expect(opened).toContainText('2026-11-01')
    await expect(page.getByTestId('entity-risk-opened-evidence')).toContainText(
      '1 confirmed of 4 closed cases, 1 open, 0 unexempted sanctions matches',
    )
    await expect(page.getByTestId('entity-risk-opened-suggestion')).toContainText('High')
    await expect(opened.getByTestId('entity-rating-badge')).toContainText('High')
    await opened.getByText('Rating history').click()
    await expect(opened.getByTestId('entity-rating-history').locator('li')).toHaveCount(2)
    await expect(opened.getByTestId('entity-risk-opened-case')).toBeVisible()
    await expect(opened.locator('input, select, textarea')).toHaveCount(0)
    expect(evidence).toBe(1)

    await opened.getByTestId('entity-risk-opened-case').click()
    await expect(page).toHaveURL(/\/cases\/9041$/)
  })
})

test.describe('Administration menu', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('shows each new page only to the holders of its permission', async ({ page }) => {
    await stub(page, [78])
    await page.route('**/api/Erasure', (route) => route.fulfill({ json: [] }))
    await page.goto('/administration/erasure')

    const nav = page.getByRole('navigation', { name: 'Main navigation' })
    const administration = nav.locator('details').filter({
      has: page.locator('summary', { hasText: /^\s*Administration\s*$/ }),
    })
    await expect(administration).toBeVisible()
    await administration.evaluate((element) => {
      ;(element as HTMLDetailsElement).open = true
    })

    await expect(nav.getByRole('link', { name: 'Governance', exact: true })).toBeVisible()
    await expect(nav.getByRole('link', { name: 'Data and integration' })).toHaveCount(0)

    await nav.getByRole('link', { name: 'Governance', exact: true }).click()
    await expect(page.getByTestId('hub-open-erasure')).toBeVisible()
    await expect(page.getByTestId('hub-open-governance')).toHaveCount(0)
    await expect(page.getByTestId('hub-open-queue')).toHaveCount(0)
  })
})

test.describe('New admin pages accessibility', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  const cases: Array<{
    path: string
    permissions: number[]
    wait: string
    routes: Record<string, unknown>
  }> = [
    {
      path: '/administration/erasure',
      permissions: [78, 79],
      wait: 'adminErasure-page',
      routes: { '**/api/Erasure': [erasure()] },
    },
    {
      path: '/administration/queue',
      permissions: [6],
      wait: 'adminQueue-page',
      routes: {
        '**/api/InboundQueue/Depth': { pending: 1, processing: 0, dead: 0 },
        '**/api/InboundQueue/Dead': [],
      },
    },
    {
      path: '/administration/replay',
      permissions: [18],
      wait: 'adminReplay-page',
      routes: { '**/api/CaseAgentReplay': [replay('c0000000-0000-0000-0000-000000000009')] },
    },
    {
      path: '/administration/replay?path=start',
      permissions: [18],
      wait: 'replay-form',
      routes: { '**/api/CaseAgentReplay': [] },
    },
    {
      path: '/administration/replay?path=replay:c0000000-0000-0000-0000-000000000009',
      permissions: [18],
      wait: 'replay-results-table',
      routes: {
        '**/api/CaseAgentReplay/c0000000-0000-0000-0000-000000000009/Results': {
          replay: replay('c0000000-0000-0000-0000-000000000009'),
          results: [replayResult(2), replayResult(3, { verdictId: 3, dispositionId: 2, notes: 1 })],
          withheld: 1,
        },
      },
    },
    {
      path: '/administration/replay?path=replay:c0000000-0000-0000-0000-000000000009/result:2',
      permissions: [18],
      wait: 'replay-notes',
      routes: {
        '**/api/CaseAgentReplay/c0000000-0000-0000-0000-000000000009/Results': {
          replay: replay('c0000000-0000-0000-0000-000000000009'),
          results: [
            replayResult(2, { dispositionId: 1, dispositionUser: 'alex', dispositionDate: iso }),
          ],
          withheld: 0,
        },
        '**/api/CaseAgentReplay/Result/2/Notes': [
          { id: 1, note: 'First look.', createdUser: 'sam', createdDate: iso },
        ],
      },
    },
    {
      path: '/administration/resolution',
      permissions: [51],
      wait: 'adminResolution-page',
      routes: { '**/api/GraphEntityMatch': [match(40)] },
    },
    {
      path: '/administration/entity-risk',
      permissions: [18, 80],
      wait: 'adminEntityRisk-page',
      routes: {
        '**/api/EntityRiskRating/Requests': [proposal()],
        '**/api/EntityRiskRating/Due': [],
      },
    },
  ]

  for (const item of cases) {
    test(`has no violations on ${item.path} in light and dark`, async ({ page }) => {
      await stub(page, item.permissions)

      for (const [pattern, json] of Object.entries(item.routes)) {
        await page.route(pattern, (route) => route.fulfill({ json }))
      }

      await page.goto(item.path)
      await expect(page.getByTestId(item.wait)).toBeVisible()
      await settleAnimations(page)

      for (const scheme of ['light', 'dark'] as const) {
        await page.emulateMedia({ colorScheme: scheme })
        await settleAnimations(page)
        expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
      }
    })
  }
})
