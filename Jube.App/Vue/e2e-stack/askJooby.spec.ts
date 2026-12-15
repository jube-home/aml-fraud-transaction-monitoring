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
import {expect, password, signIn, test} from './stack'

async function open(page: Page, caseKeyValue: string): Promise<void> {
  await page.goto('/cases')
  await page.getByRole('combobox', {name: 'Find a case'}).fill(caseKeyValue)
  await page.getByRole('button', {name: 'Find', exact: true}).click()
  const row = page
    .getByRole('grid', {name: 'Cases in triage order'})
    .getByRole('row')
    .filter({hasText: `· ${caseKeyValue}`})
  await row.first().getByRole('button', {name: 'Open case'}).click()
  await expect(page.getByTestId('case-key-value')).toContainText(caseKeyValue)
}

test.describe('Ask Jooby switched off', () => {
  test.beforeEach(async ({page}) => {
    await signIn(page, 'Administrator', password)
  })

  test('the platform health review carries on to a person who is told nobody checked', async ({
                                                                                                page,
                                                                                              }) => {
    test.setTimeout(240_000)
    await open(page, 'PRC-CLOSE-2')
    await page.getByTestId('case-decide-tab-process').click()
    const dialog = page.getByTestId('case-process-start-dialog')
    await dialog
      .getByTestId('case-process-choice')
      .selectOption({label: 'Platform health review'})
    await dialog.getByRole('textbox').first().fill('ops@example.org')
    await dialog.getByRole('button', {name: 'Start', exact: true}).click()
    const step = page
      .getByTestId('case-decide-next-steps')
      .getByRole('button', {name: /Next step: Review the platform summary/})
    await expect(step.first()).toBeVisible({timeout: 90_000})
    await step.first().click()
    const task = page.getByTestId('case-process-task-dialog')
    await expect(task).toContainText('What Ask Jooby found')
    await expect(task).toContainText('Ask Jooby was not available')
    await page.getByRole('radio', {name: 'Acknowledged'}).check()
    await page.getByRole('button', {name: 'Done', exact: true}).click()
    await expect(task).toBeHidden()
  })

  test('a seeded conversation reads and the former runs address lands on the conversations', async ({
                                                                                                      page,
                                                                                                    }) => {
    await page.goto('/administration/ask-jooby/conversations')
    await expect(page.getByRole('grid').first()).toContainText('Administrator')
    await page.getByRole('grid').first().getByTestId('grid-action-open').first().click()
    await expect(page.locator('deep-chat').first()).toBeVisible()
    await page.goto('/administration/ask-jooby/runs')
    await expect(page).toHaveURL(
      /\/administration\/hubs\/askJooby\?path=section:askJoobyConversations$/,
    )
    await expect(page.getByTestId('conversations-live-count')).toBeVisible()
    await expect(page.getByRole('grid').first().getByRole('row').nth(1)).toBeVisible()
  })
})
