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

async function openDefinitions(page: Page): Promise<void> {
  await page.goto('/administration/processes')
  await page.getByRole('button', { name: /^Process definitions/ }).click()
}

test.describe('processes', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page, 'Administrator', password)
  })

  test('the library, instances, status, map, calendar and tasks pages open', async ({ page }) => {
    await openDefinitions(page)
    await expect(page.getByRole('grid', { name: 'Process definitions' })).toContainText(
      'Review and decide',
    )
    await page.goto('/administration/processes/instances')
    await expect(page.getByRole('heading', { name: 'Process instances' }).first()).toBeVisible()
    await page.getByRole('row').nth(1).getByRole('button').first().click()
    await expect(page.locator('svg').first()).toBeVisible()
    await page.goto('/administration/processes/status')
    await expect(page.getByText('Decisions waiting').first()).toBeVisible()
    await page.goto('/administration/processes/map')
    await expect(page.getByText('Review and decide').first()).toBeAttached()
    await page.goto('/administration/working-hours')
    await expect(page.getByRole('heading', { name: /Working hours/ }).first()).toBeVisible()
    await page.goto('/tasks')
    await expect(page.getByRole('heading', { name: 'Tasks without a case' }).first()).toBeVisible()
  })

  test('a stored process is tried with the firewall on and the zoom buttons work', async ({
    page,
  }) => {
    await page.goto('/administration/processes?path=definition:1')
    await expect(page.getByTestId('editor-canvas')).toContainText('Review the request')
    await page.getByTestId('editor-zoom-in').click()
    await page.getByTestId('editor-zoom-out').click()
    await page.getByTestId('editor-zoom-fit').click()
    await page.getByTestId('editor-try-it-open').click()
    const answered = page.waitForResponse((response) => /DryRun/i.test(response.url()))
    await page.getByTestId('try-dry-run').click()
    expect((await answered).status()).toBe(200)
    await expect(page.getByTestId('editor-try-it')).toContainText('Review the request')
  })

  async function walkNew(page: Page, startFrom: string | null, key: string): Promise<number> {
    await openDefinitions(page)
    await page.getByTestId('process-new').click()
    if (startFrom !== null)
      await page.getByTestId('editor-start-from').selectOption({ label: startFrom })
    await page.getByTestId('editor-name').fill(key)
    await page.getByTestId('editor-name').press('Tab')
    await expect(page.getByTestId('editor-key')).toHaveValue(key)
    const uploaded = page.waitForResponse(
      (response) =>
        response.url().includes('/api/ProcessDefinition/Upload') &&
        response.request().method() === 'POST',
    )
    await page.getByTestId('editor-save').click()

    return (await uploaded).status()
  }

  test.fixme('a new blank process is saved as a draft and walked', async ({ page }) => {
    const key = `e4-plain-${stamp}`
    expect(await walkNew(page, null, key)).toBe(200)
    await openDefinitions(page)
    await page.getByRole('searchbox', { name: 'Search records' }).fill(key)
    await expect(page.getByRole('grid', { name: 'Process definitions' })).toContainText(key)
  })

  test.fixme('a process started from the library is saved: the firewall refuses its delimiters', async ({
    page,
  }) => {
    expect(await walkNew(page, 'Review and decide', `e4-condition-${stamp}`)).toBe(200)
  })
})
