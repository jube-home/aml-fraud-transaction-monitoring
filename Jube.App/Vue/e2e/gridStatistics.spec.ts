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
import { me } from './hierarchyStub'
import { settleAnimations } from './support'

const model = {
  area: 'HttpProcessingCounter',
  endpoint: '/api/HttpProcessingCounter',
  title: 'Http processing counter',
  snapshot: false,
  sortField: 'createdDate',
  sortDirection: 'desc',
  take: 2000,
  timeField: 'createdDate',
  windowMinutes: 60,
  search: null,
  filters: [],
  columns: [
    {
      field: 'queueDepth',
      title: 'Queue depth',
      description: '',
      type: 'integer',
      format: 'integer',
      unit: null,
      order: 10,
      sortable: true,
      hidden: false,
      numerator: null,
      denominator: null,
    },
  ],
}

const statistics = {
  columns: {
    queueDepth: {
      min: 0,
      max: 412,
      mean: 96.4,
      median: 60,
      standardDeviation: 88.12,
      count: 322,
      firstQuartile: 22.5,
      thirdQuartile: 131.25,
      lowerWhisker: 0,
      upperWhisker: 288,
      outlierCount: 0,
      outliers: [],
      histogram: [
        { bin: 0, frequency: 120 },
        { bin: 41.2, frequency: 80 },
        { bin: 82.4, frequency: 54 },
        { bin: 123.6, frequency: 31 },
        { bin: 164.8, frequency: 18 },
        { bin: 206, frequency: 9 },
        { bin: 247.2, frequency: 5 },
        { bin: 288.4, frequency: 3 },
        { bin: 329.6, frequency: 1 },
        { bin: 370.8, frequency: 1 },
      ],
    },
    droppedCount: {
      min: 0,
      max: 0,
      mean: 0,
      median: 0,
      standardDeviation: 0,
      histogram: [],
      count: 0,
      firstQuartile: 0,
      thirdQuartile: 0,
      lowerWhisker: 0,
      upperWhisker: 0,
      outlierCount: 0,
      outliers: [],
    },
  },
}

const chart =
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><rect width="10" height="10"/></svg>'

async function open(page: Page) {
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...me, landlord: true } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/TenantRegistry/1', (route) =>
    route.fulfill({ json: { id: 1, name: 'Tenant one' } }),
  )
  await page.route('**/api/TenantRegistry/ByFilter*', (route) =>
    route.fulfill({ json: [{ id: 1, name: 'Tenant one' }] }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/FormModel', (route) => route.fulfill({ status: 404, json: {} }))
  await page.route('**/api/GridModel/All', (route) => route.fulfill({ json: [model] }))
  await page.route('**/api/GridModel/HttpProcessingCounter', (route) =>
    route.fulfill({ json: model }),
  )
  await page.route('**/api/HttpProcessingCounter**', (route) =>
    route.fulfill({
      json: {
        rows: [{ queueDepth: 5 }],
        total: 1,
        statistics,
      },
    }),
  )
  await page.goto('/administration/performance?path=family:Engine,area:HttpProcessingCounter')
  await expect(page.getByTestId('payload-statistics')).toHaveAttribute('open', '')
  await expect(page.getByTestId('payload-statistics').locator('.tabulator-row')).toHaveCount(2)
}

const statisticRows = (page: Page) =>
  page.getByTestId('payload-statistics').locator('.tabulator-row')

test.describe('GridStatistics', () => {
  test.use({ viewport: { width: 1600, height: 1000 } })

  test('shows the figures per column without a chart, and a dash where there are no values', async ({
    page,
  }) => {
    await open(page)

    const rows = statisticRows(page)

    await expect(rows.nth(0)).toContainText('droppedCount')
    await expect(rows.nth(0)).not.toContainText('0.00')
    await expect(rows.nth(0)).toContainText('–')
    await expect(rows.nth(1)).toContainText('Queue depth')
    await expect(rows.nth(1)).toContainText('322')
    await expect(rows.nth(1)).toContainText('22.50')
    await expect(rows.nth(1)).toContainText('131.25')
    await expect(rows.nth(1)).toContainText('412.00')
    await expect(rows.nth(1).locator('svg[role=img]')).toHaveCount(0)
  })

  test('draws a histogram and a box plot when a row is expanded', async ({ page }) => {
    const drawn: string[] = []

    await page.route('**/api/Chart/PayloadStatistics/*', (route) => {
      drawn.push(new URL(route.request().url()).pathname.split('/').pop()!)

      return route.fulfill({ contentType: 'image/svg+xml', body: chart })
    })
    await open(page)

    await statisticRows(page).nth(1).getByTestId('grid-expand').click()

    const detail = page.getByTestId('statistics-detail')

    await expect(detail.getByTestId('jube-chart').locator('svg')).toHaveCount(2)
    await expect(detail.getByTestId('statistics-summary')).toContainText('108.75')
    expect(drawn.sort()).toEqual(['BoxPlot', 'Histogram'])

    await settleAnimations(page)

    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
  })

  test('says when a column has no values and asks for no chart', async ({ page }) => {
    let calls = 0

    await page.route('**/api/Chart/PayloadStatistics/*', (route) => {
      calls += 1

      return route.fulfill({ contentType: 'image/svg+xml', body: chart })
    })
    await open(page)

    await statisticRows(page).nth(0).getByTestId('grid-expand').click()

    await expect(page.getByTestId('statistics-detail')).toContainText('No values')
    expect(calls).toBe(0)
  })

  test('shows the display name, and the column name when there is none', async ({ page }) => {
    await open(page)

    const rows = statisticRows(page)

    await expect(rows.nth(1)).toContainText('Queue depth')
    await expect(rows.nth(1)).not.toContainText('queueDepth')
    await expect(rows.nth(0)).toContainText('droppedCount')
  })

  test('sorts by a figure from the column header', async ({ page }) => {
    await open(page)

    const panel = page.getByTestId('payload-statistics')

    await panel.locator('.tabulator-col', { hasText: 'Mean' }).click()
    await panel.locator('.tabulator-col', { hasText: 'Mean' }).click()

    await expect(statisticRows(page).first()).toContainText('Queue depth')
  })

  test('has no accessibility violations', async ({ page }) => {
    await open(page)
    await settleAnimations(page)

    const results = await new AxeBuilder({ page }).analyze()

    expect(results.violations).toEqual([])
  })
})
