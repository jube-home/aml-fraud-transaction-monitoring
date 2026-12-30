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
import { expect, password, signIn, stamp, test } from './stack'

async function change(page: Page, existing: string, next: string): Promise<void> {
  await page.getByTestId('account-button').click()
  await page.getByTestId('account-change-password').click()
  await page.getByLabel('Existing password', { exact: true }).fill(existing)
  await page.getByLabel('New password', { exact: true }).fill(next)
  await page.getByLabel('Confirm new password', { exact: true }).fill(next)
  await page.getByTestId('change-password-submit').click()
}

test('a user changes their password from the account menu and signs in with the new one', async ({
  page,
}) => {
  const next = `E4-Next-${[...stamp].join('.')}!aB9`
  await signIn(page, 'Analyst', password)
  await change(page, 'wrong-password', next)
  await expect(page.getByTestId('change-password-problem')).toBeVisible()

  await page.goto('/cases')
  await change(page, password, next)
  await expect(page.getByTestId('change-password-done')).toBeVisible()
  await signIn(page, 'Analyst', next)

  await change(page, next, password)
  await expect(
    page.getByTestId('change-password-done').or(page.getByTestId('change-password-problem')),
  ).toBeVisible()
})
