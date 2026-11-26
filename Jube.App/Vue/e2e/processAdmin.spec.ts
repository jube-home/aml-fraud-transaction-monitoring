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
import { modelOf, stubFormModels } from './formModels'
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

async function axeBothThemes(page: Page) {
  await settleAnimations(page)

  for (const mode of ['light', 'dark'] as const) {
    await page.getByTestId('account-button').click()
    await setTheme(page, mode)
    await page.keyboard.press('Escape')
    await settleAnimations(page)
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
  }
}

function definition(patch: Record<string, unknown> = {}) {
  return {
    id: 1,
    definitionKey: 'periodic-kyc',
    kind: 1,
    name: 'Periodic KYC',
    latestVersionNumber: 2,
    latestStatus: 3,
    approvedVersionNumber: 2,
    createdUser: 'maker',
    createdDate: iso,
    ...patch,
  }
}

function version(patch: Record<string, unknown> = {}) {
  return {
    id: 21,
    processDefinitionId: 2,
    definitionKey: 'risk-table',
    kind: 2,
    versionNumber: 1,
    status: 2,
    contentHash: 'abc',
    guardVersion: 1,
    historyTimeToLiveDays: 30,
    topics: [],
    calledDefinitionKeys: [],
    decisionKeys: [],
    runAsUser: null,
    requiredPermissions: [5],
    submittedUser: 'maker',
    submittedDate: iso,
    decidedUser: null,
    decidedDate: null,
    decisionReason: null,
    deploymentId: null,
    engineDefinitionId: null,
    deployedDate: null,
    createdUser: 'maker',
    createdDate: iso,
    content: '<definitions id="risk-table"/>',
    ...patch,
  }
}

const dmn = (patch: Record<string, unknown> = {}) =>
  definition({
    id: 2,
    definitionKey: 'risk-table',
    kind: 2,
    name: 'Risk table',
    latestVersionNumber: 1,
    latestStatus: 2,
    approvedVersionNumber: null,
    ...patch,
  })

async function stubDefinitions(
  page: Page,
  list: unknown,
  versions: Record<number, unknown[]> = { 2: [version()] },
) {
  await page.route('**/api/ProcessDefinition', (route) =>
    typeof list === 'number'
      ? route.fulfill({ status: list, json: {} })
      : route.fulfill({ json: list }),
  )
  await page.route('**/api/ProcessDefinition/*/Versions', (route) => {
    const id = Number(route.request().url().split('/').at(-2))

    return route.fulfill({ json: versions[id] ?? [] })
  })
  await page.route('**/api/ProcessDefinition/Version/*', (route) => {
    const id = Number(route.request().url().split('/').at(-1))
    const found = Object.values(versions)
      .flat()
      .find((candidate) => (candidate as { id: number }).id === id)

    return route.fulfill({ json: found ?? {} })
  })
}

