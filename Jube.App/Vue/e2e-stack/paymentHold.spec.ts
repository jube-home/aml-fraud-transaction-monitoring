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
import { as, demoModelGuid, expect, password, signIn, stamp, test } from './stack'

test('a payment held at invoke is released with a second approver', async ({
  page,
  browser,
  request,
  baseURL,
}) => {
  test.setTimeout(180_000)
  const entry = `E4-HOLD-${stamp}`
  await signIn(page, 'Administrator', password)

  await page.goto('/administration/security?path=users:1,~apiKeys')
  await page.getByTestId('api-key-generate').click()
  await page.getByTestId('api-key-name').fill(`E4 invoke ${stamp}`)
  await page.getByTestId('api-key-submit').click()
  const apiKey = await page.getByTestId('api-key-value').inputValue()
  await page.getByTestId('api-key-done').click()

  expect(apiKey.length).toBeGreaterThan(20)
  const invoke = () =>
    request.post(`${baseURL}/api/invoke/EntityAnalysisModel/${demoModelGuid}`, {
      headers: { 'X-API-KEY': apiKey },
      data: {
        AccountId: entry,
        TxnId: entry,
        TxnDateTime: new Date().toISOString(),
        ChannelId: 'HoldMock',
        AmountEUR: '100.00',
        CurrencyAmount: '100.00',
      },
    })
  let invoked = await invoke()
  await expect
    .poll(async () => (invoked.status() === 403 ? (invoked = await invoke()) : invoked).status(), {
      timeout: 45_000,
      intervals: [2000],
    })
    .toBe(200)
  expect(await invoked.text()).toMatch(/hold/i)

  const held = async (): Promise<void> => {
    await page.goto('/models?path=EntityAnalysisModel:1,~holds')
    await expect(page.getByTestId('held-payments')).toBeVisible()
  }
  const rowOf = (on: Page) =>
    on
      .getByRole('grid', { name: /Held payments/i })
      .getByRole('row')
      .filter({ hasText: entry })
      .first()
  const open = async (on: Page): Promise<void> => {
    await expect(async () => {
      await on.goto('/models?path=EntityAnalysisModel:1,~holds')
      await expect(rowOf(on)).toBeVisible({ timeout: 3000 })
    }).toPass({ timeout: 60_000 })
    await rowOf(on).getByTestId('grid-expand').click()
  }
  await open(page)

  await page.getByTestId('held-payment-release').click()
  await page.getByTestId('held-payment-reason').fill('E4: checked with the customer')
  await page.getByTestId('held-payment-confirm').click()
  const asked = page.getByTestId('confirm-host-confirm')
  if (await asked.isVisible()) await asked.click()
  await expect(page.getByTestId('held-payment-request-status')).toContainText('Awaiting approval')

  const second = await as(browser, 'Reviewer')
  await open(second)
  const approved = second.waitForResponse('**/api/PaymentHold/Approve')
  await second.getByTestId('held-payment-approve').click()
  expect((await approved).status()).toBe(200)

  await expect(async () => {
    await second.goto('/models?path=EntityAnalysisModel:1,~holds')
    await second.getByTestId('held-payments-state').selectOption({ label: 'Released' })
    await expect(rowOf(second)).toContainText('Released', { timeout: 3000 })
  }).toPass({ timeout: 60_000 })
  await rowOf(second).getByTestId('grid-expand').click()
  await expect(second.getByTestId('held-payment-decision')).toContainText('Reviewer')
  await second.context().close()
})
