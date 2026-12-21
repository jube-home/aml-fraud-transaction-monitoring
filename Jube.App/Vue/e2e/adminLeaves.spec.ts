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
import { me } from './hierarchyStub'
import { setLanguage, setTheme, settleAnimations } from './support'

async function stub(page: Page, overrides: Record<string, unknown> = {}) {
  await page.route('**/api/Me', (route) =>
    route.fulfill({
      json: { ...me, landlord: true, permissions: [31, 34, 35, 36, 38, 49], ...overrides },
    }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/TenantRegistry/ByFilter*', (route) =>
    route.fulfill({ json: [{ id: 1, name: 'Tenant one' }] }),
  )
  await page.route('**/api/TenantRegistry/1', (route) =>
    route.fulfill({ json: { id: 1, name: 'Tenant one' } }),
  )
  await page.route('**/api/SanctionEntrySource', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/Preservation/Summary', (route) =>
    route.fulfill({ json: { totalBytes: 0, minimumPasswordLength: 12, sections: [] } }),
  )
  await page.route('**/api/PreservationOperation**', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/PreservationSnapshot**', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/OpenTelemetry*', (route) =>
    route.fulfill({ json: [{ id: 1, name: 'Orders' }] }),
  )
  await stubFormModels(page, [
    modelOf({
      area: 'OpenTelemetryLogCounter',
      fields: [{ name: 'name', type: 'string' }],
    }),
    modelOf({ area: 'OpenTelemetryExclude', fields: [{ name: 'name', type: 'string' }] }),
  ])
}

test.describe('Administration menu', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('opens as hubs of routed pages', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/preservation?tab=move')

    const nav = page.getByRole('navigation', { name: 'Main navigation' })

    for (const name of ['Platform', 'Data and integration', 'Governance']) {
      await expect(nav.getByRole('link', { name, exact: true })).toBeVisible()
    }

    for (const [hub, cards] of [
      ['platform', ['tenants', 'security', 'performance', 'telemetry']],
      ['data', ['graphs', 'sanctionsLoader']],
      ['governance', ['preservation']],
    ] as const) {
      await page.goto(`/administration/hubs/${hub}`)
      await expect(page.getByTestId('adminHub-page')).toBeVisible()

      for (const card of cards) {
        await expect(page.getByTestId(`hub-open-${card}`)).toBeVisible()
      }
    }
  })

  test('hides the landlord-only pages from a tenant user', async ({ page }) => {
    await stub(page, { landlord: false })
    await page.goto('/administration/hubs/platform')

    await expect(page.getByTestId('hub-open-security')).toBeVisible()
    await expect(page.getByTestId('hub-open-tenants')).toHaveCount(0)
    await expect(page.getByTestId('hub-open-performance')).toHaveCount(0)
    await expect(page.getByTestId('hub-open-telemetry')).toHaveCount(0)

    await page.goto('/administration/hubs/data')
    await expect(page.getByTestId('hub-open-graphs')).toBeVisible()
    await expect(page.getByTestId('hub-open-sanctionsLoader')).toHaveCount(0)
  })
})

test.describe('Preservation tabs', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('switches between snapshots and import and export and keeps the choice in the address', async ({
    page,
  }) => {
    await stub(page)
    await page.goto('/administration/preservation')
    await expect(page.getByTestId('tab-snapshots')).toHaveAttribute('aria-selected', 'true')
    await page.getByTestId('tab-move').click()
    await expect(page).toHaveURL(/tab=move/)
    await expect(page.getByTestId('preservation-move')).toBeVisible()
    await page.reload()
    await expect(page.getByTestId('tab-move')).toHaveAttribute('aria-selected', 'true')
  })

  test('sends the old preservation addresses to their tab', async ({ page }) => {
    await stub(page)
    await page.goto('/preservation/move')
    await expect(page).toHaveURL(/\/administration\/hubs\/governance\?.*tab=move/)
    await page.goto('/preservation/snapshots')
    await expect(page).toHaveURL(/\/administration\/hubs\/governance\?.*tab=snapshots/)
  })
})

