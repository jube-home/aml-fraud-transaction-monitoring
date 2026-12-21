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
import { setLanguage } from './support'

const me = (permissions: number[]) => ({
  userName: 'alex',
  landlord: false,
  permissions,
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
})

const defaults = [
  { id: 101, guid: 'd-1', name: 'Cases: Registers', contextKindId: 1 },
  { id: 102, guid: 'd-2', name: 'Rules: Activation Rule Performance', contextKindId: 1 },
]

const own = { id: 5, guid: 'own-1', name: 'Sales overview', contextKindId: 1 }

interface Options {
  permissions?: number[]
  provisioned?: boolean
  entries?: (typeof own)[]
  provisionStatus?: number
  stateAfterConflict?: boolean
  edited?: number
}

interface Calls {
  posts: string[]
  states: number
}

async function stub(page: Page, options: Options = {}): Promise<Calls> {
  const calls: Calls = { posts: [], states: 0 }
  const entries = [...(options.entries ?? [own])]
  let provisioned = options.provisioned ?? false
  let generation = 0

  if (provisioned) entries.push(...defaults)

  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: me(options.permissions ?? [28, 31, 93]) }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/VisualisationRegistry/Summary', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/VisualisationRegistry/GetByShowInDirectory', (route) =>
    route.fulfill({ json: entries }),
  )
  await page.route('**/api/DefaultProvision/1', (route) => {
    calls.states += 1

    return route.fulfill({
      json: {
        areaId: 1,
        provisioned,
        templateCount: 2,
        pristineCount: provisioned ? 2 - (options.edited ?? 0) : 0,
        editedCount: provisioned ? (options.edited ?? 0) : 0,
        missingCount: provisioned ? 0 : 2,
      },
    })
  })
  await page.route('**/api/DefaultProvision/1/Provision', (route) => {
    calls.posts.push('Provision')

    if (options.provisionStatus) {
      provisioned = options.stateAfterConflict ?? provisioned

      return route.fulfill({ status: options.provisionStatus, body: '' })
    }

    provisioned = true
    entries.push(...defaults)

    return route.fulfill({
      json: {
        areaId: 1,
        copied: 2,
        replaced: 0,
        kept: 0,
        renamed: 0,
        skipped: 0,
        keptNames: [],
        renamedNames: [],
        skippedNames: [],
      },
    })
  })
  await page.route('**/api/DefaultProvision/1/Reset', (route) => {
    calls.posts.push('Reset')
    generation += 1

    const kept = options.edited ? [`Cases: Registers (kept 2026-12-07 10:0${generation})`] : []

    if (kept.length > 0) {
      entries.push({
        id: 200 + generation,
        guid: `k-${generation}`,
        name: kept[0]!,
        contextKindId: 1,
      })
    }

    return route.fulfill({
      json: {
        areaId: 1,
        copied: 0,
        replaced: 2 - kept.length,
        kept: kept.length,
        renamed: 0,
        skipped: 0,
        keptNames: kept,
        renamedNames: [],
        skippedNames: [],
      },
    })
  })

  return calls
}