test.describe('Process definitions page', () => {
  test.use({ viewport: { width: 1440, height: 1100 } })

  test('lists the definitions, the count, and those waiting for approval', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, [definition(), dmn()])
    await page.goto('/administration/processes')

    await expect(page.getByTestId('process-table').locator('.tabulator-row')).toHaveCount(2)
    await expect(page.getByTestId('process-count')).toHaveText('2')
    await expect(page.getByTestId('process-pending')).toHaveText('Waiting for approval: 1')
    await expect(page.getByTestId('process-table')).toContainText('Periodic KYC')
    await expect(page.getByTestId('process-table')).toContainText('Decision table')
    await expect(page.getByTestId('process-table')).toContainText('Pending approval')
    await expect(page.getByTestId('process-waiting-count')).toHaveText('1')
    await expect(page.getByTestId('process-waiting')).toContainText('Risk table')
    await expect(page.getByTestId('process-waiting')).toContainText('maker')
  })

  test('filters the list by what is typed', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, [definition(), dmn()])
    await page.goto('/administration/processes')
    await expect(page.getByTestId('process-count')).toHaveText('2')

    await page.getByTestId('process-search').fill('risk')
    await expect(page.getByTestId('process-count')).toHaveText('1')
    await expect(page.getByTestId('process-table')).not.toContainText('Periodic KYC')
    await page.getByTestId('process-search').fill('zzz')
    await expect(page.getByTestId('process-count')).toHaveText('0')
    await expect(page.getByTestId('process-table')).toContainText('No process definitions yet.')
  })

  test('shows the empty list', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, [])
    await page.goto('/administration/processes')

    await expect(page.getByTestId('process-table')).toContainText('No process definitions yet.')
    await expect(page.getByTestId('process-count')).toHaveText('0')
    await expect(page.getByTestId('process-waiting')).toHaveCount(0)
  })

  test('says the definitions could not be loaded when the server fails', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, 500)
    await page.goto('/administration/processes')

    await expect(page.getByTestId('process-failed')).toBeVisible()
    await expect(page.getByTestId('process-table')).toHaveCount(0)
  })

  test('shows the denied message and asks for nothing without author or approve permission', async ({
    page,
  }) => {
    const asked: string[] = []

    await stub(page, [82, 86])
    await page.route('**/api/ProcessDefinition', (route) => {
      asked.push(route.request().url())

      return route.fulfill({ json: [] })
    })
    await page.goto('/administration/processes')

    await expect(page.getByTestId('process-denied')).toBeVisible()
    await expect(page.getByTestId('process-list')).toHaveCount(0)
    expect(asked).toEqual([])
  })

  test('hides the definitions card from the hub of someone without either permission', async ({
    page,
  }) => {
    await stub(page, [86])
    await page.goto('/administration/hubs/processes')

    await expect(page.getByTestId('hub-open-status')).toBeVisible()
    await expect(page.getByTestId('hub-open-definitions')).toHaveCount(0)
  })

  test('offers upload and new process to an author and not to an approver', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, [definition()])
    await page.goto('/administration/processes')
    await expect(page.getByTestId('process-table')).toBeVisible()
    await expect(page.getByTestId('process-upload-toggle')).toHaveCount(0)
    await expect(page.getByTestId('process-new')).toHaveCount(0)

    await page.unrouteAll({ behavior: 'ignoreErrors' })
    await stub(page, [81])
    await stubDefinitions(page, [definition()])
    await page.reload()
    await expect(page.getByTestId('process-upload-toggle')).toBeVisible()
    await expect(page.getByTestId('process-new')).toBeVisible()
  })

  test('sends an uploaded definition to the guard and lists what it refuses', async ({ page }) => {
    await stub(page, [81])
    await stubDefinitions(page, [definition()])
    const upload = page.waitForRequest('**/api/ProcessDefinition/Upload')
    await page.route('**/api/ProcessDefinition/Upload', (route) =>
      route.fulfill({
        json: {
          accepted: false,
          version: null,
          findings: [
            { code: 'JG014', message: 'A script task is not allowed.', line: 3, column: 9 },
          ],
        },
      }),
    )
    await page.goto('/administration/processes')

    await page.getByTestId('process-upload-toggle').click()
    const submit = page.getByTestId('process-upload-submit')

    await expect(submit).toBeDisabled()
    await page.getByTestId('process-upload-kind').selectOption('2')
    await page.getByTestId('process-upload-name').fill('Scripted')
    await page.getByTestId('process-upload-content').fill('<definitions/>')
    await expect(submit).toBeEnabled()
    await submit.click()

    expect((await upload).postDataJSON()).toEqual({
      kind: 2,
      name: 'Scripted',
      content: '<definitions/>',
    })
    await expect(page.getByTestId('process-findings')).toContainText('JG014')
    await expect(page.getByTestId('process-findings')).toContainText('(3:9)')
    await expect(page.getByTestId('process-findings')).toContainText(
      'A script task is not allowed.',
    )
    await page.getByTestId('process-upload-close').click()
    await expect(page.getByTestId('process-upload')).toHaveCount(0)
  })

  test('opens a waiting definition at its pending version from the waiting list', async ({
    page,
  }) => {
    await stub(page, [44])
    await stubDefinitions(page, [dmn()])
    await page.goto('/administration/processes')

    await page.getByTestId('process-waiting-open-2').click()
    await expect(page).toHaveURL(/path=/)
    await expect(page.getByTestId('process-viewer')).toBeVisible()
    await expect(page.getByTestId('process-version-facts-21')).toContainText('5')
    await page.getByTestId('process-source-toggle').locator('summary').click()
    await expect(page.getByTestId('process-source')).toContainText('risk-table')
    await page.getByTestId('process-version-back').click()
    await expect(page.getByTestId('process-detail')).toBeVisible()
  })

  test('lets a different approver approve a pending version', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, [dmn()])
    const approve = page.waitForRequest('**/api/ProcessDefinition/Version/21/Approve')
    await page.route('**/api/ProcessDefinition/Version/21/Approve', (route) =>
      route.fulfill({ json: version({ status: 3 }) }),
    )
    await page.goto('/administration/processes')
    await page.getByTestId('process-open-2').click()

    await expect(page.getByTestId('process-detail')).toBeVisible()
    await page.getByTestId('grid-action-approve').click()
    expect((await approve).method()).toBe('POST')
  })

  test('rejects with the typed reason', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, [dmn()])
    const reject = page.waitForRequest('**/api/ProcessDefinition/Version/21/Reject')
    await page.route('**/api/ProcessDefinition/Version/21/Reject', (route) =>
      route.fulfill({ json: version({ status: 4 }) }),
    )
    await page.goto('/administration/processes')
    await page.getByTestId('process-open-2').click()

    await page.getByTestId('grid-input-note').fill('Thresholds are wrong')
    await page.getByTestId('grid-action-reject').click()
    expect((await reject).postDataJSON()).toEqual({ reason: 'Thresholds are wrong' })
  })

  test('never offers the maker approve or reject on their own version', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, [dmn()], {
      2: [version({ createdUser: 'alex', submittedUser: 'alex' })],
    })
    await page.goto('/administration/processes')
    await page.getByTestId('process-open-2').click()

    await expect(page.getByTestId('approval-panel')).toBeVisible()
    await expect(page.getByTestId('grid-action-approve')).toHaveCount(0)
    await expect(page.getByTestId('grid-action-reject')).toHaveCount(0)
  })

  test('lets the submitter retract their pending version', async ({ page }) => {
    await stub(page, [81])
    await stubDefinitions(page, [dmn()], {
      2: [version({ createdUser: 'alex', submittedUser: 'alex' })],
    })
    const retract = page.waitForRequest('**/api/ProcessDefinition/Version/21/Retract')
    await page.route('**/api/ProcessDefinition/Version/21/Retract', (route) =>
      route.fulfill({ json: version({ status: 1 }) }),
    )
    await page.goto('/administration/processes')
    await page.getByTestId('process-open-2').click()

    await page.getByTestId('grid-action-retract').click()
    expect((await retract).method()).toBe('POST')
  })

  test('submits a draft with the permissions it needs after checking them', async ({ page }) => {
    await stub(page, [81])
    await stubDefinitions(page, [dmn({ latestStatus: 1 })], {
      2: [version({ status: 1, submittedUser: null, submittedDate: null })],
    })
    const submit = page.waitForRequest('**/api/ProcessDefinition/Version/21/Submit')
    await page.route('**/api/ProcessDefinition/Version/21/Submit', (route) =>
      route.fulfill({ json: version({ status: 2 }) }),
    )
    await page.goto('/administration/processes')
    await page.getByTestId('process-open-2').click()

    await page.getByTestId('grid-action-submit').click()
    const confirm = page.getByTestId('process-submit-confirm')

    await page.getByTestId('process-permissions').fill('5, x')
    await expect(page.getByTestId('process-permissions')).toHaveAttribute('aria-invalid', 'true')
    await expect(confirm).toBeDisabled()
    await page.getByTestId('process-permissions').fill('7 5')
    await expect(confirm).toBeEnabled()
    await confirm.click()
    expect((await submit).postDataJSON()).toEqual({ runAsUser: null, requiredPermissions: [5, 7] })
  })

  test('deletes an approved process for an approver, after confirming', async ({ page }) => {
    await stub(page, [44])
    await stubDefinitions(page, [definition()], {
      1: [version({ id: 11, processDefinitionId: 1, kind: 1, status: 3 })],
    })
    const retire = page.waitForRequest('**/api/ProcessDefinition/1/Retire')
    await page.route('**/api/ProcessDefinition/1/Retire', (route) =>
      route.fulfill({ json: definition({ latestStatus: 5 }) }),
    )
    await page.goto('/administration/processes')
    await page.getByTestId('process-open-1').click()

    await page.getByTestId('process-retire-1').click()
    await expect(page.getByTestId('confirm-host-dialog')).toBeVisible()
    await page.getByTestId('confirm-host-cancel').click()
    await page.getByTestId('process-retire-1').click()
    await page.getByTestId('confirm-host-confirm').click()
    expect((await retire).method()).toBe('POST')
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stub(page, [81, 44])
    await stubDefinitions(page, [definition(), dmn()])
    await page.goto('/administration/processes')
    await expect(page.getByTestId('process-table').locator('.tabulator-row')).toHaveCount(2)
    await page.getByTestId('process-upload-toggle').click()
    await axeBothThemes(page)
  })
})

