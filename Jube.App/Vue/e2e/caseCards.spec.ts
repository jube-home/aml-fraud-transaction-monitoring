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
import { me } from './hierarchyStub'
import { setTheme, settleAnimations } from './support'

const workflow = '11111111-1111-1111-1111-111111111111'
const iso = '2026-11-10T09:00:00Z'

const caseDetail = {
  id: 9041,
  entityAnalysisModelInstanceEntryGuid: '33333333-3333-3333-3333-333333333333',
  diaryDate: null,
  caseWorkflowGuid: workflow,
  caseWorkflowStatusGuid: '22222222-2222-2222-2222-222222222222',
  createdDate: '2026-10-20T09:00:00Z',
  locked: false,
  lockedUser: null,
  lockedDate: null,
  closedStatusId: 0,
  closedDate: null,
  closedUser: null,
  caseKey: 'AccountId',
  diary: false,
  diaryUser: null,
  rating: 3,
  caseKeyValue: 'ACC-441',
  foreColor: null,
  backColor: null,
  formattedPayload: [],
  activation: [],
  enableVisualisation: false,
  entityAnalysisModelId: 1,
}

const report = (patch: Record<string, unknown> = {}) => ({
  guid: 'f0000000-0000-0000-0000-000000000001',
  caseId: 9041,
  profileName: 'Example FIU',
  profileVersion: 1,
  reportCode: 'STR',
  stateId: 1,
  currentVersion: 1,
  fiuReference: null,
  createdUser: 'alex',
  createdDate: iso,
  fieldsJson: '{"reason":"Structuring"}',
  versions: [],
  approvals: [],
  feedback: [],
  issues: [],
  ...patch,
})

function body(request: Request): Record<string, unknown> {
  return request.postDataJSON() as Record<string, unknown>
}

async function stub(page: Page, permissions: number[]) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, userName: 'alex', permissions } }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/CaseSearch/Workflows', (route) =>
    route.fulfill({ json: [{ guid: workflow, name: 'AML structuring', modelName: 'Retail' }] }),
  )
  await page.route('**/api/GetCaseByIdQuery/*', (route) => route.fulfill({ json: caseDetail }))
}

async function openMore(page: Page) {
  const more = page.getByTestId('case-decide-more')
  await expect(more).toBeVisible()
  if ((await more.getAttribute('open')) === null) await more.locator('summary').click()
}

async function openReports(page: Page) {
  await openMore(page)
  await page.getByTestId('case-decide-tab-reports').click()
  await expect(page.getByTestId('case-reports-dialog')).toBeVisible()
}

