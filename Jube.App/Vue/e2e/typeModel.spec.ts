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

import { expect, type Page } from '@playwright/test'
import { test } from './fixtures'
import { modelOf, stubFormModels } from './formModels'
import { me, models as baseModels, stubHierarchy } from './hierarchyStub'

async function stub(page: Page) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await stubHierarchy(page)
  await stubFormModels(page, [
    ...baseModels,
    modelOf({
      area: 'OpenTelemetryLogCounter',
      fields: [{ name: 'name', type: 'string' }],
    }),
  ])
  await page.route('**/api/Me', (route) =>
    route.fulfill({
      json: { ...me, landlord: true, permissions: [5, 6, 34, 35, 36, 40, 60] },
    }),
  )
  await page.route('**/api/OpenTelemetryLogCounter**', (route) =>
    route.fulfill({ json: [{ id: 1, name: 'Orders' }] }),
  )
}

function countRequests(page: Page) {
  const paths: string[] = []

  page.on('request', (request) => paths.push(new URL(request.url()).pathname))

  return {
    count: (path: string) => paths.filter((candidate) => candidate === path).length,
    subPaths: (prefix: string) => paths.filter((candidate) => candidate.startsWith(prefix)),
    reset: () => paths.splice(0),
  }
}

async function walk(page: Page) {
  const nav = page.getByRole('navigation', { name: 'Main navigation' })

  await page
    .getByRole('grid', { name: 'Models' })
    .locator('.tabulator-row', { hasText: 'Fraud model' })
    .getByTestId('grid-action-open')
    .click()
  await expect(page.getByTestId('beat-model')).toContainText('Fraud model')
  await page.getByTestId('hub-open-CaseWorkflow').click()
  await expect(page.getByTestId('beat-CaseWorkflow:12')).toHaveAttribute('data-state', 'working')
  await page.getByTestId('receipt-model').click()
  await expect(page.getByTestId('beat-model')).toHaveAttribute('data-state', 'working')
  await nav
    .locator('summary')
    .filter({ hasText: /^\s*Administration\s*$/ })
    .click()
  await nav.getByRole('link', { name: 'Platform' }).click()
  await page.getByTestId('hub-open-telemetry').click()
  await expect(page.getByTestId('crud-panel')).toBeVisible()
  await nav.getByRole('link', { name: 'Models', exact: true }).click()
  await expect(page.getByTestId('models-count')).toHaveText('2 models')
}

test.describe('Type models', () => {
  test.use({ viewport: { width: 1500, height: 1100 } })

  test.beforeEach(async ({ page }) => {
    await stub(page)
  })

  test('walking from models to a record, a hub list, an administration page and back asks for the form models and the wire schema once each', async ({
    page,
  }) => {
    const requests = countRequests(page)

    await page.goto('/models')
    await expect(page.getByTestId('models-count')).toHaveText('2 models')
    await walk(page)

    expect(requests.count('/api/FormModel')).toBe(1)
    expect(requests.count('/api/WireSchema')).toBe(1)
    expect(requests.subPaths('/api/FormModel/')).toEqual([])
    expect(requests.subPaths('/api/WireSchema/')).toEqual([])
  })

  test('the shell is not remounted across that walk', async ({ page }) => {
    await page.goto('/models')
    await expect(page.getByTestId('models-count')).toHaveText('2 models')
    await page
      .getByTestId('sidebar-toggle')
      .evaluate((element) => Object.assign(element, { walkMarker: true }))

    await walk(page)

    expect(
      await page.getByTestId('sidebar-toggle').evaluate((element) => 'walkMarker' in element),
    ).toBe(true)
  })

  test('asks for the form models and the wire schema once each again after a reload', async ({
    page,
  }) => {
    const requests = countRequests(page)

    await page.goto('/models')
    await expect(page.getByTestId('models-count')).toHaveText('2 models')

    requests.reset()
    await page.reload()
    await expect(page.getByTestId('models-count')).toHaveText('2 models')

    expect(requests.count('/api/FormModel')).toBe(1)
    expect(requests.count('/api/WireSchema')).toBe(1)
  })
})
