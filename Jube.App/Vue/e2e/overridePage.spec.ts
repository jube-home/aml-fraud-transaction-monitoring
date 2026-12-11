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
import { setLanguage, setTheme, settleAnimations } from './support'

const guid = '11111111-1111-1111-1111-111111111111'

const baseMe = {
  userName: 'alex',
  landlord: false,
  permissions: [2],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

interface Put {
  path: string
  body: Record<string, unknown>
}

interface Options {
  permissions?: number[]
  putStatus?: number
  puts?: Put[]
  keysStatus?: number
  emptyKeys?: boolean
  awaiting?: boolean
}

async function stub(page: Page, options: Options = {}) {
  const puts = options.puts ?? []
  const putStatus = options.putStatus ?? 200
  const models = [
    {
      name: 'Payments',
      entityAnalysisModelGuid: guid,
      hasOverride: false,
      overrideKind: 0,
      deleteExpiryDate: null,
    },
  ]
  const rules = [
    {
      name: 'High value',
      hasOverride: true,
      entityAnalysisModelActivationRuleOverrideId: 7,
      entityAnalysisModelGuid: guid,
      enableForce: true,
      overrideKind: 0,
      deleteExpiryDate: null,
    },
  ]

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...baseMe, permissions: options.permissions ?? [2] } }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/EntityAnalysisModelRequestXPath/ByOverrideKey', (route) =>
    route.fulfill({ json: [{ name: 'AccountId' }] }),
  )
  await page.route('**/api/EntityApproval/PendingByKind?kind=*', (route) =>
    route.fulfill({
      json:
        options.awaiting && route.request().url().endsWith('kind=22')
          ? [
              {
                kind: 22,
                entityId: 1,
                name: 'AccountId = A1',
                version: 1,
                deleted: false,
                makerUser: 'maker',
                parentId: null,
                scopeKey: 'AccountId',
                scopeValue: 'A1',
              },
            ]
          : [],
    }),
  )
  await page.route('**/api/GetEntityAnalysisModelOverrideQuery/Keys', (route) =>
    options.keysStatus
      ? route.fulfill({ status: options.keysStatus, json: {} })
      : route.fulfill({
          json: options.emptyKeys
            ? []
            : [
                {
                  overrideKey: 'AccountId',
                  enabledOnModels: 1,
                  values: 2,
                  overrides: 3,
                  forced: 1,
                  activationRules: 2,
                  allActivationRules: 4,
                  nextExpiryDate: null,
                  lastCreatedDate: '2026-10-20T10:00:00Z',
                },
              ],
        }),
  )
  await page.route('**/api/GetEntityAnalysisModelOverrideQuery/Values**', (route) =>
    route.fulfill({
      json: [
        {
          overrideKeyValue: 'ACC-1',
          name: 'Payments',
          entityAnalysisModelGuid: guid,
          overrideKind: 1,
          createdUser: 'Administrator',
          createdDate: '2026-10-20T10:00:00Z',
          deleteExpiryDate: null,
        },
      ],
    }),
  )
  await page.route('**/api/GetEntityAnalysisModelOverrideQuery?**', (route) =>
    route.fulfill({ json: models }),
  )
  await page.route('**/api/GetEntityAnalysisModelActivationRuleOverrideQuery**', (route) =>
    route.fulfill({ json: rules }),
  )
  await page.route('**/api/EntityAnalysisModelOverride**', (route) => {
    if (route.request().method() !== 'PUT') return route.fallback()

    const body = route.request().postDataJSON() as Record<string, unknown>

    puts.push({ path: new URL(route.request().url()).pathname, body })

    return route.fulfill({
      status: putStatus,
      json:
        putStatus === 200
          ? {}
          : { errors: [{ propertyName: 'x', errorMessage: 'Not allowed by the server.' }] },
    })
  })
  await page.route('**/api/EntityAnalysisModelActivationRuleOverride**', (route) => {
    if (route.request().method() !== 'PUT') return route.fallback()

    puts.push({
      path: new URL(route.request().url()).pathname,
      body: route.request().postDataJSON() as Record<string, unknown>,
    })

    return route.fulfill({ status: putStatus, json: {} })
  })
}

const modes = {
  light: (page: Page) => setTheme(page, 'light'),
  dark: (page: Page) => setTheme(page, 'dark'),
  arabic: (page: Page) => setLanguage(page, 'ar'),
}

