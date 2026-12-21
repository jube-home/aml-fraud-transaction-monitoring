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

import { expect, password, signIn, stamp, test } from './stack'

test('adds, renames and deletes a parameter inline on a seeded dashboard', async ({ page }) => {
  await signIn(page, 'Administrator', password)

  const directory = await page.request.get('/api/VisualisationRegistry/GetByShowInDirectory')

  expect(directory.ok()).toBe(true)

  const entries = (await directory.json()) as { guid: string; name: string }[]
  const example = entries.find((entry) => entry.name === 'ExampleVisualisation') ?? entries[0]

  expect(example).toBeDefined()

  await page.goto(`/visualisation/${example!.guid}`)
  await page.getByTestId('dashboard-edit').click()
  await expect(page.getByTestId('dashboard-canvas-grid')).toBeVisible()

  const typed = `E4 param ${stamp}`
  const token = `E4_param_${stamp}`
  const renamed = `E4_renamed_${stamp}`

  await page.getByTestId('param-add').click()
  await page.getByTestId('param-name').fill(typed)
  await expect(page.getByTestId('param-saved-as')).toContainText(token)
  await page.getByTestId('param-save').click()
  await expect(page.getByTestId('param-editor-new')).toHaveCount(0)

  const control = (name: string) =>
    page.locator('[data-testid^="parameter-control-"]', { hasText: name })

  await expect(control(token)).toBeVisible()
  await expect(control(token).locator('[data-testid^="param-usage-"]')).toContainText('not used')

  await control(token).locator('[data-testid^="param-edit-"]').click()
  await page.getByTestId('param-name').fill(renamed)
  await page.getByTestId('param-save').click()
  await expect(control(renamed)).toBeVisible()
  await expect(control(token)).toHaveCount(0)

  await control(renamed).locator('[data-testid^="param-edit-"]').click()
  await page.getByTestId('param-delete').click()
  await page.getByTestId('param-delete-confirm').click()
  await expect(control(renamed)).toHaveCount(0)
})
