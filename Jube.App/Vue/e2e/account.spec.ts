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

const me = {
  userName: 'alex',
  landlord: true,
  permissions: [1],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const notice = 'Jube®. © Jube Holdings Limited 2022 to present.'
const registeredNotice =
  'Jube® is a registered trade mark of Jube Holdings Limited. Cyprus No. 92682, registered 11 January 2023.'

interface Account {
  password: string
  posted: { password: string; newPassword: string }[]
}

async function stub(page: Page): Promise<Account> {
  const account: Account = { password: 'Old-secret-1', posted: [] }

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: me }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/TenantRegistry/1', (route) =>
    route.fulfill({ json: { id: 1, name: 'Acme' } }),
  )
  await page.route('**/api/Authentication/Methods', (route) =>
    route.fulfill({ json: { negotiate: false, oauth: false, passwordPublicKey: null } }),
  )
  await page.route('**/api/Authentication/WirePasswordHash', (route) =>
    route.fulfill({ json: { wirePasswordHash: false } }),
  )
  await page.route('**/api/Authentication/ChangePassword', (route) => {
    const body = route.request().postDataJSON() as { password: string; newPassword: string }

    account.posted.push(body)

    if (body.password !== account.password) return route.fulfill({ status: 401 })

    account.password = body.newPassword

    return route.fulfill({ status: 200 })
  })

  return account
}

async function change(page: Page, existing: string, next: string, repeat = next) {
  await page.getByLabel('Existing password', { exact: true }).fill(existing)
  await page.getByLabel('New password', { exact: true }).fill(next)
  await page.getByLabel('Confirm new password', { exact: true }).fill(repeat)
  await page.getByTestId('change-password-submit').click()
}

test.describe('Change password', () => {
  test('changes it once, after which only the new one is accepted', async ({ page }) => {
    const account = await stub(page)

    await page.goto('/account/password')
    await change(page, 'Old-secret-1', 'New-secret-2')
    await expect(page.getByTestId('change-password-done')).toBeVisible()
    await expect(page.getByTestId('change-password-problem')).toHaveCount(0)

    await page.reload()
    await change(page, 'Old-secret-1', 'Third-secret-3')
    await expect(page.getByTestId('change-password-problem')).toBeVisible()
    await expect(page.getByTestId('change-password-done')).toHaveCount(0)

    await change(page, 'New-secret-2', 'Third-secret-3')
    await expect(page.getByTestId('change-password-done')).toBeVisible()
    expect(account.password).toBe('Third-secret-3')
    expect(account.posted).toHaveLength(3)
  })

  test('sends nothing when the repeated password differs', async ({ page }) => {
    const account = await stub(page)

    await page.goto('/account/password')
    await change(page, 'Old-secret-1', 'New-secret-2', 'New-secret-3')

    await expect(page.getByTestId('change-password-problem')).toBeVisible()
    expect(account.posted).toEqual([])
  })
})

test.describe('Legal notice guard', () => {
  for (const [name, viewport] of [
    ['a desktop', { width: 1440, height: 900 }],
    ['a phone', { width: 375, height: 800 }],
  ] as const) {
    test(`the mark sits beside the logo on ${name} and does not push the page sideways`, async ({
      page,
    }) => {
      await page.setViewportSize(viewport)
      await stub(page)
      await page.goto('/account/password')

      const mark = page.getByRole('banner').getByTestId('legal-mark')

      await expect(mark).toBeVisible()
      await expect(mark).toBeInViewport({ ratio: 1 })
      await expect(mark).toHaveAttribute('title', registeredNotice)
      await expect(page.getByTestId('tenant-switcher')).toBeInViewport({ ratio: 1 })
      expect(
        await page.evaluate(
          () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
        ),
      ).toBeLessThanOrEqual(0)
    })
  }

  test('the full notice is on sign-in', async ({ page }) => {
    await stub(page)
    await page.goto('/')

    await expect(page.getByTestId('legal-notice')).toBeVisible()
    await expect(page.getByTestId('legal-notice')).toHaveText(notice)
  })

  test('the mark stays untranslated and visible right to left', async ({ page }) => {
    await stub(page)
    await page.goto('/account/password')
    await page.getByTestId('account-button').click()
    await setLanguage(page, 'ar')

    await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')
    await expect(page.getByTestId('legal-mark')).toBeVisible()
    await expect(page.getByTestId('legal-mark')).toHaveText('®')
  })
})
