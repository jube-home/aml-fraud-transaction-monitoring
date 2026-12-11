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
import { setLanguage, setTheme, settleAnimations } from './support'

const me = {
  userName: 'alex',
  landlord: false,
  permissions: [50] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const record = { id: 3, guid: 'g3', name: 'Counterparty network', active: true }

async function stub(
  page: Page,
  overrides: Record<string, unknown> = {},
  list: () => { status: number; json: unknown } = () => ({ status: 200, json: [record] }),
) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await stubFormModels(page, [
    modelOf({
      area: 'GraphRegistry',
      keys: { id: 'id', parent: null, naturalKey: 'name' },
      fields: [{ name: 'active', type: 'boolean' }],
    }),
  ])
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...me, ...overrides } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/GraphRegistry', (route) => route.fulfill(list()))
  await page.route('**/api/GraphRegistry/3', (route) => route.fulfill({ json: record }))
}

test.describe('Graph setup page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('lists graphs and opens one', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('adminGraphs-page')).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toBeVisible()
    await expect(page.getByTestId('adminGraphs-denied')).toHaveCount(0)
    await page.getByTestId('grid-action-open').click()
    await expect(page).toHaveURL(/path=section:graphs~adminGraphs:3/)
  })

  test('keeps the opened graph in the address across a reload', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/graphs')
    await page.getByTestId('grid-action-open').click()
    await expect(page).toHaveURL(/path=section:graphs~adminGraphs:3/)
    await page.reload()
    await expect(page).toHaveURL(/path=section:graphs~adminGraphs:3/)
    await expect(page.getByTestId('adminGraphs-page')).toBeVisible()
  })

  test('shows no rows for an empty registry', async ({ page }) => {
    await stub(page, {}, () => ({ status: 200, json: [] }))
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('adminGraphs-page')).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toHaveCount(0)
    await expect(page.getByTestId('adminGraphs-denied')).toHaveCount(0)
  })

  test('shows no rows and stays on the page when the list fails (500)', async ({ page }) => {
    await stub(page, {}, () => ({ status: 500, json: {} }))
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('adminGraphs-page')).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toHaveCount(0)
    await expect(page.getByTestId('adminGraphs-denied')).toHaveCount(0)
  })

  test('is denied without the graph permission', async ({ page }) => {
    await stub(page, { permissions: [] })
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('adminGraphs-denied')).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toHaveCount(0)
  })

  test('is denied when the current user cannot be loaded', async ({ page }) => {
    await stub(page)
    await page.route('**/api/Me', (route) => route.fulfill({ status: 500, json: {} }))
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('grid-action-open')).toHaveCount(0)
  })

  test('has no accessibility violations in light, dark and Arabic', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('grid-action-open')).toBeVisible()
    await settleAnimations(page)

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }

    await page.getByTestId('account-button').click()
    await setLanguage(page, 'ar')
    await page.keyboard.press('Escape')
    await settleAnimations(page)
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
  })
})
