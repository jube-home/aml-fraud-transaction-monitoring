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

import type {Page} from '@playwright/test'
import {expect, password, settled, signIn, stamp, test} from './stack'

const packagePassword = 'E4-package-password-123'

async function switchTo(page: Page, tenant: string): Promise<void> {
  await page.goto('/models')
  await settled(page)
  await page.getByTestId('tenant-switcher').click()
  await page.getByTestId('tenant-search').fill(tenant)
  await page.getByRole('button', {name: tenant, exact: true}).last().click()
  await expect(page.getByRole('button', {name: `Tenant: ${tenant}`})).toBeVisible()
}

test('a package exported from one tenant imports into another, and a snapshot is taken', async ({
                                                                                                  page,
                                                                                                }, info) => {
  test.setTimeout(420_000)
  const tenant = `E4 Tenant ${stamp}`
  await signIn(page, 'Administrator', password)

  await page.goto('/administration/preservation?tab=move')
  await page.getByTestId('export-password').fill(packagePassword)
  const downloading = page.waitForEvent('download', {timeout: 240_000})
  await page.getByTestId('download-button').click()
  const file = info.outputPath('export.jemp')
  await (await downloading).saveAs(file)

  await page.goto('/administration/tenants')
  await page.getByTestId('crud-new').click()
  await page.getByTestId('field-name').fill(tenant)
  await page.getByTestId('field-active').check()
  const created = page.waitForResponse(
    (response) =>
      response.url().includes('/api/TenantRegistry') && response.request().method() === 'POST',
  )
  await page.getByTestId('crud-save').click()
  expect((await created).ok()).toBe(true)
  await expect(page.getByTestId('field-name')).toHaveValue(tenant)

  await switchTo(page, tenant)
  await page.goto('/administration/preservation?tab=move')
  await page.getByTestId('import-file').setInputFiles(file)
  await page.getByTestId('import-password').fill(packagePassword)
  await page.getByTestId('import-preview').click()
  await expect(page.getByTestId('preview-added')).toBeVisible({timeout: 240_000})
  await page.getByTestId('import-confirm').check()
  await page.getByTestId('import-run').click()
  await expect(page.getByTestId('import-done')).toBeVisible({timeout: 300_000})

  await page.goto('/models')
  await expect(page.getByRole('grid', {name: 'Models'})).toContainText(
    'Detailed Account Financial Transactions',
  )

  await page.goto('/administration/preservation?tab=snapshots')
  await page.getByTestId('take-name').fill(`E4 snapshot ${stamp}`)
  await page.getByTestId('take-run').click()
  const row = page.getByRole('row').filter({hasText: `E4 snapshot ${stamp}`})
  await expect(row.getByTestId('grid-action-compare')).toBeEnabled({timeout: 240_000})
  await expect(row).not.toContainText('Failed')
  await row.getByTestId('grid-action-compare').click()
  const run = page.getByTestId('compare-run')
  if (await run.isEnabled()) await run.click()
  await expect(page.getByTestId('preservation-compare')).toContainText(
    /no differences|identical|same|Added|Changed/i,
  )

  await switchTo(page, 'Administrator')
})
