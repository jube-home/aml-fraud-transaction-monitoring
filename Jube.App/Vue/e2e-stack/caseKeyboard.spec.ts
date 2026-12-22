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

import { expect, makeCase, password, settled, signIn, stamp, test } from './stack'

test.describe('working a case from the keyboard', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page, 'Administrator', password)
  })

  test('a note, research and a status are each stored once from their keys, and Control and Enter sends the close for review once', async ({
    page,
  }) => {
    test.setTimeout(240_000)

    const note = `Keyboard note ${stamp}`
    const topic = `Keyboard research ${stamp}`

    await makeCase(page, 70)
    await settled(page)
    await expect(page.getByTestId('case-take')).toBeVisible()
    await page.keyboard.press('t')
    await expect(page.getByTestId('case-decide-owner')).toContainText('Held by you')

    await expect(async () => {
      if ((await page.locator('dialog[open]').count()) === 0) await page.keyboard.press('n')
      await expect(page.getByTestId('case-note-dialog')).toHaveJSProperty('open', true, {
        timeout: 2000,
      })
    }).toPass({ timeout: 20_000 })
    await page.getByTestId('case-note-action').selectOption({ label: 'Call Customer' })
    await page.getByTestId('case-note-text-input').fill(note)
    await page.keyboard.press('Control+Enter')
    await page.keyboard.press('Control+Enter')
    await expect(page.locator('dialog[open]')).toHaveCount(0)

    await page.keyboard.press('r')
    await page.getByTestId('case-research-findings').fill('Nothing adverse')
    await page.getByTestId('case-research-topic').fill(topic)
    await page.getByTestId('case-research-topic').press('Enter')
    await expect(page.locator('dialog[open]')).toHaveCount(0)

    await page.keyboard.press('s')

    const status = page.getByTestId('case-status-dialog')

    await status.getByRole('radio', { name: 'First Line Review' }).check()
    await page.keyboard.press('Control+Enter')
    await expect(status).toHaveJSProperty('open', false)

    await page.reload()
    await settled(page)
    await expect(page.getByTestId('case-decide-tab-status')).toContainText('First Line Review')
    await page.getByTestId('canvas-index-notes').click()
    await expect(page.getByTestId('case-note').filter({ hasText: note })).toHaveCount(1)
    await expect(page.getByTestId('case-research').filter({ hasText: topic })).toHaveCount(1)

    await page.keyboard.press('c')

    const items = page.getByTestId('checklist-items').getByRole('checkbox')

    await expect(items.first()).toBeVisible()
    for (let index = 0; index < (await items.count()); index++) {
      await expect(items.nth(index)).toBeEnabled()
      if (!(await items.nth(index).isChecked())) await items.nth(index).click()
      await expect(items.nth(index)).toBeChecked()
    }
    await page.getByTestId('checklist-done').click()
    await expect(page.locator('dialog[open]')).toHaveCount(0)

    const closes: string[] = []

    page.on('request', (request) => {
      if (request.method() === 'PUT' && new URL(request.url()).pathname === '/api/Case')
        closes.push(request.url())
    })
    await page.keyboard.press('x')

    const close = page.getByTestId('case-close-dialog')

    await expect(close).toHaveJSProperty('open', true)
    await close.getByTestId('case-close-reason-select').selectOption({ index: 1 })
    await page.keyboard.press('Control+Enter')
    await page.keyboard.press('Control+Enter')
    await expect(close).toHaveJSProperty('open', false)
    await expect(page.getByTestId('case-decide')).toContainText('waiting for review')
    expect(closes).toHaveLength(1)
    await page.reload()
    await settled(page)
    await expect(page.getByTestId('case-decide')).toContainText('waiting for review')
  })
})