const hooksModel = {
  ...modelOf({
    area: 'ProcessHook',
    fields: [{ name: 'name', type: 'string' }],
  }),
  listColumns: [
    { field: 'name', title: 'Name', order: 10, sortable: true, filterable: true, hidden: false },
  ],
} as unknown as ReturnType<typeof modelOf>

test.describe('Process hooks page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  async function stubHooks(page: Page, permissions: number[], hooks: unknown = []) {
    await stub(page, permissions)
    await stubFormModels(page, [hooksModel])
    await page.route('**/api/ProcessHook', (route) =>
      typeof hooks === 'number'
        ? route.fulfill({ status: hooks, json: {} })
        : route.fulfill({ json: hooks }),
    )
  }

  test('lists only the hooks that apply to every case workflow', async ({ page }) => {
    await stubHooks(
      page,
      [85],
      [
        { id: 1, name: 'Start KYC on create', scopeId: null },
        { id: 2, name: 'Workflow only hook', scopeId: 9 },
      ],
    )
    await page.goto('/administration/processes/hooks')

    await expect(page.getByTestId('hooks-unscoped-note')).toContainText(
      'apply to every case workflow',
    )
    await expect(page.getByTestId('crud-list')).toContainText('Start KYC on create')
    await expect(page.getByTestId('crud-list')).not.toContainText('Workflow only hook')
  })

  test('shows the denied message and no list without the hook permission', async ({ page }) => {
    const asked: string[] = []

    await stubHooks(page, [82])
    await page.route('**/api/ProcessHook', (route) => {
      asked.push(route.request().url())

      return route.fulfill({ json: [] })
    })
    await page.goto('/administration/processes/hooks')

    await expect(page.getByTestId('hooks-denied')).toBeVisible()
    await expect(page.getByTestId('crud-panel')).toHaveCount(0)
    expect(asked).toEqual([])
  })

  test('hides the hooks card from a hub reader without the permission', async ({ page }) => {
    await stubHooks(page, [86])
    await page.goto('/administration/hubs/processes')

    await expect(page.getByTestId('hub-open-hooks')).toHaveCount(0)
  })

  test('shows an empty list', async ({ page }) => {
    await stubHooks(page, [85], [])
    await page.goto('/administration/processes/hooks')

    await expect(page.getByTestId('crud-list')).toBeVisible()
    await expect(page.locator('.tabulator-row')).toHaveCount(0)
  })

  test('shows the server failure for the list', async ({ page }) => {
    await stubHooks(page, [85], 500)
    await page.goto('/administration/processes/hooks')

    await expect(page.getByTestId('hooks-unscoped-note')).toBeVisible()
    await expect(page.locator('.tabulator-row')).toHaveCount(0)
    await expect(page.getByRole('alert').first()).toBeVisible()
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stubHooks(page, [85], [{ id: 1, name: 'Start KYC on create', scopeId: null }])
    await page.goto('/administration/processes/hooks')
    await expect(page.getByTestId('crud-list')).toContainText('Start KYC on create')
    await axeBothThemes(page)
  })
})

