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

import type { Page } from '@playwright/test'
import { expect, test as setup } from '@playwright/test'
import { password, signIn } from './stack'

async function attempt(page: Page, user: string, secret: string): Promise<'in' | 'change' | 'no'> {
  await page.context().clearCookies()
  await page.goto('/')
  await page.getByLabel('User name').fill(user)
  await page.getByLabel('Password', { exact: true }).fill(secret)
  await page.getByRole('button', { name: 'Sign in' }).click()
  const inside = page.getByTestId('account-button')
  const change = page.getByText('Choose a new password')
  await expect(inside.or(change).or(page.getByRole('alert')).first()).toBeVisible({
    timeout: 30_000,
  })

  if (await change.isVisible()) return 'change'

  return (await inside.isVisible()) ? 'in' : 'no'
}

async function choosePassword(page: Page): Promise<void> {
  await page.getByLabel('New password', { exact: true }).fill(password)
  await page.getByLabel('Confirm new password').fill(password)
  await page.getByRole('button', { name: 'Change password and sign in' }).click()
  await expect(page.getByTestId('account-button')).toBeVisible({ timeout: 30_000 })
}

setup('Administrator can sign in, changing the seeded password at first use', async ({ page }) => {
  if ((await attempt(page, 'Administrator', password)) === 'in') return

  expect(await attempt(page, 'Administrator', 'Administrator')).toBe('change')
  await choosePassword(page)
})

for (const [user, id] of [
  ['Reviewer', 2],
  ['Supervisor', 3],
  ['Analyst', 4],
] as const) {
  setup(`${user} is given a temporary password and chooses one`, async ({ page }) => {
    if ((await attempt(page, user, password)) === 'in') return

    await signIn(page, 'Administrator')
    await page.goto(`/administration/security?path=users:${id}`)
    await page.getByTestId('hub-access-password').click()
    await page.getByTestId('temporary-password-issue').click()
    const issued = await page.getByTestId('temporary-password-value').inputValue()
    expect(await attempt(page, user, issued.trim())).toBe('change')
    await choosePassword(page)
  })
}
