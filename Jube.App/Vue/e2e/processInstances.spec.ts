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
import { bodyParams, settleAnimations, setTheme } from './support'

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
  <bpmn:process id="kyc" isExecutable="true">
    <bpmn:startEvent id="start"/>
    <bpmn:serviceTask id="check" name="Check"/>
    <bpmn:sequenceFlow id="f1" sourceRef="start" targetRef="check"/>
  </bpmn:process>
  <bpmndi:BPMNDiagram id="di">
    <bpmndi:BPMNPlane id="pl" bpmnElement="kyc">
      <bpmndi:BPMNShape id="s1" bpmnElement="start"><dc:Bounds x="100" y="100" width="36" height="36"/></bpmndi:BPMNShape>
      <bpmndi:BPMNShape id="s2" bpmnElement="check"><dc:Bounds x="200" y="78" width="100" height="80"/></bpmndi:BPMNShape>
    </bpmndi:BPMNPlane>
  </bpmndi:BPMNDiagram>
</bpmn:definitions>`

const iso = '2026-11-10T09:00:00Z'

function row(patch: Record<string, unknown> = {}) {
  return {
    instanceId: 7,
    definitionKey: 'periodic-kyc',
    definitionName: 'Periodic KYC',
    businessKey: 'chg-7',
    caseId: null,
    caseKeyValue: null,
    stateId: 1,
    stepName: 'Collect documents',
    waitingOnKindId: 1,
    waitingOnName: 'Reviewer',
    waitingSince: iso,
    dueDate: null,
    overdue: false,
    hasIncident: false,
    startedUser: 'alex',
    createdDate: iso,
    endedDate: null,
    outcome: null,
    mirroredDate: iso,
    ...patch,
  }
}

function result(rows: unknown[], patch: Record<string, unknown> = {}) {
  return {
    rows,
    total: rows.length,
    nextCursor: null,
    byState: [
      { name: 'RUNNING', count: 2 },
      { name: 'COMPLETED', count: 1 },
      { name: 'CANCELLED', count: 1 },
    ],
    byDefinition: [{ name: 'periodic-kyc', count: 2 }],
    byStep: [{ name: 'Collect documents', count: 1 }],
    ...patch,
  }
}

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

async function stubSearch(
  page: Page,
  make: (query: URLSearchParams) => unknown,
  seen: URLSearchParams[] = [],
) {
  await page.route('**/api/ProcessSearch', (route) => {
    const query = bodyParams(route)

    seen.push(query)

    const payload = make(query)

    return typeof payload === 'number'
      ? route.fulfill({ status: payload, json: {} })
      : route.fulfill({ json: payload })
  })
}

test.describe('Process instances page', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  test('lists instances with the state counts, the step and who they wait on', async ({ page }) => {
    await stub(page, [82])
    await stubSearch(page, () =>
      result([
        row(),
        row({
          instanceId: 8,
          businessKey: '55',
          caseId: 55,
          caseKeyValue: 'ACC-55',
          hasIncident: true,
          waitingOnKindId: 2,
          waitingOnName: 'sam',
        }),
      ]),
    )
    await page.goto('/administration/processes/instances')

    await expect(page.getByTestId('search-table').locator('.tabulator-row')).toHaveCount(2)
    await expect(page.getByTestId('search-count-running')).toHaveText('2')
    await expect(page.getByTestId('search-count-completed')).toHaveText('2')
    await expect(page.getByTestId('search-count-all')).toHaveText('4')
    await expect(page.getByTestId('search-state-running')).toHaveAttribute('aria-pressed', 'true')
    await expect(page.getByTestId('search-shown')).toContainText('Showing 2 of 2')
    await expect(page.getByTestId('search-as-of')).toBeVisible()
    await expect(page.getByTestId('search-table')).toContainText('Collect documents')
    await expect(page.getByTestId('search-table')).toContainText('Reviewer')
    await expect(page.getByTestId('search-table')).toContainText('sam')
    await expect(page.getByTestId('search-case-8')).toHaveText('ACC-55')
    await expect(page.getByTestId('search-case-8')).toHaveAttribute('href', '/cases/55')
    await expect(page.getByTestId('instance-open-7')).toHaveAttribute(
      'href',
      '/administration/processes/instances/7',
    )
  })

  test('sends the filters to the server and keeps them in the address', async ({ page }) => {
    const seen: URLSearchParams[] = []

    await stub(page, [82])
    await stubSearch(page, () => result([row()]), seen)
    await page.goto('/administration/processes/instances')
    await expect(page.getByTestId('search-table')).toBeVisible()

    expect(seen[0]!.get('state')).toBe('running')
    expect(seen[0]!.get('sort')).toBe('started')
    expect(seen[0]!.get('descending')).toBe('true')
    expect(seen[0]!.get('limit')).toBe('50')

    await page.getByTestId('search-state-completed').click()
    await expect(page).toHaveURL(/state=completed/)
    await expect.poll(() => seen.at(-1)!.get('state')).toBe('completed')

    await page.getByTestId('search-definition').selectOption('periodic-kyc')
    await expect.poll(() => seen.at(-1)!.get('definitionKey')).toBe('periodic-kyc')

    await page.getByTestId('search-step').selectOption('Collect documents')
    await expect.poll(() => seen.at(-1)!.get('stepKey')).toBe('Collect documents')

    await page.getByTestId('search-business-key').fill('chg-7')
    await page.getByTestId('search-started-by').fill('alex')
    await page.getByTestId('search-submit').click()
    await expect(page).toHaveURL(/businessKey=chg-7/)
    await expect.poll(() => seen.at(-1)!.get('businessKey')).toBe('chg-7')
    expect(seen.at(-1)!.get('startedUser')).toBe('alex')

    await page.getByTestId('search-overdue').check()
    await expect.poll(() => seen.at(-1)!.get('overdue')).toBe('true')
    await page.getByTestId('search-incident').check()
    await expect.poll(() => seen.at(-1)!.get('hasIncident')).toBe('true')

    await page.getByTestId('search-sort').selectOption('due')
    await expect.poll(() => seen.at(-1)!.get('sort')).toBe('due')
    await page.getByTestId('search-direction').click()
    await expect.poll(() => seen.at(-1)!.get('descending')).toBe('false')
    await expect(page.getByTestId('search-direction')).toContainText('Oldest first')

    await page.getByTestId('search-waiting').selectOption('role')
    await page.getByTestId('search-waiting-name').fill('Reviewer')
    await page.getByTestId('search-submit').click()
    await expect.poll(() => seen.at(-1)!.get('waitingOn')).toBe('role:Reviewer')

    await page.getByTestId('search-clear').click()
    await expect(page).not.toHaveURL(/businessKey=/)
    await expect.poll(() => seen.at(-1)!.get('state')).toBe('running')
    expect(seen.at(-1)!.get('businessKey')).toBeNull()
    await expect(page.getByTestId('search-clear')).toBeDisabled()
  })

  test('restores the filters from the address on a reload', async ({ page }) => {
    const seen: URLSearchParams[] = []

    await stub(page, [82])
    await stubSearch(page, () => result([row()]), seen)
    await page.goto(
      '/administration/processes/instances?state=all&businessKey=chg-7&overdue=true&sort=age&desc=false',
    )

    await expect(page.getByTestId('search-business-key')).toHaveValue('chg-7')
    await expect(page.getByTestId('search-overdue')).toBeChecked()
    await expect(page.getByTestId('search-state-all')).toHaveAttribute('aria-pressed', 'true')
    await expect(page.getByTestId('search-sort')).toHaveValue('age')
    await expect.poll(() => seen.length).toBeGreaterThan(0)
    expect(seen[0]!.get('state')).toBe('all')
    expect(seen[0]!.get('businessKey')).toBe('chg-7')
    expect(seen[0]!.get('descending')).toBe('false')
  })

  test('loads the next page with the cursor and appends it', async ({ page }) => {
    const seen: URLSearchParams[] = []

    await stub(page, [82])
    await stubSearch(
      page,
      (query) =>
        query.get('cursor') === 'c2'
          ? result([row({ instanceId: 9, businessKey: 'chg-9' })], { total: 2 })
          : result([row()], { total: 2, nextCursor: 'c2' }),
      seen,
    )
    await page.goto('/administration/processes/instances')

    await expect(page.getByTestId('search-table').locator('.tabulator-row')).toHaveCount(1)
    await page.getByTestId('search-more').click()
    await expect(page.getByTestId('search-table').locator('.tabulator-row')).toHaveCount(2)
    await expect(page.getByTestId('search-more')).toHaveCount(0)
    expect(seen.some((query) => query.get('cursor') === 'c2')).toBe(true)
  })

  test('opens the instance from its process name', async ({ page }) => {
    await stub(page, [82])
    await stubSearch(page, () => result([row()]))
    await page.route('**/api/ProcessInstance/7', (route) => route.fulfill({ json: detail() }))
    await page.goto('/administration/processes/instances')

    await page.getByTestId('instance-open-7').click()
    await expect(page).toHaveURL(/\/administration\/processes\/instances\/7$/)
    await expect(page.getByTestId('adminProcessInstance-page')).toBeVisible()
  })

  test('exports the rows it shows as CSV', async ({ page }) => {
    await stub(page, [82])
    await stubSearch(page, () => result([row()]))
    await page.goto('/administration/processes/instances')
    await expect(page.getByTestId('search-table')).toBeVisible()

    const download = page.waitForEvent('download')

    await page.getByRole('button', { name: /CSV/ }).first().click()
    const file = await download

    expect(file.suggestedFilename()).toMatch(/^processes-\d{4}-\d{2}-\d{2}\.csv$/)
  })

  test('says so when nothing matches', async ({ page }) => {
    await stub(page, [82])
    await stubSearch(page, () => result([], { byState: [] }))
    await page.goto('/administration/processes/instances')

    await expect(page.getByTestId('search-empty')).toHaveText('No processes match.')
    await expect(page.getByTestId('search-table')).toHaveCount(0)
    await expect(page.getByTestId('search-count-all')).toHaveText('0')
  })

  test('says the search failed when the server does', async ({ page }) => {
    await stub(page, [82])
    await stubSearch(page, () => 500)
    await page.goto('/administration/processes/instances')

    await expect(page.getByTestId('search-failed')).toHaveText(
      'The processes could not be searched.',
    )
    await expect(page.getByTestId('search-table')).toHaveCount(0)
  })

  test('shows the denied message and never searches without the permission', async ({ page }) => {
    const seen: URLSearchParams[] = []

    await stub(page, [81, 84, 86])
    await stubSearch(page, () => result([row()]), seen)
    await page.goto('/administration/processes/instances')

    await expect(page.getByTestId('search-denied')).toBeVisible()
    await expect(page.getByTestId('search-filter')).toHaveCount(0)
    expect(seen).toEqual([])
  })

  test('hides the instances card from the hub of someone without the permission', async ({
    page,
  }) => {
    await stub(page, [86])
    await page.goto('/administration/processes')

    await expect(page.getByTestId('hub-open-status')).toBeVisible()
    await expect(page.getByTestId('hub-open-search')).toHaveCount(0)
    await expect(page.getByTestId('hub-open-map')).toHaveCount(0)
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stub(page, [82])
    await stubSearch(page, () =>
      result([
        row({ overdue: true, dueDate: iso }),
        row({
          instanceId: 8,
          hasIncident: true,
          stateId: 2,
          endedDate: iso,
          outcome: 'approved',
        }),
      ]),
    )
    await page.goto('/administration/processes/instances')
    await expect(page.getByTestId('search-table').locator('.tabulator-row')).toHaveCount(2)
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

function detail(patch: Record<string, unknown> = {}) {
  return {
    instance: {
      instanceId: 7,
      definitionKey: 'periodic-kyc',
      definitionName: 'Periodic KYC',
      businessKey: 'chg-7',
      startedUser: 'alex',
      hookId: null,
      createdDate: iso,
      state: 'ACTIVE',
      endTime: null,
    },
    diagramXml,
    versionNumber: 3,
    activities: [
      {
        activityId: 'start',
        name: 'Started',
        type: 'startEvent',
        cancelled: false,
        startTime: iso,
        endTime: iso,
      },
      {
        activityId: 'check',
        name: 'Check',
        type: 'serviceTask',
        cancelled: false,
        startTime: iso,
        endTime: null,
      },
    ],
    incidents: [
      {
        id: 'inc-1',
        type: 'failedExternalTask',
        message: 'Screening vendor timed out',
        activityId: 'check',
        timestamp: iso,
        open: true,
        canRetry: true,
      },
      {
        id: 'inc-2',
        type: 'failedExternalTask',
        message: 'Old problem',
        activityId: 'check',
        timestamp: iso,
        open: false,
        canRetry: false,
      },
    ],
    steps: [
      {
        topic: 'kyc.screen',
        activityId: 'check',
        status: 4,
        attempts: 3,
        errorCode: 'TIMEOUT',
        startedDate: iso,
        finishedDate: null,
        acknowledgedDate: null,
        correlationId: null,
      },
    ],
    variables: [
      { name: 'customer', type: 'String', value: 'ACC-7' },
      { name: 'screen_rootRunId', type: 'Long', value: '4242' },
    ],
    engineReachable: true,
    ...patch,
  }
}

test.describe('Process instance page', () => {
  test.use({ viewport: { width: 1440, height: 1000 } })

  async function stubDetail(page: Page, permissions: number[], payload: unknown = detail()) {
    await stub(page, permissions)
    await page.route('**/api/ProcessInstance/7', (route) =>
      typeof payload === 'number'
        ? route.fulfill({ status: payload, json: {} })
        : route.fulfill({ json: payload }),
    )
  }

  test('shows the summary, diagram, incidents, timeline, steps and variables', async ({ page }) => {
    await stubDetail(page, [82])
    await page.goto('/administration/processes/instances/7')

    const summary = page.getByTestId('instance-summary')

    await expect(summary).toContainText('Periodic KYC')
    await expect(summary).toContainText('v3')
    await expect(summary).toContainText('chg-7')
    await expect(page.getByTestId('instance-state')).toContainText('Active')
    await expect(summary).toContainText('alex')
    await expect(page.getByTestId('process-preview').locator('svg').first()).toBeVisible()
    await expect(page.getByTestId('instance-incidents')).toContainText('Screening vendor timed out')
    await expect(page.getByTestId('instance-incidents')).toContainText('Old problem')
    await expect(page.getByTestId('instance-timeline')).toContainText('serviceTask')
    await expect(page.getByTestId('instance-steps')).toContainText('kyc.screen')
    await expect(page.getByTestId('instance-steps')).toContainText('Failed')
    await expect(page.getByTestId('instance-steps')).toContainText('TIMEOUT')
    await expect(page.getByTestId('instance-variables')).toContainText('ACC-7')
    await expect(page.getByTestId('instance-engine-down')).toHaveCount(0)
    await expect(page.getByTestId('instance-agent-run')).toHaveAttribute(
      'href',
      '/administration/ask-jooby/runs/4242',
    )
  })

  test('goes back to the list of instances', async ({ page }) => {
    await stubDetail(page, [82])
    await page.route('**/api/ProcessSearch', (route) => route.fulfill({ json: result([]) }))
    await page.goto('/administration/processes/instances/7')

    await page.getByTestId('instance-back').click()
    await expect(page).toHaveURL(/\/administration\/processes\?path=section:search$/)
    await expect(page.getByTestId('adminProcessInstances-page')).toBeVisible()
  })

  test('says the engine could not be reached when history is missing', async ({ page }) => {
    await stubDetail(
      page,
      [82],
      detail({ engineReachable: false, incidents: [], steps: [], variables: [], activities: [] }),
    )
    await page.goto('/administration/processes/instances/7')

    await expect(page.getByTestId('instance-engine-down')).toBeVisible()
    await expect(page.getByTestId('instance-incidents')).toContainText('No incidents.')
    await expect(page.getByTestId('instance-steps')).toContainText(
      'No steps have been run by Jube yet.',
    )
    await expect(page.getByTestId('instance-variables')).toContainText('No variables.')
  })

  test('asks the engine to retry an open incident that can be retried', async ({ page }) => {
    await stubDetail(page, [82, 84])
    const retry = page.waitForRequest('**/api/ProcessInstance/7/Incident/inc-1/Retry')
    await page.route('**/api/ProcessInstance/7/Incident/inc-1/Retry', (route) =>
      route.fulfill({ status: 204 }),
    )
    await page.goto('/administration/processes/instances/7')

    const buttons = page.getByTestId('instance-incidents').getByTestId('grid-action-retry')

    await expect(buttons).toHaveCount(1)
    await buttons.click()
    expect((await retry).method()).toBe('POST')
  })

  test('cancels a running instance only with a reason, and sends it', async ({ page }) => {
    await stubDetail(page, [82, 84])
    const cancel = page.waitForRequest('**/api/ProcessInstance/7/Cancel')
    await page.route('**/api/ProcessInstance/7/Cancel', (route) => route.fulfill({ status: 204 }))
    await page.goto('/administration/processes/instances/7')

    const button = page.getByTestId('instance-cancel-button')

    await expect(button).toBeDisabled()
    await page.getByTestId('instance-cancel-reason').fill('Raised in error')
    await expect(button).toBeEnabled()
    await button.click()
    expect((await cancel).postDataJSON()).toEqual({ reason: 'Raised in error' })
  })

  test('shows a server refusal to cancel and keeps the form', async ({ page }) => {
    await stubDetail(page, [82, 84])
    await page.route('**/api/ProcessInstance/7/Cancel', (route) =>
      route.fulfill({ status: 409, json: 'Already finished.' }),
    )
    await page.goto('/administration/processes/instances/7')

    await page.getByTestId('instance-cancel-reason').fill('Raised in error')
    await page.getByTestId('instance-cancel-button').click()
    await expect(page.getByTestId('instance-cancel-reason')).toHaveValue('Raised in error')
    await expect(page.getByTestId('instance-cancel-button')).toBeEnabled()
  })

  test('offers neither cancel nor retry buttons without the incident permission, or once finished', async ({
    page,
  }) => {
    await stubDetail(page, [82])
    await page.goto('/administration/processes/instances/7')
    await expect(page.getByTestId('instance-incidents')).toContainText('Screening vendor timed out')
    await expect(page.getByTestId('instance-cancel')).toHaveCount(0)

    await page.unrouteAll({ behavior: 'ignoreErrors' })
    await stubDetail(
      page,
      [82, 84],
      detail({ instance: { ...detail().instance, state: 'COMPLETED', endTime: iso } }),
    )
    await page.reload()
    await expect(page.getByTestId('instance-state')).toContainText('Completed')
    await expect(page.getByTestId('instance-cancel')).toHaveCount(0)
  })

  test('shows the denied message and never asks for the instance without the permission', async ({
    page,
  }) => {
    const asked: string[] = []

    await stub(page, [81, 86])
    await page.route('**/api/ProcessInstance/7', (route) => {
      asked.push(route.request().url())

      return route.fulfill({ json: detail() })
    })
    await page.goto('/administration/processes/instances/7')

    await expect(page.getByTestId('instance-denied')).toBeVisible()
    await expect(page.getByTestId('instance-summary')).toHaveCount(0)
    expect(asked).toEqual([])
  })

  test('says the instance could not be loaded when the server fails', async ({ page }) => {
    await stubDetail(page, [82], 500)
    await page.goto('/administration/processes/instances/7')

    await expect(page.getByTestId('instance-failed')).toBeVisible()
    await expect(page.getByTestId('instance-summary')).toHaveCount(0)
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stubDetail(page, [82, 84])
    await page.goto('/administration/processes/instances/7')
    await expect(page.getByTestId('instance-variables')).toContainText('ACC-7')
    await expect(page.getByTestId('process-preview').locator('svg').first()).toBeVisible()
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