function status(patch: Record<string, unknown> = {}) {
  return {
    engine: {
      reachable: true,
      authenticated: true,
      version: '7.21.0',
      roundTripMilliseconds: 12,
      problem: null,
    },
    load: { activeInstances: 14, completedLastDay: 9, openIncidents: 2 },
    backlog: [
      { topic: 'kyc.screen', waiting: 3, locked: 1, oldestWaiting: iso, oldestWaitingSeconds: 400 },
    ],
    outbox: { pending: 5, processing: 1, done: 100, dead: 1, oldestPendingSeconds: 30 },
    steps: { completed: 50, modelledErrors: 2, failed: 3, running: 4, unacknowledged: 6 },
    emissions: { recorded: 7, failed: 1, skipped: 2 },
    decisionLog: { outstanding: 0, exhausted: 0 },
    enabledHooks: 3,
    definitions: [
      {
        definitionKey: 'periodic-kyc',
        definitionName: 'Periodic KYC',
        approvedVersion: 2,
        instancesStarted: 40,
        lastStarted: iso,
      },
    ],
    metrics: {
      since: iso,
      instancesStarted: 10,
      stepsCompleted: 20,
      stepsModelledError: 1,
      stepsFailed: 2,
      eventsDone: 30,
      eventsDeferred: 4,
      eventsRetried: 5,
      eventsDead: 1,
    },
    ...patch,
  }
}