test.describe('Override page', () => {
  test.use({ viewport: { width: 1400, height: 1000 } })

  test('is the Overrides tab of Models, and the old address lands there', async ({ page }) => {
    await stub(page)
    await page.goto('/override')

    await expect(page).toHaveURL(/\/models\?tab=overrides$/)
    await expect(page).toHaveTitle(/Models/)
    await expect(page.getByTestId('override-page')).toBeVisible()
    await expect(page.getByTestId('beat-keys')).toHaveAttribute('data-state', 'working')
    await expect(page.getByTestId('override-page')).toContainText('AccountId')
  })

  test('marks the key that holds changes awaiting the checker, and not one without', async ({
    page,
  }) => {
    await stub(page, { permissions: [2, 44, 45], awaiting: true })
    await page.goto('/models?tab=overrides')

    const row = page.getByRole('row', { name: /AccountId/ })

    await expect(row).toContainText('1 awaiting approval')

    await stub(page, { permissions: [2], awaiting: true })
    await page.goto('/models?tab=overrides')

    await expect(page.getByRole('row', { name: /AccountId/ })).not.toContainText(
      'awaiting approval',
    )
  })

  test('drills by clicking and the address follows each step', async ({ page }) => {
    await stub(page)
    await page.goto('/models?tab=overrides')

    await page.getByTestId('grid-action-open').click()

    await expect(page).toHaveURL(/key=AccountId$/)
    await expect(page.getByTestId('receipt-keys')).toBeVisible()
    await expect(page.getByTestId('receipt-keys')).toBeVisible()
    await expect(page.getByTestId('beat-key:AccountId')).toHaveAttribute('data-state', 'working')
    await expect(page.getByTestId('beat-key:AccountId')).toContainText('ACC-1')

    await page.getByTestId('grid-action-open').click()

    await expect(page).toHaveURL(/key=AccountId&value=ACC-1$/)
    await expect(page.getByTestId('receipt-key:AccountId')).toContainText('2 values')
    await expect(page.getByTestId('receipt-key:AccountId')).toContainText('1 forced')
    await expect(page.locator('[aria-label="Models"] .tabulator-row')).toHaveCount(1)
  })

  test('a deep link rebuilds the drill and expands the named model', async ({ page }) => {
    await stub(page)
    await page.goto(`/models?tab=overrides&key=AccountId&value=ACC-1&model=${guid}`)

    await expect(page.getByTestId('beat-value:ACC-1')).toHaveAttribute('data-state', 'working')
    await expect(page.getByTestId('receipt-keys')).toBeVisible()
    await expect(page.getByTestId('receipt-key:AccountId')).toBeVisible()
    await expect(page.getByTestId(`override-rules-${guid}`).locator('.tabulator-row')).toHaveCount(
      1,
    )
  })

  test('expanding a model is written to the address without a history entry', async ({ page }) => {
    await stub(page)
    await page.goto('/models?tab=overrides')
    await page.getByTestId('grid-action-open').click()
    await page.getByTestId('grid-action-open').click()
    await page.getByTestId('grid-expand').click()

    await expect(page).toHaveURL(new RegExp(`model=${guid}`))

    await page.goBack()

    await expect(page).toHaveURL(/key=AccountId$/)
  })

  test('the browser Back and Forward buttons climb and descend the trail', async ({ page }) => {
    await stub(page)
    await page.goto('/models?tab=overrides')
    await page.getByTestId('grid-action-open').click()
    await page.getByTestId('grid-action-open').click()

    await expect(page.getByTestId('beat-value:ACC-1')).toHaveAttribute('data-state', 'working')

    await page.goBack()

    await expect(page).toHaveURL(/key=AccountId$/)
    await expect(page.getByTestId('beat-key:AccountId')).toHaveAttribute('data-state', 'working')

    await page.goBack()

    await expect(page.getByTestId('beat-keys')).toHaveAttribute('data-state', 'working')

    await page.goForward()
    await page.goForward()

    await expect(page).toHaveURL(/key=AccountId&value=ACC-1$/)
    await expect(page.getByTestId('beat-value:ACC-1')).toHaveAttribute('data-state', 'working')
  })

  test('a receipt and the trail reopen an earlier beat and drop what is below', async ({
    page,
  }) => {
    await stub(page)
    await page.goto('/models?tab=overrides&key=AccountId&value=ACC-1')

    await page.getByTestId('receipt-key:AccountId').click()

    await expect(page).toHaveURL(/key=AccountId$/)
    await expect(page.getByTestId('beat-value:ACC-1')).toHaveCount(0)

    await page.getByTestId('receipt-keys').click()

    await expect(page).toHaveURL(/\/models\?tab=overrides$/)
    await expect(page.getByTestId('beat-keys')).toHaveAttribute('data-state', 'working')
  })

  test('the selector looks a value up exactly', async ({ page }) => {
    await stub(page)
    await page.goto('/models?tab=overrides')
    await page.getByTestId('override-key').selectOption('AccountId')
    await page.getByTestId('override-value').fill('NEW-9')
    await page.getByTestId('override-fetch').click()

    await expect(page).toHaveURL(/key=AccountId&value=NEW-9$/)
    await expect(page.getByTestId('beat-value:NEW-9')).toHaveAttribute('data-state', 'working')
  })

  test('a change is sent and a refusal reverts the switch with the server reason', async ({
    page,
  }) => {
    const puts: Put[] = []

    await stub(page, { puts, putStatus: 400 })
    await page.goto('/models?tab=overrides&key=AccountId&value=ACC-1')

    const toggle = page.locator('[aria-label="Models"] .tabulator-row input[type=checkbox]').first()

    await toggle.check()

    await expect.poll(() => puts.length).toBe(1)
    expect(puts[0]!.body).toMatchObject({ overrideKey: 'AccountId', overrideKeyValue: 'ACC-1' })
    await expect(page.getByTestId('override-problems')).toContainText('Not allowed by the server.')
    await expect(toggle).not.toBeChecked()
  })

  test('without the Force permission Force is not offered and the page says why', async ({
    page,
  }) => {
    await stub(page, { permissions: [2] })
    await page.goto(`/models?tab=overrides&key=AccountId&value=ACC-1&model=${guid}`)

    await expect(page.getByTestId('override-no-force')).toBeVisible()
    await expect(
      page.getByTestId(`override-rules-${guid}`).locator('select').first().locator('option'),
    ).toHaveText(['Suppress'])
  })

  test('with the Force permission Force is offered where the rule allows it', async ({ page }) => {
    await stub(page, { permissions: [2, 62] })
    await page.goto(`/models?tab=overrides&key=AccountId&value=ACC-1&model=${guid}`)

    await expect(page.getByTestId('override-no-force')).toHaveCount(0)
    await expect(
      page.getByTestId(`override-rules-${guid}`).locator('select').first().locator('option'),
    ).toHaveText(['Suppress', 'Force'])
  })

  test('offers no Overrides tab, and no override page, to a person who may not manage overrides', async ({
    page,
  }) => {
    await stub(page, { permissions: [3] })
    await page.goto('/models?tab=overrides')

    await expect(page.getByTestId('models-page')).toBeVisible()
    await expect(page.getByRole('tab')).toHaveCount(0)
    await expect(page.getByTestId('override-page')).toHaveCount(0)
    await expect(page.getByTestId('override-manager')).toHaveCount(0)
  })

  test('shows the empty state when no key offers overrides', async ({ page }) => {
    await stub(page, { emptyKeys: true })
    await page.goto('/models?tab=overrides')

    await expect(page.getByTestId('override-page')).toContainText('No Request XPath')
  })

  test('shows the error state when the keys cannot be loaded', async ({ page }) => {
    await stub(page, { keysStatus: 500 })
    await page.goto('/models?tab=overrides')

    await expect(page.getByRole('alert').first()).toContainText('could not be loaded')
  })

  test('titles the button column Actions and keeps its buttons in view when the grid scrolls sideways', async ({
    page,
  }) => {
    await page.setViewportSize({ width: 390, height: 800 })
    await stub(page)
    await page.goto('/models?tab=overrides')

    const header = page.getByRole('columnheader', { name: 'Actions' })

    await expect(header).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toBeVisible()

    await page
      .locator('.tabulator-tableholder')
      .first()
      .evaluate((holder) => {
        holder.scrollLeft = holder.scrollWidth
      })

    await expect(header).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toBeVisible()
  })

  for (const [language, title, direction] of [
    ['pl', 'Akcje', 'ltr'],
    ['ar', 'الإجراءات', 'rtl'],
  ] as const) {
    test(`titles the button column in the language of the interface and fixes it at the trailing edge in ${language}`, async ({
      page,
    }) => {
      await page.setViewportSize({ width: 390, height: 800 })
      await stub(page)
      await page.goto('/models?tab=overrides')
      await page.getByTestId('account-button').click()
      await setLanguage(page, language)
      await page.keyboard.press('Escape')

      const header = page.getByRole('columnheader', { name: title })

      await expect(header).toBeVisible()

      const gap = async (): Promise<number> => {
        const grid = await page.locator('.tabulator').first().boundingBox()
        const box = await header.boundingBox()

        return Math.abs(
          direction === 'rtl' ? box!.x - grid!.x : box!.x + box!.width - (grid!.x + grid!.width),
        )
      }

      expect(await gap()).toBeLessThan(2)

      for (const position of [1, 0.5]) {
        await page
          .locator('.tabulator-tableholder')
          .first()
          .evaluate(
            (holder, [share, rtl]) => {
              holder.scrollLeft = holder.scrollWidth * (share as number) * (rtl ? -1 : 1)
            },
            [position, direction === 'rtl'],
          )

        expect(await gap()).toBeLessThan(2)
      }
    })
  }

  test('has no page-level horizontal scroll on a phone', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 800 })
    await stub(page)
    await page.goto(`/models?tab=overrides&key=AccountId&value=ACC-1&model=${guid}`)
    await expect(page.getByTestId('beat-value:ACC-1')).toBeVisible()
    await settleAnimations(page)

    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    )

    expect(overflow).toBe(false)
  })

  for (const mode of ['light', 'dark', 'arabic'] as const) {
    test(`has no accessibility violations in ${mode}`, async ({ page }) => {
      await stub(page, { permissions: [2, 62] })
      await page.goto(`/models?tab=overrides&key=AccountId&value=ACC-1&model=${guid}`)
      await expect(page.getByTestId(`override-rules-${guid}`)).toBeVisible()
      await page.getByTestId('account-button').click()

      await modes[mode](page)

      await page.keyboard.press('Escape')
      await settleAnimations(page)

      const results = await new AxeBuilder({ page })
        .include('[data-testid="override-page"]')
        .analyze()

      expect(
        results.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90))}`),
      ).toEqual([])
    })
  }
})
