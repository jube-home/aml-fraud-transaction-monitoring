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

import { readFileSync } from 'node:fs'
import process from 'node:process'
import { expect, test, type Page } from '@playwright/test'

const walkPassword = process.env.JUBE_WALK_PASSWORD ?? ''
const walkUser = process.env.JUBE_WALK_USER ?? 'Administrator'
const packagePassword = 'live-walk-package-password'

async function signIn(page: Page): Promise<void> {
  const forced = page.getByText('Choose a new password')
  const nav = page.getByRole('navigation', { name: 'Main navigation' })

  for (const password of [walkPassword, walkUser]) {
    await page.goto('/')
    await page.getByLabel('User name').fill(walkUser)
    await page.getByLabel('Password', { exact: true }).fill(password)
    await page.getByRole('button', { name: 'Sign in' }).click()
    await expect(forced.or(nav).or(page.getByRole('alert')).first()).toBeVisible()

    if (await forced.isVisible()) {
      await page.getByLabel('New password', { exact: true }).fill(walkPassword)
      await page.getByLabel('Confirm new password').fill(walkPassword)
      await page.getByRole('button', { name: 'Change password and sign in' }).click()
    }

    if (
      await nav.waitFor({ timeout: 20000 }).then(
        () => true,
        () => false,
      )
    ) {
      return
    }
  }

  throw new Error('The walk could not sign in.')
}

test('a snapshot can be taken, compared, restored, downloaded and removed', async ({ page }) => {
  const name = `Live walk ${Date.now()}`

  await signIn(page)
  await page.goto('/administration/preservation?tab=snapshots')
  await page.getByTestId('take-name').fill(name)

  const taken = page.waitForResponse(
    (response) =>
      response.url().endsWith('/api/PreservationSnapshot') &&
      response.request().method() === 'POST',
  )

  await page.getByTestId('take-run').click()
  expect((await taken).status()).toBe(200)

  const grid = page.getByTestId('preservation-snapshots')
  const row = grid.locator('.tabulator-row').filter({ hasText: name })

  await expect(row).toContainText('Ready')
  await page.getByTestId('compare-left').selectOption('live')
  await row.getByRole('button', { name: 'Compare' }).click()
  await expect(page.getByTestId('compare-heading')).toContainText(name)
  await expect(page.getByTestId('preview-identical')).toBeVisible()

  await row.getByRole('button', { name: 'Restore' }).click()

  const restore = page.getByTestId('preservation-restore')

  await expect(restore.getByTestId('preservation-preview')).toBeVisible()
  await expect(restore.getByTestId('preview-blocker')).toHaveCount(0)
  await page.getByTestId('restore-confirm').check()
  await page.getByTestId('restore-run').click()
  await expect(page.getByText('Snapshot restored.')).toBeVisible()

  const download = page.waitForEvent('download')

  await row.getByRole('button', { name: 'Download' }).click()
  expect((await download).suggestedFilename()).toMatch(/\.json$/)

  await row.getByRole('button', { name: 'Delete' }).click()
  await page.getByTestId('snapshot-remove-confirm').click()
  await expect(row).toHaveCount(0)
})

test('a default export previews and imports back with nobody orphaned', async ({ page }) => {
  await signIn(page)
  await page.goto('/administration/preservation?tab=move')
  await page.getByTestId('export-password').fill(packagePassword)
  await expect(page.getByTestId('flag-roles-toggle')).toBeChecked()

  const download = page.waitForEvent('download')

  await page.getByTestId('download-button').click()

  const path = await (await download).path()

  await page.getByTestId('import-file').setInputFiles({
    name: 'export.jemp',
    mimeType: 'application/octet-stream',
    buffer: readFileSync(path),
  })
  await page.getByTestId('import-password').fill(packagePassword)
  await page.getByTestId('import-preview').click()

  await expect(page.getByTestId('preservation-preview')).toBeVisible()
  await expect(page.getByTestId('preview-blocker')).toHaveCount(0)
  await expect(page.getByTestId('preview-warning-NoRoles')).toHaveCount(0)
  await expect(page.getByTestId('preview-orphans')).toHaveCount(0)
  await page.getByTestId('import-confirm').check()
  await page.getByTestId('import-run').click()
  await expect(page.getByTestId('import-done')).toBeVisible()
})