const deadRow = {
  id: 77,
  eventKind: 3,
  businessKey: 'case-9',
  status: 4,
  attempts: 5,
  reasonCode: 'NO_HOOK',
  createdDate: iso,
  nextAttemptDate: iso,
  hooksMatched: 0,
  hooksFired: 0,
}

const emissionRow = {
  id: 5,
  eventKind: 1,
  businessKey: 'case-1',
  status: 2,
  outboxId: 3,
  reasonCode: 'BAD_JSON',
  eventJson: '{}',
  createdDate: iso,
}

const statistics = [
  {
    definitionKey: 'periodic-kyc',
    definitionName: 'Periodic KYC',
    stepName: '',
    running: 4,
    completedLast24Hours: 2,
    overdue: 1,
    incidents: 0,
    averageMinutesInStep: null,
  },
  {
    definitionKey: 'periodic-kyc',
    definitionName: 'Periodic KYC',
    stepName: 'Collect documents',
    running: 3,
    completedLast24Hours: 1,
    overdue: 1,
    incidents: 2,
    averageMinutesInStep: 41.6,
  },
]

test.describe('Process status page', () => {
  test.use({ viewport: { width: 1440, height: 1400 } })

  async function stubStatus(
    page: Page,
    permissions: number[],
    patch: { status?: unknown; dead?: unknown[]; emissions?: unknown[]; statistics?: unknown } = {},
  ) {
    await stub(page, permissions)
    await page.route('**/api/ProcessMonitoring/Status', (route) =>
      typeof patch.status === 'number'
        ? route.fulfill({ status: patch.status, json: {} })
        : route.fulfill({ json: patch.status ?? status() }),
    )
    await page.route('**/api/ProcessMonitoring/Outbox/ByStatusId/*', (route) =>
      route.fulfill({ json: patch.dead ?? [deadRow] }),
    )
    await page.route('**/api/ProcessMonitoring/Emissions/Search', (route) =>
      route.fulfill({ json: patch.emissions ?? [emissionRow] }),
    )
    await page.route('**/api/ProcessSearch/Statistics', (route) =>
      typeof patch.statistics === 'number'
        ? route.fulfill({ status: patch.statistics, json: {} })
        : route.fulfill({ json: patch.statistics ?? statistics }),
    )
  }

  test('shows the engine, load, backlog, queue, steps, counters and definitions', async ({
    page,
  }) => {
    await stubStatus(page, [86])
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-engine')).toContainText('Healthy')
    await expect(page.getByTestId('status-engine')).toContainText('7.21.0')
    await expect(page.getByTestId('status-load')).toContainText('14')
    await expect(page.getByTestId('status-load')).toContainText('9')
    await expect(page.getByTestId('status-backlog')).toContainText('kyc.screen')
    await expect(page.getByTestId('status-queue')).toContainText('100')
    await expect(page.getByTestId('status-dead-count')).toHaveText('1')
    await expect(page.getByTestId('status-steps')).toContainText('50')
    await expect(page.getByTestId('status-metrics')).toContainText('30')
    await expect(page.getByTestId('status-definitions')).toContainText('Periodic KYC')
    await expect(page.getByTestId('status-definitions')).toContainText('40')
    await expect(page.getByTestId('status-emissions')).toContainText('BAD_JSON')
    await expect(page.getByTestId('status-dead')).toContainText('case-9')
    await expect(page.getByTestId('status-dead')).toContainText('NO_HOOK')
    await expect(page.getByTestId('status-decision-log')).toHaveCount(0)
  })

  test('says the engine is unhealthy and why', async ({ page }) => {
    await stubStatus(page, [86], {
      status: status({
        engine: {
          reachable: false,
          authenticated: false,
          version: null,
          roundTripMilliseconds: 0,
          problem: 'Connection refused',
        },
        load: null,
      }),
    })
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-engine')).toContainText('Not healthy')
    await expect(page.getByTestId('status-problem')).toHaveText('Connection refused')
    await expect(page.getByTestId('status-load')).toContainText('could not be asked for its load')
  })

  test('warns when decision log entries are outstanding', async ({ page }) => {
    await stubStatus(page, [86], {
      status: status({ decisionLog: { outstanding: 4, exhausted: 1 } }),
    })
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-decision-log-outstanding')).toContainText('4')
  })

  test('requeues a dead letter for someone who may, and sends nothing for others', async ({
    page,
  }) => {
    await stubStatus(page, [86, 84])
    const requeue = page.waitForRequest('**/api/ProcessMonitoring/Outbox/77/Requeue')
    await page.route('**/api/ProcessMonitoring/Outbox/77/Requeue', (route) =>
      route.fulfill({ status: 204 }),
    )
    await page.goto('/administration/processes/status')

    await page.getByTestId('requeue-77').click()
    expect((await requeue).method()).toBe('POST')
  })

  test('offers no requeue button without the requeue permission', async ({ page }) => {
    await stubStatus(page, [86])
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-dead')).toContainText('case-9')
    await expect(page.getByTestId('requeue-77')).toHaveCount(0)
  })

  test('shows no dead letters, no emission problems and no backlog when there are none', async ({
    page,
  }) => {
    await stubStatus(page, [86], {
      dead: [],
      emissions: [],
      status: status({
        backlog: [],
        outbox: { pending: 0, processing: 0, done: 0, dead: 0, oldestPendingSeconds: null },
      }),
    })
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-backlog')).toContainText('No')
    await expect(page.getByTestId('status-dead')).toContainText('No')
    await expect(page.getByTestId('status-emissions')).toContainText('No')
    await expect(page.getByTestId('requeue-77')).toHaveCount(0)
  })

  test('shows step statistics to someone who may search, with links into the instances', async ({
    page,
  }) => {
    await stubStatus(page, [86, 82])
    await page.goto('/administration/processes/status')

    const row = page.getByTestId('status-process-periodic-kyc-Collect documents')

    await expect(row).toContainText('Collect documents')
    await expect(row).toContainText('42 min')
    await expect(row.getByRole('link', { name: '3' })).toHaveAttribute(
      'href',
      /\/administration\/processes\/instances\?.*definitionKey=periodic-kyc.*stepKey=Collect\+documents|stepKey=Collect%20documents/,
    )
    await expect(row.getByRole('link', { name: '2' })).toHaveAttribute('href', /hasIncident=true/)
    await expect(page.getByTestId('status-process-periodic-kyc-')).toContainText('Periodic KYC')
  })

  test('hides step statistics without the search permission', async ({ page }) => {
    await stubStatus(page, [86])
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-definitions')).toBeVisible()
    await expect(page.getByTestId('status-processes')).toHaveCount(0)
  })

  test('says the step statistics failed without hiding the rest', async ({ page }) => {
    await stubStatus(page, [86, 82], { statistics: 500 })
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-processes-failed')).toBeVisible()
    await expect(page.getByTestId('status-definitions')).toBeVisible()
  })

  test('says the status could not be loaded when the server fails', async ({ page }) => {
    await stubStatus(page, [86], { status: 500 })
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-failed')).toBeVisible()
    await expect(page.getByTestId('status-engine')).toHaveCount(0)
  })

  test('shows the denied message and asks for nothing without the monitoring permission', async ({
    page,
  }) => {
    const asked: string[] = []

    await stubStatus(page, [82, 84])
    await page.route('**/api/ProcessMonitoring/Status', (route) => {
      asked.push(route.request().url())

      return route.fulfill({ json: status() })
    })
    await page.goto('/administration/processes/status')

    await expect(page.getByTestId('status-denied')).toBeVisible()
    await expect(page.getByTestId('status-engine')).toHaveCount(0)
    expect(asked).toEqual([])
  })

  test('hides the status card from a hub reader without the permission', async ({ page }) => {
    await stub(page, [82])
    await page.goto('/administration/hubs/processes')

    await expect(page.getByTestId('hub-open-instances')).toBeVisible()
    await expect(page.getByTestId('hub-open-status')).toHaveCount(0)
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stubStatus(page, [86, 84, 82])
    await page.goto('/administration/processes/status')
    await expect(page.getByTestId('status-processes')).toContainText('Collect documents')
    await axeBothThemes(page)
  })
})