test.describe('Regulatory reports lightbox', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  test('is absent for a user with no report permission', async ({ page }) => {
    await stub(page, [1, 2])
    await page.goto('/cases/9041')

    await expect(page.getByTestId('case-decide-tab-research')).toBeVisible()
    await expect(page.getByTestId('case-decide-tab-reports')).toHaveCount(0)
  })

  test('shows a draft to the filer, who validates it and cannot approve it', async ({ page }) => {
    await stub(page, [1, 2, 75])
    await page.route('**/api/CaseReport/ByCaseId/9041', (route) =>
      route.fulfill({ json: [report()] }),
    )
    await page.route('**/api/CaseReportProfile', (route) =>
      route.fulfill({ json: [{ name: 'Example FIU', version: 1, description: null }] }),
    )
    const validate = page.waitForRequest(
      '**/api/CaseReport/Validate/f0000000-0000-0000-0000-000000000001',
    )
    await page.route('**/api/CaseReport/Validate/*', (route) =>
      route.fulfill({ json: report({ stateId: 2 }) }),
    )
    await page.goto('/cases/9041')
    await openReports(page)

    await expect(
      page.getByTestId('case-report-state-f0000000-0000-0000-0000-000000000001'),
    ).toHaveText('Draft')
    await page.getByTestId('case-report-validate-f0000000-0000-0000-0000-000000000001').click()
    expect((await validate).method()).toBe('POST')
    await expect(
      page.getByTestId('case-report-approve-f0000000-0000-0000-0000-000000000001'),
    ).toHaveCount(0)
  })

  test('invalid JSON in the fields editor disables Save', async ({ page }) => {
    await stub(page, [1, 2, 75])
    await page.route('**/api/CaseReport/ByCaseId/9041', (route) =>
      route.fulfill({ json: [report()] }),
    )
    await page.route('**/api/CaseReportProfile', (route) => route.fulfill({ json: [] }))
    await page.goto('/cases/9041')
    await openReports(page)

    const fields = page.getByTestId('case-report-fields-f0000000-0000-0000-0000-000000000001')
    await fields.fill('{not json')
    await expect(
      page.getByTestId('case-report-save-f0000000-0000-0000-0000-000000000001'),
    ).toBeDisabled()
    await fields.fill('{"reason":"ok"}')
    await expect(
      page.getByTestId('case-report-save-f0000000-0000-0000-0000-000000000001'),
    ).toBeEnabled()
  })

  test('an approver approves a pending report and rejecting needs a note', async ({ page }) => {
    await stub(page, [1, 2, 76])
    await page.route('**/api/CaseReport/ByCaseId/9041', (route) =>
      route.fulfill({ json: [report({ stateId: 3, createdUser: 'sam' })] }),
    )
    const approve = page.waitForRequest('**/api/CaseReport/Approve')
    await page.route('**/api/CaseReport/Approve', (route) =>
      route.fulfill({ json: report({ stateId: 4 }) }),
    )
    await page.goto('/cases/9041')
    await openReports(page)

    await page.getByTestId('case-report-reject-f0000000-0000-0000-0000-000000000001').click()
    await expect(page.getByTestId('case-reports-dialog').getByRole('alert')).toContainText(
      'note is required',
    )
    await page.getByTestId('case-report-approve-f0000000-0000-0000-0000-000000000001').click()
    expect(body(await approve)).toMatchObject({ guid: 'f0000000-0000-0000-0000-000000000001' })
  })

  test('an approved report records the FIU reference only when one is typed', async ({ page }) => {
    await stub(page, [1, 2, 75])
    await page.route('**/api/CaseReport/ByCaseId/9041', (route) =>
      route.fulfill({ json: [report({ stateId: 4 })] }),
    )
    await page.route('**/api/CaseReportProfile', (route) => route.fulfill({ json: [] }))
    const submit = page.waitForRequest('**/api/CaseReport/RecordSubmission')
    await page.route('**/api/CaseReport/RecordSubmission', (route) =>
      route.fulfill({ json: report({ stateId: 5 }) }),
    )
    await page.goto('/cases/9041')
    await openReports(page)

    const button = page.getByTestId('case-report-submit-f0000000-0000-0000-0000-000000000001')
    await expect(button).toBeDisabled()
    await page
      .getByTestId('case-report-reference-f0000000-0000-0000-0000-000000000001')
      .fill('FIU-2026-1')
    await button.click()
    expect(body(await submit)).toMatchObject({ fiuReference: 'FIU-2026-1' })
  })
})

