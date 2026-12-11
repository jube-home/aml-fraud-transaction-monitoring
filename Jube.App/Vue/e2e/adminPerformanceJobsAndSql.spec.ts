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

const me = {
  userName: 'root',
  landlord: true,
  permissions: [],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

function column(
  field: string,
  title: string,
  type: string,
  format: string,
  order: number,
  unit: string | null = null,
) {
  return {
    field,
    title,
    description: '',
    type,
    format,
    unit,
    order,
    sortable: true,
    hidden: false,
    numerator: null,
    denominator: null,
  }
}

const jobModel = {
  area: 'BackgroundJobPerformanceCounter',
  endpoint: '/api/BackgroundJobPerformanceCounter',
  title: 'Background job performance counter',
  snapshot: false,
  sortField: 'createdDate',
  sortDirection: 'desc',
  take: 2000,
  timeField: 'createdDate',
  windowMinutes: 60,
  search: { param: 'search', label: 'Job or instance contains', kind: 'text', options: [] },
  filters: [],
  columns: [
    column('createdDate', 'Created date', 'datetime', 'dateTime', 10),
    column('job', 'Job', 'string', 'default', 20),
    column('instance', 'Instance', 'string', 'default', 30),
    column('alive', 'Alive', 'integer', 'integer', 40),
    column('runs', 'Runs', 'integer', 'integer', 60),
    column('failures', 'Failures', 'integer', 'integer', 70),
    column('items', 'Items', 'integer', 'integer', 90),
    column('maximumMilliseconds', 'Max', 'integer', 'integer', 110, 'ms'),
    column('runningMilliseconds', 'Running now', 'integer', 'integer', 120, 'ms'),
    column('lastError', 'Last error', 'string', 'default', 170),
  ],
}

const sqlModel = {
  area: 'DynamicSqlPerformanceCounter',
  endpoint: '/api/DynamicSqlPerformanceCounter',
  title: 'Dynamic SQL performance counter',
  snapshot: false,
  sortField: 'createdDate',
  sortDirection: 'desc',
  take: 2000,
  timeField: 'createdDate',
  windowMinutes: 60,
  search: { param: 'search', label: 'Consumer or instance contains', kind: 'text', options: [] },
  filters: [],
  columns: [
    column('createdDate', 'Created date', 'datetime', 'dateTime', 10),
    column('consumer', 'Consumer', 'string', 'default', 20),
    column('instance', 'Instance', 'string', 'default', 30),
    column('executions', 'Executions', 'integer', 'integer', 40),
    column('timeouts', 'Timeouts', 'integer', 'integer', 60),
    column('rowLimitHits', 'Row limit hits', 'integer', 'integer', 80),
    column('totalMilliseconds', 'Total', 'integer', 'integer', 100, 'ms'),
  ],
}

const jobRows = [
  {
    createdDate: '2026-11-22T10:00:00Z',
    job: 'CachePruneTask',
    instance: 'node-a',
    alive: 1,
    runs: 6,
    failures: 0,
    items: 12,
    maximumMilliseconds: 340,
    runningMilliseconds: 0,
    lastError: null,
  },
  {
    createdDate: '2026-11-22T10:00:00Z',
    job: 'GraphJobs:Build',
    instance: 'node-a',
    alive: 0,
    runs: 0,
    failures: 0,
    items: 0,
    maximumMilliseconds: 0,
    runningMilliseconds: 0,
    lastError: 'Unexpected (ref 1a2b3c4d)',
  },
  {
    createdDate: '2026-11-22T10:00:00Z',
    job: 'CaseNarrativeJobs:Narratives',
    instance: 'node-b',
    alive: 1,
    runs: 0,
    failures: 0,
    items: 0,
    maximumMilliseconds: 0,
    runningMilliseconds: 1234567,
    lastError: null,
  },
]

const sqlRows = [
  {
    createdDate: '2026-11-22T10:00:00Z',
    consumer: 'DashboardCard',
    instance: 'node-a',
    executions: 90,
    timeouts: 3,
    rowLimitHits: 1,
    totalMilliseconds: 45210,
  },
]

type Mode = 'rows' | 'empty' | 'error'

async function stub(page: Page, mode: Mode = 'rows', landlord = true) {
  const requests: string[] = []

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...me, landlord } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/GridModel', (route) =>
    route.fulfill({ json: ['BackgroundJobPerformanceCounter', 'DynamicSqlPerformanceCounter'] }),
  )
  await page.route('**/api/GridModel/BackgroundJobPerformanceCounter', (route) =>
    route.fulfill({ json: jobModel }),
  )
  await page.route('**/api/GridModel/DynamicSqlPerformanceCounter', (route) =>
    route.fulfill({ json: sqlModel }),
  )

  const respond = (rows: unknown[]) => (route: import('@playwright/test').Route) => {
    requests.push(route.request().url())

    if (mode === 'error') return route.fulfill({ status: 500, json: {} })

    const list = mode === 'empty' ? [] : rows

    return route.fulfill({
      json: { rows: list, total: list.length, statistics: { columns: {} } },
    })
  }

  await page.route('**/api/BackgroundJobPerformanceCounter?**', respond(jobRows))
  await page.route('**/api/DynamicSqlPerformanceCounter?**', respond(sqlRows))

  return requests
}

