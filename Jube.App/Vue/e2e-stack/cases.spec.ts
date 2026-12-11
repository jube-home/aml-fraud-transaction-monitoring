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

import { as, expect, password, signIn, stamp, test } from './stack'

test.describe('cases', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page, 'Administrator', password)
  })

  test('a case is created by hand against an archived transaction', async ({ page }) => {
    await page.goto('/cases')
    await page.getByRole('button', { name: 'Create case' }).click()
    const panel = page.getByTestId('case-create')
    await panel.getByTestId('case-create-key').selectOption('AccountId')
    await panel.getByTestId('case-create-value').fill(`NOBODY-${stamp}`)
    await panel.getByTestId('case-create-submit').click()
    await expect(panel.getByTestId('case-create-error')).toBeVisible()

    let created = false
    for (let account = 1; account <= 40 && !created; account++) {
      await panel
        .getByTestId('case-create-value')
        .fill(`ACC-S00${String(account).padStart(2, '0')}`)
      const answered = page.waitForResponse('**/api/Case/CreateFromCaseKeyValue')
      await panel.getByTestId('case-create-submit').click()
      created = (await answered).ok()
    }

    expect(created, 'an archived account without an open case').toBe(true)
    await expect(page).toHaveURL(/\/cases\/\d+/)
    await expect(page.getByTestId('case-key-value')).toContainText('ACC-S00')
    await expect(page.getByTestId('case-status')).toBeVisible()
    await page.getByTestId('case-close').click()
    await page.getByTestId('case-close-cancel').click()
  })

  test('the find box narrows by key, by payload field, and ignores hostile text', async ({
    page,
  }) => {
    await page.goto('/cases')
    const find = page.getByRole('combobox', { name: 'Find a case' })
    const go = page.getByRole('button', { name: 'Find', exact: true })
    const rows = page
      .getByRole('grid', { name: 'Cases in triage order' })
      .getByRole('row')
      .filter({ hasText: 'C-' })

    await find.fill('SMK-RK')
    await go.click()
    await expect(rows.first()).toContainText('SMK-RK')
    for (const text of await rows.allInnerTexts()) expect(text).toContain('SMK-RK')

    await find.fill('\'; drop table "Case"; --')
    await go.click()
    await expect(rows).toHaveCount(0)

    await find.fill('')
    await go.click()
    await expect(rows.first()).toBeVisible()
  })

  test('a second person takes over a held case only with a reason', async ({ page, browser }) => {
    await page.goto('/cases')
    await page.getByRole('button', { name: /^Free to take/ }).click()
    await page.getByRole('button', { name: 'Open case' }).first().click()
    await page.getByTestId('case-take').click()
    await expect(page.getByTestId('case-decide-owner')).toContainText('Held by you')
    const address = page.url()

    const second = await as(browser, 'Supervisor')
    await second.goto(address)
    await expect(second.getByTestId('case-decide-owner')).toContainText('Held by Administrator')
    await second.getByTestId('case-takeover').click()
    const dialog = second.getByTestId('case-takeover-dialog')
    const confirm = second.getByRole('button', { name: 'Take over', exact: true }).last()
    await expect(dialog).toBeVisible()
    await expect(confirm).toBeDisabled()
    await second.getByTestId('case-takeover-reason').fill('E4: covering for leave')
    await confirm.click()
    await expect(second.getByTestId('case-decide-owner')).toContainText('Held by you')
    await expect(page.getByTestId('case-decide-owner')).toContainText('Held by Supervisor')
    await second.getByTestId('case-release').click()
    await second.context().close()
  })
})
