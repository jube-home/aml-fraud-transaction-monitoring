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
import { settleAnimations, setTheme } from './support'

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  svirfd: false,
  sessionExpiry: null,
}

const diagramXml = `<?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" id="d" targetNamespace="http://bpmn.io/schema/bpmn">
  <bpmn:process id="approval" isExecutable="true">
    <bpmn:startEvent id="start"/>
    <bpmn:userTask id="review" name="Review"/>
    <bpmn:sequenceFlow id="f1" sourceRef="start" targetRef="review"/>
  </bpmn:process>
  <bpmndi:BPMNDiagram id="di">
    <bpmndi:BPMNPlane id="pl" bpmnElement="approval">
      <bpmndi:BPMNShape id="s1" bpmnElement="start"><dc:Bounds x="100" y="100" width="36" height="36"/></bpmndi:BPMNShape>
      <bpmndi:BPMNShape id="s2" bpmnElement="review"><dc:Bounds x="200" y="78" width="100" height="80"/></bpmndi:BPMNShape>
    </bpmndi:BPMNPlane>
  </bpmndi:BPMNDiagram>
</bpmn:definitions>`

const iso = '2026-11-10T09:00:00Z'

function task(patch: Record<string, unknown> = {}) {
  return {
    taskId: 'task-1',
    name: 'Approve the change',
    created: iso,
    instanceId: 7,
    definitionKey: 'model-change-approval',
    definitionName: 'Model change approval',
    businessKey: 'chg-1',
    caseId: null,
    caseKey: null,
    caseKeyValue: null,
    caseWorkflowFormId: null,
    formName: null,
    assignee: null,
    claimedByMe: false,
    decisionRequestId: null,
    decisionKind: null,
    dueDate: null,
    overdue: false,
    offersOutcome: true,
    outcomes: null,
    subject: 'Raise the limit',
    description: null,
    ...patch,
  }
}

async function stub(page: Page, permissions: number[], tasks: unknown = [task()]) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...base, permissions } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/ProcessTask', (route) =>
    typeof tasks === 'number'
      ? route.fulfill({ status: tasks, json: {} })
      : route.fulfill({ json: tasks }),
  )
  await page.route('**/api/ProcessTask/*/Diagram', (route) =>
    route.fulfill({ json: { diagramXml, versionNumber: 1, activityId: 'review' } }),
  )
}

function body(request: Request): Record<string, unknown> {
  return request.postDataJSON() as Record<string, unknown>
}

async function open(page: Page, taskId: string) {
  await page
    .locator('.tabulator-row')
    .filter({ has: page.locator(`[data-testid="task-due-${taskId}"], .tabulator-cell`) })
    .first()
    .getByTestId('grid-action-open')
    .click()
}