test.describe('Legal hold lightbox', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  test('is absent without the supervision permission', async ({ page }) => {
    await stub(page, [1, 2])
    await page.goto('/cases/9041')

    await expect(page.getByTestId('case-decide-tab-research')).toBeVisible()
    await expect(page.getByTestId('case-decide-tab-legalHold')).toHaveCount(0)
  })

  test('places a hold only with a reason, then shows it and lifts it', async ({ page }) => {
    await stub(page, [1, 2, 18])
    let held = false
    await page.route('**/api/CaseSupervision/LegalHold/9041', (route) =>
      route.fulfill({
        json: { hold: held, reason: held ? 'Regulator request' : null, user: 'alex', date: iso },
      }),
    )
    const sent: Record<string, unknown>[] = []
    await page.route('**/api/CaseSupervision/LegalHold', (route) => {
      sent.push(body(route.request()))
      held = (sent.at(-1) as { hold: boolean }).hold

      return route.fulfill({ status: 204, body: '' })
    })
    await page.goto('/cases/9041')

    await expect(page.getByTestId('case-decide-tab-legalHold')).toContainText(
      'Not under legal hold',
    )
    await page.getByTestId('case-decide-tab-legalHold').click()
    await expect(page.getByTestId('case-legal-hold-place')).toBeDisabled()
    await page.getByTestId('case-legal-hold-reason').fill('Regulator request')
    await page.getByTestId('case-legal-hold-place').click()
    await expect(page.getByTestId('case-legal-hold-dialog')).toBeHidden()
    await expect(page.getByTestId('case-decide-tab-legalHold')).toContainText('Under legal hold')
    expect(sent[0]).toEqual({ caseId: 9041, hold: true, reason: 'Regulator request' })

    await page.getByTestId('case-decide-tab-legalHold').click()
    await expect(page.getByTestId('case-legal-hold-state')).toContainText('Regulator request')
    await page.getByTestId('case-legal-hold-lift').click()
    await expect(page.getByTestId('case-legal-hold-dialog')).toBeHidden()
    await expect(page.getByTestId('case-decide-tab-legalHold')).toContainText(
      'Not under legal hold',
    )
    expect(sent[1]).toEqual({ caseId: 9041, hold: false, reason: null })
  })
})

test.describe('Decide card tiles', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  async function widthOf(page: Page, id: string) {
    const tile = page.getByTestId(`case-decide-tab-${id}`)

    await expect(tile).toBeVisible()

    return (await tile.boundingBox())!.width
  }

  test('are all the same width, in Start and between More on the record and Record', async ({
    page,
  }) => {
    await stub(page, [1, 2, 82])
    await page.route('**/CaseWorkflowForm/**', (route) =>
      route.fulfill({ json: [{ id: 7, name: 'Suspicious activity report' }] }),
    )
    await page.route('**/CaseWorkflowMacro/**', (route) =>
      route.fulfill({ json: [{ id: 5, name: 'Email the branch' }] }),
    )
    await page.route('**/ForCase/9041', (route) => route.fulfill({ json: [] }))
    await page.goto('/cases/9041')
    await openMore(page)

    expect(await widthOf(page, 'process')).toBeCloseTo(await widthOf(page, 'macro'), 0)
    expect(await widthOf(page, 'links')).toBeCloseTo(await widthOf(page, 'note'), 0)
  })
})

const agentRun = (patch: Record<string, unknown> = {}) => ({
  guid: 'a0000000-0000-0000-0000-000000000001',
  recommendedOutcomeId: 1,
  rationale: 'Three deposits just under the limit in one day.',
  evidence: ['Deposit of 9,900 at 09:01', 'Deposit of 9,800 at 09:14'],
  stateId: 1,
  overrideReason: null,
  decidedUser: null,
  decidedDate: null,
  createdDate: iso,
  modelName: 'triage-model',
  ...patch,
})