test.describe('Telemetry settings', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('switches between log counters and exclusions and keeps the choice in the address', async ({
    page,
  }) => {
    await stub(page)
    await page.goto('/administration/telemetry')
    await expect(page.getByTestId('tab-OpenTelemetryLogCounter')).toHaveAttribute(
      'aria-selected',
      'true',
    )
    await page.getByTestId('tab-OpenTelemetryExclude').click()
    await expect(page).toHaveURL(/area=OpenTelemetryExclude/)
    await page.reload()
    await expect(page.getByTestId('tab-OpenTelemetryExclude')).toHaveAttribute(
      'aria-selected',
      'true',
    )
  })
})

test.describe('Heading order of the pages a hub hosts', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  for (const path of [
    '/administration/telemetry',
    '/administration/sanctions-loader',
    '/administration/preservation?tab=snapshots',
  ]) {
    test(`never skips a heading level on ${path}`, async ({ page }) => {
      await stub(page)
      await page.goto(path)
      await settleAnimations(page)

      const levels = await page
        .locator('main h1, main h2, main h3, main h4, main h5, main h6')
        .evaluateAll((headings) => headings.map((heading) => Number(heading.tagName.slice(1))))

      expect(levels.length).toBeGreaterThan(1)
      levels
        .slice(1)
        .forEach((level, index) => expect(level - levels[index]).toBeLessThanOrEqual(1))
    })
  }
})

test.describe('Sanctions loader page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('shows the loader to a landlord', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/sanctions-loader')
    await expect(page.getByTestId('sanctions-loader')).toBeVisible()
  })
})

test.describe('Administration leaf pages accessibility', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  for (const path of [
    '/administration/preservation?tab=move',
    '/administration/telemetry',
    '/administration/sanctions-loader',
  ]) {
    test(`has no violations on ${path} in light, dark and Arabic`, async ({ page }) => {
      await stub(page)
      await page.goto(path)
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
  }
})

test.describe('Pages under a hub', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('a page that tells its own story carries the hub as its first beat and goes back to the tiles from it', async ({
    page,
  }) => {
    await stub(page)
    await page.route('**/api/TenantRegistry', (route) =>
      route.fulfill({ json: [{ id: 1, name: 'Tenant one' }] }),
    )
    await stubFormModels(page, [
      modelOf({ area: 'TenantRegistry', fields: [{ name: 'name', type: 'string' }] }),
    ])
    await page.goto('/administration/tenants')

    await expect(page).toHaveURL(/\/administration\/hubs\/platform\?path=section:tenants/)
    await expect(page.getByTestId('receipt-hub')).toContainText('Platform')
    await expect(page.getByTestId('beat-root')).toHaveAttribute('data-state', 'working')
    await expect(page.getByTestId('hub-open-tenants')).toHaveCount(0)

    await page.getByTestId('receipt-hub').click()

    await expect(page.getByTestId('hub-open-tenants')).toBeVisible()
    await expect(page).not.toHaveURL(/section:/)
  })

  test('the address of the page inside the hub survives a reload', async ({ page }) => {
    await stub(page)
    await page.route('**/api/TenantRegistry', (route) =>
      route.fulfill({ json: [{ id: 1, name: 'Tenant one' }] }),
    )
    await stubFormModels(page, [
      modelOf({ area: 'TenantRegistry', fields: [{ name: 'name', type: 'string' }] }),
    ])
    await page.goto('/administration/hubs/platform?path=section:tenants')
    await expect(page.getByTestId('receipt-hub')).toContainText('Platform')
    await page.reload()
    await expect(page.getByTestId('receipt-hub')).toContainText('Platform')
    await expect(page).toHaveURL(/section:tenants/)
  })
})