test.describe('Performance hub: background jobs and dynamic SQL', () => {
  test.use({ viewport: { width: 1400, height: 1000 } })

  test('both counters appear under Engine and the family holds eighteen', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/performance?path=family:Engine')

    await expect(page.getByTestId('perf-areas').getByTestId(/^hub-open-/)).toHaveCount(18)
    await expect(page.getByTestId('hub-open-BackgroundJobPerformanceCounter')).toContainText(
      'Background job performance counter',
    )
    await expect(page.getByTestId('hub-open-DynamicSqlPerformanceCounter')).toContainText(
      'Dynamic SQL performance counter',
    )
  })

  test('drills into the job grid with its columns, units and rows', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/performance?path=family:Engine')

    await page.getByTestId('hub-open-BackgroundJobPerformanceCounter').click()

    await expect(page).toHaveURL(
      /path=section:performance~family:Engine,area:BackgroundJobPerformanceCounter$/,
    )
    const grid = page.getByTestId('payload-grid-BackgroundJobPerformanceCounter')
    await expect(grid).toBeVisible()
    await expect(grid.getByRole('columnheader', { name: /Alive/ })).toBeVisible()
    await expect(grid.getByRole('columnheader', { name: /Running now \(ms\)/ })).toBeVisible()
    await expect(grid.getByRole('columnheader', { name: /Max \(ms\)/ })).toBeVisible()
    await expect(page.getByTestId('payload-count')).toContainText('3')
    await expect(
      page.locator('.tabulator-row').filter({ hasText: 'CachePruneTask' }),
    ).toContainText('340')
  })

  test('a dead job and a stuck job are told apart by their own values', async ({ page }) => {
    await stub(page)
    await page.goto(
      '/administration/performance?path=family:Engine,area:BackgroundJobPerformanceCounter',
    )

    const healthy = page.locator('.tabulator-row').filter({ hasText: 'CachePruneTask' })
    const dead = page.locator('.tabulator-row').filter({ hasText: 'GraphJobs:Build' })
    const stuck = page.locator('.tabulator-row').filter({ hasText: 'CaseNarrativeJobs:Narratives' })

    await expect(dead).toContainText('Unexpected (ref 1a2b3c4d)')
    await expect(dead.locator('[tabulator-field="alive"]')).toHaveText('0')
    await expect(healthy.locator('[tabulator-field="alive"]')).toHaveText('1')
    await expect(stuck.locator('[tabulator-field="runningMilliseconds"]')).toHaveText('1,234,567')
    await expect(healthy.locator('[tabulator-field="runningMilliseconds"]')).toHaveText('0')
  })

  test('searches the job grid by job or instance and sends it to the endpoint', async ({
    page,
  }) => {
    const requests = await stub(page)
    await page.goto(
      '/administration/performance?path=family:Engine,area:BackgroundJobPerformanceCounter',
    )
    await expect(page.getByTestId('payload-count')).toBeVisible()

    await page.getByTestId('payload-search').fill('Graph')
    await page.getByTestId('payload-apply').click()

    await expect.poll(() => requests.at(-1) ?? '').toContain('search=Graph')

    await page.getByTestId('payload-search').fill('node-a')
    await page.getByTestId('payload-apply').click()

    await expect.poll(() => requests.at(-1) ?? '').toContain('search=node-a')
  })

  test('changing the time window asks for the new range', async ({ page }) => {
    const requests = await stub(page)
    await page.goto(
      '/administration/performance?path=family:Engine,area:DynamicSqlPerformanceCounter',
    )
    await expect(page.getByTestId('payload-count')).toBeVisible()

    await page.getByTestId('payload-from').fill('2026-11-20T00:00')
    await page.getByTestId('payload-apply').click()

    await expect.poll(() => requests.at(-1) ?? '').toMatch(/from=2026-11-(19|20)/)
  })

  test('the SQL grid shows consumer rows with timeouts and row cap hits', async ({ page }) => {
    const requests = await stub(page)
    await page.goto(
      '/administration/performance?path=family:Engine,area:DynamicSqlPerformanceCounter',
    )

    const row = page.locator('.tabulator-row').filter({ hasText: 'DashboardCard' })
    await expect(row).toContainText('45,210')
    await expect(row.locator('[tabulator-field="timeouts"]')).toHaveText('3')
    await expect(row.locator('[tabulator-field="rowLimitHits"]')).toHaveText('1')

    await page.getByTestId('payload-search').fill('Dash')
    await page.getByTestId('payload-apply').click()
    await expect.poll(() => requests.at(-1) ?? '').toContain('search=Dash')
  })

  test('says so when there are no rows', async ({ page }) => {
    await stub(page, 'empty')
    await page.goto(
      '/administration/performance?path=family:Engine,area:BackgroundJobPerformanceCounter',
    )

    await expect(page.getByTestId('payload-count')).toContainText('0')
    await expect(page.getByText('No rows')).toBeVisible()
  })

  test('says so when the rows cannot be loaded and offers a retry', async ({ page }) => {
    await stub(page, 'error')
    await page.goto(
      '/administration/performance?path=family:Engine,area:DynamicSqlPerformanceCounter',
    )

    await expect(page.getByTestId('payload-error')).toBeVisible()
    await expect(page.getByTestId('payload-error').getByRole('button')).toBeVisible()
  })

  test('a tenant user is told the counters are for the landlord and sees neither', async ({
    page,
  }) => {
    await stub(page, 'rows', false)
    await page.goto('/administration/performance?path=family:Engine')

    await expect(page.getByTestId('perf-denied')).toBeVisible()
    await expect(page.getByTestId('hub-open-BackgroundJobPerformanceCounter')).toHaveCount(0)
    await expect(page.getByTestId('hub-open-DynamicSqlPerformanceCounter')).toHaveCount(0)
  })

  for (const theme of ['light', 'dark'] as const) {
    test(`has no accessibility violations in ${theme} on both grids`, async ({ page }) => {
      await stub(page)
      await page.goto('/administration/performance')
      await expect(page.getByTestId('story')).toBeVisible()
      await page.getByTestId('account-button').click()
      await setTheme(page, theme)
      await page.keyboard.press('Escape')

      for (const area of ['BackgroundJobPerformanceCounter', 'DynamicSqlPerformanceCounter']) {
        await page.evaluate((target) => {
          window.history.pushState(
            {},
            '',
            `/administration/performance?path=family:Engine,area:${target}`,
          )
          window.dispatchEvent(new PopStateEvent('popstate'))
        }, area)
        await expect(page.getByTestId(`payload-grid-${area}`)).toBeVisible()
        await expect(page.getByTestId('payload-count')).toBeVisible()
        await settleAnimations(page)

        const results = await new AxeBuilder({ page })
          .include('[data-testid="adminPerformance-page"]')
          .analyze()

        expect(
          results.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90))}`),
        ).toEqual([])
      }
    })
  }
})