test.describe('Case triage recommendation lightbox', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  async function withRuns(page: Page, runs: unknown, status = 200) {
    await stub(page, [1, 2])
    await page.route('**/api/CaseAgentRun/ByCaseId/*', (route) =>
      route.fulfill({ status, json: runs as object }),
    )
  }

  test('shows the recommendation on its tile and, in the lightbox, its rationale and evidence with accept and override', async ({
    page,
  }) => {
    await withRuns(page, [agentRun()])
    await page.goto('/cases/9041')

    await expect(page.getByTestId('case-decide-tab-triage')).toContainText(
      'Recommends: confirmed, not decided',
    )
    await page.getByTestId('case-decide-tab-triage').click()

    await expect(page.getByTestId('case-agent-outcome')).toHaveText('Recommends: confirmed')
    await expect(page.getByTestId('case-agent-rationale')).toContainText('Three deposits')
    await expect(page.getByTestId('case-agent')).toContainText('Deposit of 9,800 at 09:14')
    await expect(page.getByTestId('case-agent-accept')).toBeEnabled()
    await expect(page.getByTestId('case-agent-override')).toBeEnabled()
  })

  test('accepting records the decision and carries the recommendation into the close note', async ({
    page,
  }) => {
    await withRuns(page, [agentRun()])
    const decide = page.waitForRequest('**/api/CaseAgentRun/Decide')
    await page.route('**/api/CaseAgentRun/Decide', (route) =>
      route.fulfill({ status: 200, body: '' }),
    )
    await page.goto('/cases/9041')
    await page.getByTestId('case-decide-tab-triage').click()
    await page.getByTestId('case-agent-accept').click()

    expect(body(await decide)).toEqual({
      guid: 'a0000000-0000-0000-0000-000000000001',
      accept: true,
      reason: null,
    })
    await expect(page.getByTestId('case-close-note')).toHaveValue(
      'Triage recommendation accepted (confirmed): Three deposits just under the limit in one day.',
    )
  })

  test('overriding needs a reason and sends it with accept false', async ({ page }) => {
    await withRuns(page, [agentRun({ recommendedOutcomeId: 2 })])
    const decide = page.waitForRequest('**/api/CaseAgentRun/Decide')
    await page.route('**/api/CaseAgentRun/Decide', (route) =>
      route.fulfill({ status: 200, body: '' }),
    )
    await page.goto('/cases/9041')
    await page.getByTestId('case-decide-tab-triage').click()

    await expect(page.getByTestId('case-agent-outcome')).toHaveText('Recommends: not confirmed')
    await page.getByTestId('case-agent-override').click()
    await expect(page.getByTestId('case-agent-confirm-override')).toBeDisabled()
    await page.getByTestId('case-agent-reason').fill('   ')
    await expect(page.getByTestId('case-agent-confirm-override')).toBeDisabled()
    await page.getByTestId('case-agent-reason').fill('Customer is a known cash business')
    await page.getByTestId('case-agent-confirm-override').click()

    expect(body(await decide)).toEqual({
      guid: 'a0000000-0000-0000-0000-000000000001',
      accept: false,
      reason: 'Customer is a known cash business',
    })
  })

  test('says who accepted or overrode a decided recommendation and offers no buttons', async ({
    page,
  }) => {
    await withRuns(page, [agentRun({ stateId: 2, decidedUser: 'sam' })])
    await page.goto('/cases/9041')

    await expect(page.getByTestId('case-decide-tab-triage')).toContainText('Accepted')
    await page.getByTestId('case-decide-tab-triage').click()
    await expect(page.getByTestId('case-agent-accepted')).toHaveText('Accepted by sam.')
    await expect(page.getByTestId('case-agent-accept')).toHaveCount(0)

    await page.unroute('**/api/CaseAgentRun/ByCaseId/*')
    await page.route('**/api/CaseAgentRun/ByCaseId/*', (route) =>
      route.fulfill({
        json: [agentRun({ stateId: 3, decidedUser: 'kim', overrideReason: 'Known business' })],
      }),
    )
    await page.reload()
    await page.getByTestId('case-decide-tab-triage').click()

    await expect(page.getByTestId('case-agent-overridden')).toHaveText(
      'Overridden by kim: Known business',
    )
    await expect(page.getByTestId('case-agent-override')).toHaveCount(0)
  })

  test('shows no tile when there is no run, or only a superseded one', async ({ page }) => {
    await withRuns(page, [agentRun({ stateId: 4 })])
    await page.goto('/cases/9041')

    await expect(page.getByTestId('case-decide-cards')).toBeVisible()
    await expect(page.getByTestId('case-decide-tab-triage')).toHaveCount(0)
  })

  test('keeps the case usable and shows no tile when the runs cannot be loaded', async ({
    page,
  }) => {
    await withRuns(page, {}, 500)
    await page.goto('/cases/9041')

    await expect(page.getByTestId('case-decide-cards')).toBeVisible()
    await expect(page.getByTestId('case-decide-tab-triage')).toHaveCount(0)
  })

  test('keeps the lightbox and the buttons open when the decision is refused', async ({ page }) => {
    await withRuns(page, [agentRun()])
    await page.route('**/api/CaseAgentRun/Decide', (route) =>
      route.fulfill({ status: 409, json: 'Already decided.' }),
    )
    await page.goto('/cases/9041')
    await page.getByTestId('case-decide-tab-triage').click()
    await page.getByTestId('case-agent-accept').click()

    await expect(page.getByTestId('case-triage-dialog')).toHaveAttribute('open', '')
    await expect(page.getByTestId('case-agent-accept')).toBeEnabled()
    await expect(page.getByTestId('case-agent-outcome')).toBeVisible()
  })

  for (const mode of ['light', 'dark'] as const) {
    test(`has no accessibility violations on the lightbox in ${mode}`, async ({ page }) => {
      await withRuns(page, [agentRun()])
      await page.goto('/cases/9041')
      await expect(page.getByTestId('case-decide-tab-triage')).toBeVisible()
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await page.getByTestId('case-decide-tab-triage').click()
      await expect(page.getByTestId('case-agent')).toBeVisible()
      await page.getByTestId('case-agent-override').click()
      await settleAnimations(page)

      const scan = await new AxeBuilder({ page })
        .include('[data-testid="case-triage-dialog"]')
        .analyze()

      expect(scan.violations).toEqual([])
    })
  }
})