test.describe('default reports', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('provisions the defaults and turns into Reset without a reload', async ({ page }) => {
    const calls = await stub(page)

    await page.goto('/visualisation')

    const button = page.getByTestId('default-provision-1')

    await expect(button).toHaveText('Provision default reports')
    await expect(page.getByTestId('directory-list')).not.toContainText('Cases: Registers')

    await button.click()

    await expect(page.getByTestId('default-reset-1')).toHaveText('Reset default reports')
    await expect(page.getByTestId('directory-list')).toContainText('Cases: Registers')
    await expect(page.getByTestId('toasts')).toContainText('Defaults provisioned: 2.')
    expect(calls.posts).toEqual(['Provision'])
  })

  test('places the button between Refresh and New', async ({ page }) => {
    await stub(page)
    await page.goto('/visualisation')

    const refresh = await page.getByTestId('directory-refresh').boundingBox()
    const provision = await page.getByTestId('default-provision-1').boundingBox()
    const created = await page.getByTestId('directory-new').boundingBox()

    expect(refresh!.x).toBeLessThan(provision!.x)
    expect(provision!.x).toBeLessThan(created!.x)
  })

  test('asks before a reset, shows the counts, and cancelling changes nothing', async ({
    page,
  }) => {
    const calls = await stub(page, { provisioned: true, edited: 1 })

    await page.goto('/visualisation')
    await page.getByTestId('default-reset-1').click()

    const dialog = page.getByTestId('confirm-host-dialog')

    await expect(dialog).toBeVisible()
    await expect(dialog).toContainText('Unchanged: 1')
    await expect(dialog).toContainText('Changed by you: 1')
    await expect(dialog).toContainText('Missing: 0')
    await expect(dialog).toContainText('kept as your own')

    await page.getByTestId('confirm-host-cancel').click()

    await expect(dialog).toBeHidden()
    expect(calls.posts).toEqual([])
  })

  test('keeps an edited default as the tenant own copy and lists it beside the fresh one', async ({
    page,
  }) => {
    const calls = await stub(page, { provisioned: true, edited: 1 })

    await page.goto('/visualisation')
    await page.getByTestId('default-reset-1').click()
    await page.getByTestId('confirm-host-confirm').click()

    await expect(page.getByTestId('toasts')).toContainText(
      'Reset complete: 1 replaced, 1 kept as your own.',
    )
    await expect(page.getByTestId('toasts')).toContainText(
      'Cases: Registers (kept 2026-12-07 10:01)',
    )
    await expect(page.getByTestId('directory-list')).toContainText('(kept 2026-12-07 10:01)')
    await expect(page.getByTestId('directory-list')).toContainText('Cases: Registers')
    expect(calls.posts).toEqual(['Reset'])
  })

  test('says so and turns into Reset when another administrator provisioned first', async ({
    page,
  }) => {
    await stub(page, { provisionStatus: 409, stateAfterConflict: true })
    await page.goto('/visualisation')
    await page.getByTestId('default-provision-1').click()

    await expect(page.getByTestId('toasts')).toBeVisible()
    await expect(page.getByTestId('default-reset-1')).toBeVisible()
  })

  test('shows neither button without the permission', async ({ page }) => {
    const calls = await stub(page, { permissions: [28, 31] })

    await page.goto('/visualisation')

    await expect(page.getByTestId('directory-new')).toBeVisible()
    await expect(page.getByTestId('default-provision-1')).toHaveCount(0)
    await expect(page.getByTestId('default-reset-1')).toHaveCount(0)
    expect(calls.states).toBe(0)
  })

  test('is reachable on an empty directory', async ({ page }) => {
    await stub(page, { entries: [] })
    await page.goto('/visualisation')

    await expect(page.getByTestId('directory-empty')).toBeVisible()
    await expect(page.getByTestId('default-provision-1')).toBeVisible()
  })

  test('speaks the language of the page and mirrors under right-to-left', async ({ page }) => {
    await stub(page)
    await page.goto('/visualisation')
    await page.getByTestId('account-button').click()
    await setLanguage(page, 'pl')

    await expect(page.getByTestId('default-provision-1')).toHaveText('Udostępnij domyślne raporty')

    await page.keyboard.press('Escape')
    await page.getByTestId('account-button').click()
    await setLanguage(page, 'ar')

    await expect(page.getByTestId('default-provision-1')).toHaveText('تجهيز التقارير الافتراضية')
    await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')

    const refresh = await page.getByTestId('directory-refresh').boundingBox()
    const provision = await page.getByTestId('default-provision-1').boundingBox()
    const created = await page.getByTestId('directory-new').boundingBox()

    expect(refresh!.x).toBeGreaterThan(provision!.x)
    expect(provision!.x).toBeGreaterThan(created!.x)
  })

  test('can be driven by the keyboard and returns focus to the button', async ({ page }) => {
    const calls = await stub(page, { provisioned: true })

    await page.goto('/visualisation')

    const button = page.getByTestId('default-reset-1')

    await button.focus()
    await page.keyboard.press('Enter')

    const dialog = page.getByTestId('confirm-host-dialog')

    await expect(dialog).toBeVisible()
    await page.keyboard.press('Escape')
    await expect(dialog).toBeHidden()
    await expect(button).toBeFocused()
    expect(calls.posts).toEqual([])

    await page.keyboard.press('Enter')
    await expect(dialog).toBeVisible()
    await page.getByTestId('confirm-host-confirm').focus()
    await page.keyboard.press('Enter')

    await expect(dialog).toBeHidden()
    await expect.poll(() => calls.posts).toEqual(['Reset'])
  })

  test('wraps the toolbar on a narrow screen without a horizontal scroll bar', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 800 })
    await stub(page)
    await page.goto('/visualisation')

    for (const id of ['directory-refresh', 'default-provision-1', 'directory-new']) {
      await expect(page.getByTestId(id)).toBeVisible()
      const box = await page.getByTestId(id).boundingBox()

      expect(box!.x).toBeGreaterThanOrEqual(0)
      expect(box!.x + box!.width).toBeLessThanOrEqual(390)
    }

    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    )

    expect(overflow).toBe(false)
  })

  test('shows Reset on first load for a tenant already provisioned', async ({ page }) => {
    await stub(page, { provisioned: true })
    await page.goto('/visualisation')

    await expect(page.getByTestId('default-reset-1')).toBeVisible()
    await expect(page.getByTestId('default-provision-1')).toHaveCount(0)
  })
})