const node = (id: string, kindId: number, name: string, patch: Record<string, unknown> = {}) => ({
  id,
  kindId,
  name,
  detail: null,
  enabled: true,
  running: 0,
  runs24Hours: 0,
  ...patch,
})

const processMap = {
  nodes: [
    node('m1', 1, 'Payments model'),
    node('w1', 2, 'Review workflow'),
    node('s1', 3, 'Escalated'),
    node('s2', 3, 'Closed'),
    node('p1', 8, 'Periodic KYC', { running: 4, runs24Hours: 9 }),
  ],
  edges: [
    { from: 'm1', to: 'w1', label: null },
    { from: 'w1', to: 's1', label: null },
    { from: 'w1', to: 's2', label: null },
    { from: 's1', to: 'p1', label: 'On entering (off)' },
  ],
  hosts: [],
}

test.describe('Process map page', () => {
  test.use({ viewport: { width: 1440, height: 1100 } })

  async function stubMap(page: Page, permissions: number[], map: unknown = processMap) {
    await stub(page, permissions)
    await page.route('**/api/ProcessMap/ByModelGuid/*', (route) =>
      typeof map === 'number'
        ? route.fulfill({ status: map, json: {} })
        : route.fulfill({ json: map }),
    )
    await page.route('**/api/ProcessMap', (route) =>
      typeof map === 'number'
        ? route.fulfill({ status: map, json: {} })
        : route.fulfill({ json: map }),
    )
  }

  test('draws the map as a graph and as a tree of what is attached', async ({ page }) => {
    await stubMap(page, [82])
    await page.goto('/administration/processes/map')

    await expect(page.getByTestId('process-map-graph')).toBeVisible()
    await expect(page.getByTestId('map-node-p1')).toContainText('Periodic KYC')
    await expect(page.getByTestId('map-node-p1')).toContainText('4')
    await expect(page.getByTestId('tree-model-m1')).toContainText('Payments model')
    await expect(page.getByTestId('tree-workflow-w1')).toContainText('Review workflow')
    await expect(page.getByTestId('tree-item-s1')).toContainText('Periodic KYC')
    await expect(page.getByTestId('tree-item-s1')).toContainText('Off')
    await expect(page.getByTestId('tree-item-s2')).toContainText('Nothing attached')
  })

  test('narrows the tree to the items with a process', async ({ page }) => {
    await stubMap(page, [82])
    await page.goto('/administration/processes/map')

    await expect(page.getByTestId('tree-item-s2')).toBeVisible()
    await page.getByTestId('process-map-show-attached').check()
    await expect(page.getByTestId('tree-item-s2')).toHaveCount(0)
    await expect(page.getByTestId('tree-item-s1')).toBeVisible()
    await page.getByTestId('process-map-show-all').check()
    await expect(page.getByTestId('tree-item-s2')).toBeVisible()
  })

  test('says so when no process is attached to anything', async ({ page }) => {
    await stubMap(page, [82], { nodes: [], edges: [], hosts: [] })
    await page.goto('/administration/processes/map')

    await expect(page.getByTestId('process-map-empty')).toHaveText(
      'No process is attached to anything yet.',
    )
    await expect(page.getByTestId('process-map-graph')).toHaveCount(0)
  })

  test('says the map could not be loaded when the server fails', async ({ page }) => {
    await stubMap(page, [82], 500)
    await page.goto('/administration/processes/map')

    await expect(
      page.getByRole('alert').filter({ hasText: 'The process map could not be loaded.' }),
    ).toBeVisible()
    await expect(page.getByTestId('process-map-graph')).toHaveCount(0)
  })

  test('shows the denied message and asks for nothing without the permission', async ({ page }) => {
    const asked: string[] = []

    await stubMap(page, [86])
    await page.route('**/api/ProcessMap**', (route) => {
      asked.push(route.request().url())

      return route.fulfill({ json: processMap })
    })
    await page.goto('/administration/processes/map')

    await expect(page.getByTestId('process-map-denied')).toBeVisible()
    expect(asked).toEqual([])
  })

  test('hides the map card from a hub reader without the permission', async ({ page }) => {
    await stub(page, [86])
    await page.goto('/administration/hubs/processes')

    await expect(page.getByTestId('hub-open-status')).toBeVisible()
    await expect(page.getByTestId('hub-open-map')).toHaveCount(0)
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stubMap(page, [82])
    await page.goto('/administration/processes/map')
    await expect(page.getByTestId('process-map-graph')).toBeVisible()
    await axeBothThemes(page)
  })
})