test.describe('Tasks without a case page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('lists the waiting tasks with who holds them and which are overdue', async ({ page }) => {
    await stub(
      page,
      [83],
      [
        task(),
        task({
          taskId: 'task-2',
          name: 'Second look',
          assignee: 'sam',
          dueDate: '2026-11-01T09:00:00Z',
          overdue: true,
          subject: null,
          businessKey: 'chg-2',
        }),
      ],
    )
    await page.goto('/tasks')

    await expect(page.getByTestId('tasks-count')).toHaveText('2')
    await expect(page.getByTestId('tasks-table').locator('.tabulator-row')).toHaveCount(2)
    await expect(page.getByTestId('tasks-table')).toContainText('Approve the change')
    await expect(page.getByTestId('tasks-table')).toContainText('Model change approval')
    await expect(page.getByTestId('tasks-table')).toContainText('Raise the limit')
    await expect(page.getByTestId('tasks-table')).toContainText('Unclaimed')
    await expect(page.getByTestId('tasks-table')).toContainText('chg-2')
    await expect(page.getByTestId('tasks-table')).toContainText('sam')
    await expect(page.getByTestId('task-due-task-2')).toHaveText('Overdue')
    await expect(page.getByTestId('task-panel')).toHaveCount(0)
  })

  test('shows the denied message and asks for nothing without the complete permission', async ({
    page,
  }) => {
    const asked: string[] = []

    await stub(page, [82, 84])
    await page.route('**/api/ProcessTask', (route) => {
      asked.push(route.request().url())

      return route.fulfill({ json: [] })
    })
    await page.goto('/tasks')

    await expect(page.getByTestId('tasks-denied')).toHaveText(
      /do not have permission to complete process tasks/,
    )
    await expect(page.getByTestId('tasks-panel')).toHaveCount(0)
    expect(asked).toEqual([])
  })

  test('says so when no tasks are waiting', async ({ page }) => {
    await stub(page, [83], [])
    await page.goto('/tasks')

    await expect(page.getByTestId('tasks-empty')).toHaveText('No tasks are waiting for you.')
    await expect(page.getByTestId('tasks-count')).toHaveText('0')
    await expect(page.getByTestId('tasks-table')).toHaveCount(0)
  })

  test('says the tasks could not be loaded when the server fails', async ({ page }) => {
    await stub(page, [83], 500)
    await page.goto('/tasks')

    await expect(page.getByTestId('tasks-failed')).toBeVisible()
    await expect(page.getByTestId('tasks-table')).toHaveCount(0)
  })

  test('refreshes on request', async ({ page }) => {
    let calls = 0

    await stub(page, [83])
    await page.route('**/api/ProcessTask', (route) => {
      calls += 1

      return route.fulfill({ json: [task()] })
    })
    await page.goto('/tasks')
    await expect(page.getByTestId('tasks-count')).toHaveText('1')
    const before = calls

    await page.getByTestId('tasks-refresh').click()
    await expect.poll(() => calls).toBeGreaterThan(before)
  })

  test('claims a task, draws its diagram and approves it with a reason', async ({ page }) => {
    await stub(page, [83])
    const claim = page.waitForRequest('**/api/ProcessTask/task-1/Claim')
    await page.route('**/api/ProcessTask/task-1/Claim', (route) =>
      route.fulfill({ json: task({ assignee: 'alex', claimedByMe: true }) }),
    )
    await page.goto('/tasks')
    await open(page, 'task-1')

    await expect(page.getByTestId('task-panel')).toBeVisible()
    await expect(page.getByTestId('task-holder')).toContainText('Unclaimed')
    await expect(page.getByTestId('task-approval-subject')).toHaveText(
      'Approval of a change: Raise the limit',
    )
    await expect(page.getByTestId('task-panel').locator('svg').first()).toBeVisible()

    await page.getByTestId('task-claim').click()
    expect(body(await claim)).toEqual({})
    await expect(page.getByTestId('task-holder')).toContainText('You hold this task and its case.')
    await expect(page.getByTestId('task-release')).toBeVisible()
    await expect(page.getByTestId('task-claim')).toHaveCount(0)

    const complete = page.waitForRequest('**/api/ProcessTask/task-1/Complete')
    await page.route('**/api/ProcessTask/task-1/Complete', (route) =>
      route.fulfill({ json: { alreadyCompleted: false, formEntryId: null } }),
    )
    await page.getByTestId('task-reason').fill('Within appetite')
    await page.getByTestId('task-approve').click()
    expect(body(await complete)).toEqual({
      entry: null,
      outcome: 'approve',
      reason: 'Within appetite',
    })
    await expect(page.getByTestId('task-panel')).toHaveCount(0)
  })

  test('rejects a task and sends the outcome', async ({ page }) => {
    await stub(page, [83], [task({ assignee: 'alex', claimedByMe: true })])
    const complete = page.waitForRequest('**/api/ProcessTask/task-1/Complete')
    await page.route('**/api/ProcessTask/task-1/Complete', (route) =>
      route.fulfill({ json: { alreadyCompleted: false, formEntryId: null } }),
    )
    await page.goto('/tasks')
    await open(page, 'task-1')

    await page.getByTestId('task-reject').click()
    expect(body(await complete)).toMatchObject({ outcome: 'reject' })
  })

  test('releases a held task', async ({ page }) => {
    await stub(page, [83], [task({ assignee: 'alex', claimedByMe: true })])
    const release = page.waitForRequest('**/api/ProcessTask/task-1/Release')
    await page.route('**/api/ProcessTask/task-1/Release', (route) =>
      route.fulfill({ json: task() }),
    )
    await page.goto('/tasks')
    await open(page, 'task-1')

    await expect(page.getByTestId('task-holder')).toContainText('You hold this task')
    await page.getByTestId('task-release').click()
    expect(body(await release)).toEqual({})
    await expect(page.getByTestId('task-holder')).toContainText('Unclaimed')
    await expect(page.getByTestId('task-claim')).toBeVisible()
  })

  test('does not let a task held by someone else be decided', async ({ page }) => {
    await stub(page, [83], [task({ assignee: 'sam' })])
    await page.goto('/tasks')
    await open(page, 'task-1')

    await expect(page.getByTestId('task-holder')).toContainText('sam holds this task.')
    await expect(page.getByTestId('task-approve')).toBeDisabled()
    await expect(page.getByTestId('task-reject')).toBeDisabled()
  })

  test('shows a server refusal of a claim and keeps the task unclaimed', async ({ page }) => {
    await stub(page, [83])
    await page.route('**/api/ProcessTask/task-1/Claim', (route) =>
      route.fulfill({ status: 409, json: 'Another user claimed it first.' }),
    )
    await page.goto('/tasks')
    await open(page, 'task-1')

    await page.getByTestId('task-claim').click()
    await expect(page.getByTestId('task-holder')).toContainText('Unclaimed')
    await expect(page.getByTestId('task-claim')).toBeEnabled()
  })

  test('offers reassignment only to someone who may reassign, and sends who and why', async ({
    page,
  }) => {
    await stub(page, [83, 84])
    const reassign = page.waitForRequest('**/api/ProcessTask/task-1/Reassign')
    await page.route('**/api/ProcessTask/task-1/Reassign', (route) =>
      route.fulfill({ json: task({ assignee: 'jo' }) }),
    )
    await page.goto('/tasks')
    await open(page, 'task-1')

    const submit = page.getByTestId('task-reassign-submit')

    await expect(submit).toBeDisabled()
    await page.getByTestId('task-reassign-user').fill(' jo ')
    await expect(submit).toBeDisabled()
    await page.getByTestId('task-reassign-reason').fill('On leave')
    await submit.click()
    expect(body(await reassign)).toEqual({ user: 'jo', reason: 'On leave' })
    await expect(page.getByTestId('task-holder')).toContainText('jo holds this task.')
  })

  test('hides reassignment from someone without the permission', async ({ page }) => {
    await stub(page, [83])
    await page.goto('/tasks')
    await open(page, 'task-1')

    await expect(page.getByTestId('task-panel')).toBeVisible()
    await expect(page.getByTestId('task-reassign')).toHaveCount(0)
  })

  test('completes a task that offers no outcome with an empty body', async ({ page }) => {
    await stub(page, [83], [task({ offersOutcome: false, assignee: 'alex', claimedByMe: true })])
    const complete = page.waitForRequest('**/api/ProcessTask/task-1/Complete')
    await page.route('**/api/ProcessTask/task-1/Complete', (route) =>
      route.fulfill({ json: { alreadyCompleted: false, formEntryId: null } }),
    )
    await page.goto('/tasks')
    await open(page, 'task-1')

    await page.getByTestId('task-complete').click()
    expect(body(await complete)).toEqual({ entry: null, outcome: null, reason: null })
  })

  test('makes a chosen outcome needing a reason wait for the reason', async ({ page }) => {
    await stub(
      page,
      [83],
      [
        task({
          offersOutcome: false,
          assignee: 'alex',
          claimedByMe: true,
          outcomes: [
            { key: 'accept', label: 'Accept', needsReason: false },
            { key: 'decline', label: 'Decline', needsReason: true },
          ],
        }),
      ],
    )
    const complete = page.waitForRequest('**/api/ProcessTask/task-1/Complete')
    await page.route('**/api/ProcessTask/task-1/Complete', (route) =>
      route.fulfill({ json: { alreadyCompleted: false, formEntryId: null } }),
    )
    await page.goto('/tasks')
    await open(page, 'task-1')

    const done = page.getByTestId('task-done')

    await expect(done).toBeDisabled()
    await page.getByTestId('task-outcome-decline').check()
    await expect(done).toBeDisabled()
    await page.getByTestId('task-outcome-reason').fill('Too risky')
    await expect(done).toBeEnabled()
    await done.click()
    expect(body(await complete)).toEqual({ entry: null, outcome: 'decline', reason: 'Too risky' })
  })

  test('shows a server refusal to complete and keeps the task open', async ({ page }) => {
    await stub(page, [83], [task({ assignee: 'alex', claimedByMe: true })])
    await page.route('**/api/ProcessTask/task-1/Complete', (route) =>
      route.fulfill({ status: 500, json: {} }),
    )
    await page.goto('/tasks')
    await open(page, 'task-1')

    await page.getByTestId('task-approve').click()
    await expect(page.getByTestId('task-panel')).toBeVisible()
    await expect(page.getByTestId('task-approve')).toBeEnabled()
  })

  test('links a task that belongs to a case to that case', async ({ page }) => {
    await stub(
      page,
      [83],
      [
        task({
          caseId: 42,
          caseKey: 'AccountId',
          caseKeyValue: 'ACC-9',
          offersOutcome: false,
          name: 'Check the file',
        }),
      ],
    )
    await page.goto('/tasks')

    const link = page.getByTestId('task-case-task-1')

    await expect(link).toHaveText('Check the file on ACC-9')
    await expect(link).toHaveAttribute('href', '/cases/42')
    await expect(page.getByTestId('tasks-table')).toContainText('Case 42')
  })

  test('has no accessibility violations in light and dark with a task open', async ({ page }) => {
    await stub(page, [83, 84], [task({ dueDate: iso, overdue: true })])
    await page.goto('/tasks')
    await open(page, 'task-1')
    await expect(page.getByTestId('task-reassign')).toBeVisible()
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