const decisionBpmn =
  '<?xml version="1.0" encoding="UTF-8"?><definitions xmlns="http://www.omg.org/spec/BPMN/20100524/MODEL" ' +
  'xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" ' +
  'id="d" targetNamespace="urn:t"><process id="p" isExecutable="true"><startEvent id="s"/></process>' +
  '<bpmndi:BPMNDiagram id="g"><bpmndi:BPMNPlane id="pl" bpmnElement="p"><bpmndi:BPMNShape id="sh" bpmnElement="s">' +
  '<dc:Bounds x="10" y="10" width="36" height="36"/></bpmndi:BPMNShape></bpmndi:BPMNPlane></bpmndi:BPMNDiagram></definitions>'

test.describe('Case decision history legend', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  const request = {
    id: 7,
    caseId: 9041,
    kind: 1,
    state: 2,
    requester: 'ana',
    createdDate: iso,
    decisionReason: null,
  }

  for (const mode of ['light', 'dark'] as const) {
    test(`has no accessibility violations on the decision history in ${mode}`, async ({ page }) => {
      await stub(page, [1, 2])
      await page.route('**/api/CaseDecisionRequest/Search', (route) =>
        route.fulfill({ json: [request] }),
      )
      await page.route('**/api/CaseDecisionRequest/7/Detail', (route) =>
        route.fulfill({
          json: {
            request: { ...request, decidedUser: 'ben', decidedDate: iso, errorCode: null },
            definitionKey: 'close-review',
            versionNumber: 1,
            diagramXml: decisionBpmn,
            activities: [],
            engineReachable: true,
            reviewers: [{ user: 'ben', date: iso }],
          },
        }),
      )
      await page.goto('/cases/9041')
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')

      const messages = page.getByTestId('canvas-messages')
      await messages.scrollIntoViewIfNeeded()
      await expect(messages).toBeVisible()
      await page.getByTestId('decision-toggle-7').click()
      await expect(page.getByTestId('decision-detail-7')).toContainText('Completed')
      await settleAnimations(page)

      const scan = await new AxeBuilder({ page })
        .include('[data-testid="case-decisions"]')
        .analyze()

      expect(scan.violations).toEqual([])
    })
  }
})
