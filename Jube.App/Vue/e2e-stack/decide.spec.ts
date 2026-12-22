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
import { as, expect, password, signIn, stamp, test } from './stack'

async function open(page: Page, caseKeyValue: string): Promise<void> {
  await page.goto('/cases')
  await page.getByRole('combobox', { name: 'Find a case' }).fill(caseKeyValue)
  await page.getByRole('button', { name: 'Find', exact: true }).click()
  const row = page.getByRole('row').filter({ hasText: `· ${caseKeyValue}` })
  await row.first().getByRole('button', { name: 'Open case' }).click()
  await expect(page.getByTestId('case-key-value')).toContainText(caseKeyValue)
}

async function tickChecklist(page: Page): Promise<void> {
  await page.getByTestId('case-decide-tab-checklist').click()
  const items = page.getByTestId('checklist-items').getByRole('checkbox')
  await expect(items.first()).toBeVisible()
  for (let index = 0; index < (await items.count()); index++) {
    await expect(items.nth(index)).toBeEnabled()
    if (!(await items.nth(index).isChecked())) await items.nth(index).click()
    await expect(items.nth(index)).toBeChecked()
  }
  await page.getByTestId('checklist-done').click()
}

test('the Decide worked example, from open to next case, on ACC-778', async ({ page, browser }) => {
  test.setTimeout(240_000)
  const note = `E4 note ${stamp}: the customer confirmed the payments.`
  const topic = `E4 research ${stamp}`

  await signIn(page, 'Administrator', password)
  await open(page, 'ACC-778')
  const address = page.url()
  const held = page.getByTestId('case-release')
  await expect(held.or(page.getByTestId('case-take'))).toBeVisible()
  if (await held.isVisible()) await held.click()
  await expect(page.getByTestId('case-decide-owner')).toContainText('Not held')

  await page.getByTestId('case-take').click()
  await expect(page.getByTestId('case-decide-owner')).toContainText('Held by you')
  await expect(page.getByTestId('case-decide-next-steps')).toBeVisible()
  await expect(page.getByTestId('case-next')).toBeDisabled()

  await page.getByTestId('case-decide-tab-note').click()
  await page.getByTestId('case-note-action').selectOption({ label: 'Call Customer' })
  await page.getByTestId('case-note-priority').selectOption({ label: 'Medium' })
  await page.getByTestId('case-note-text-input').fill(note)
  await page
    .getByRole('dialog')
    .locator('input[type="file"]')
    .setInputFiles({ name: 'call.txt', mimeType: 'text/plain', buffer: Buffer.from('call log') })
  await page.getByTestId('case-note-add').click()
  await page.getByTestId('canvas-index-notes').click()
  const added = page.getByTestId('case-note').filter({ hasText: note })
  await expect(added).toBeVisible()
  await added.getByTestId('case-note-file-view').click()
  await expect(page.getByTestId('case-file-preview')).toContainText('call log')
  await page.keyboard.press('Escape')

  await page.getByTestId('case-decide-tab-research').click()
  await page.getByTestId('case-research-topic').fill(topic)
  await page.getByTestId('case-research-findings').fill('Registered to a holding company.')
  await page.getByTestId('case-research-source-title').first().fill('Registry entry')
  await page.getByTestId('case-research-source-url').first().fill('https://example.org/registry')
  await page.getByTestId('case-research-source-add').click()
  await page.getByTestId('case-research-source-title').nth(1).fill('Press article')
  await page.getByTestId('case-research-source-url').nth(1).fill('https://example.org/press')
  await page.getByTestId('case-research-add').click()
  const research = page.getByTestId('case-research').filter({ hasText: topic })
  await expect(research).toBeVisible()
  await expect(research.getByTestId('case-research-source-row')).toHaveCount(2)

  await page.getByTestId('case-decide-tab-note').click()
  await page.getByRole('tab', { name: 'Your findings' }).click()
  const finding = page.getByTestId('case-decide-finding').filter({ hasText: note })
  const toggle = finding.getByTestId('case-note-finding-toggle')
  await toggle.click()
  await expect(toggle).not.toHaveText('Mark as finding')
  await page.keyboard.press('Escape')
  await expect(toggle).toBeHidden()

  await page.getByTestId('case-decide-tab-process').click()
  const start = page.getByTestId('case-process-start-dialog')
  await start.getByTestId('case-process-choice').selectOption({ label: 'Request information' })
  await start.getByTestId('case-process-start-button').click()
  await expect(page.getByTestId('canvas-notes')).toBeVisible()
  await expect(page.getByText('Request information').first()).toBeVisible()

  await page.getByTestId('case-decide-tab-overrides').click()
  await page.getByRole('button', { name: 'New request' }).click()
  await page.getByTestId('suppress-key-AccountId').check()
  await page.getByTestId('suppress-next').click()
  await page
    .getByRole('checkbox', { name: /Override: .*Detailed Account Financial Transactions.?$/ })
    .first()
    .check()
  await page.getByTestId('suppress-next').click()
  await page.getByTestId('suppress-request').click()
  await expect(page.getByRole('dialog')).toContainText('Awaiting approval')
  await page.keyboard.press('Escape')

  const second = await as(browser, 'Reviewer')
  await second.goto(address)
  await second.getByTestId('case-decide-tab-note').click()
  await second.getByTestId('case-note-action').selectOption({ label: 'General Action' })
  await second.getByTestId('case-note-text-input').fill(`E4 second note ${stamp}: reviewed.`)
  await second.getByTestId('case-note-add').click()
  await expect(second.getByTestId('case-note-add')).toBeHidden()
  await second.getByTestId('case-decide-tab-overrides').click()
  const requests = second.getByRole('dialog')
  await expect(requests.getByTestId(/^overrides-row-/).first()).toContainText('Awaiting approval')
  await second.keyboard.press('Escape')

  await second.goto('/models')
  const waiting = second.getByTestId('models-waiting')
  const requested = waiting.getByRole('row').filter({ hasText: 'ACC-778' })
  await requested.first().getByTestId('grid-expand').click()
  await second.locator('[data-testid^="waiting-approve-"]').first().click()
  await expect(requested).toHaveCount(0)

  await second.goto(address)
  await second.getByTestId('case-decide-tab-overrides').click()
  await expect(requests.getByTestId(/^overrides-row-/).first()).toContainText('Approved')
  await second.context().close()

  await page.getByTestId('case-decide-tab-diary').click()
  await page.getByTestId('diary-next').click()
  await page.getByTestId('cases-diary-type').selectOption({ label: 'Review' })
  const due = page.getByTestId('cases-diary-due')
  await due.fill('2027-01-15T09:00')
  await page.getByTestId('diary-next').click()
  await page.getByTestId('diary-apply').click()
  await expect(page.getByTestId('diary-apply')).toBeHidden()

  const steps = page
    .getByTestId('case-decide-next-steps')
    .getByRole('button', { name: /^Next step/ })
  await expect(steps.first()).toBeVisible()
  for (let open = await steps.count(); open > 0; open--) {
    await steps.first().click()
    await page.getByTestId('task-complete').click()
    await expect(steps).toHaveCount(open - 1)
  }

  const take = page.getByTestId('case-take')
  await expect(take.or(page.getByTestId('case-release'))).toBeVisible()
  if (await take.isVisible()) await take.click()
  await expect(page.getByTestId('case-decide-owner')).toContainText('Held by you')

  await tickChecklist(page)

  if (!(await page.getByTestId('case-status').innerText()).includes('First Line Review')) {
    await page.getByTestId('case-decide-tab-status').click()
    await page.getByRole('radio', { name: 'First Line Review' }).check()
    await page.getByRole('button', { name: 'Save changes' }).click()
  }
  await expect(page.getByTestId('case-status')).toContainText('First Line Review')

  await tickChecklist(page)

  await page.getByTestId('case-close').click()
  await page.getByTestId('case-close-reason-select').selectOption({ index: 1 })
  await page.getByTestId('case-close-confirm').click()
  await expect(page.getByTestId('case-decide')).toContainText('waiting for review')

  const approver = await as(browser, 'Reviewer')
  await approver.goto(address)
  await approver
    .getByTestId('case-decide-next-steps')
    .getByRole('button', { name: /^Next step/ })
    .first()
    .click()
  await approver.getByRole('button', { name: 'Approve', exact: true }).click()
  await expect(approver.getByTestId('case-reopen')).toBeVisible({ timeout: 45_000 })
  await approver.context().close()

  await expect(page.getByTestId('case-reopen')).toBeVisible({ timeout: 45_000 })

  await expect(page.getByTestId('case-next')).toBeEnabled()
  await page.getByTestId('case-next').click()
  await expect(page).not.toHaveURL(address)
  await expect(page.getByTestId('case-decide-owner')).toContainText('Held by you')
  await page.getByTestId('case-release').click()

  await page.goto(address)
  await page.getByTestId('canvas-index-events').click()
  await expect(page.getByTestId('canvas-events')).toContainText('Closed')
  await expect(page.getByTestId('case-reopen')).toBeVisible()
})
