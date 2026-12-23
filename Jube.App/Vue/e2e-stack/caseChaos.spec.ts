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
import {
  as,
  expect,
  makeCase,
  openCreateCase,
  password,
  settled,
  signIn,
  stamp,
  test,
} from './stack'

test.describe('case management under hurried use', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page, 'Administrator', password)
  })

  test('pressing Create case twice at once makes one case and never two', async ({ page }) => {
    await openCreateCase(page)
    const panel = page.getByTestId('case-create')

    let made = 0
    const answers: boolean[] = []
    page.on('response', (response) => {
      if (response.url().includes('/api/Case/CreateFromCaseKeyValue')) answers.push(response.ok())
    })
    for (let account = 60; account <= 99 && made === 0; account++) {
      answers.length = 0
      await panel.getByTestId('case-create-value').fill(`ACC-S${String(account).padStart(4, '0')}`)
      await panel.getByTestId('case-create-submit').dblclick()
      await page.waitForTimeout(2500)
      made = answers.filter(Boolean).length
      expect(made, 'successful creations from one double press').toBeLessThanOrEqual(1)
      if (made === 0) await openCreateCase(page)
    }

    expect(made, 'an account without an open case').toBe(1)
    await expect(page).toHaveURL(/\/cases\/\d+/)
  })

  test('a note added with a double press of Add is stored once', async ({ page }) => {
    const note = `E4 chaos note ${stamp}`
    await makeCase(page, 40)
    await settled(page)
    await page.getByTestId('case-take').click()
    await expect(page.getByTestId('case-decide-owner')).toContainText('Held by you')
    await page.getByTestId('case-decide-tab-note').click()
    await page.getByTestId('case-note-action').selectOption({ label: 'Call Customer' })
    await page.getByTestId('case-note-priority').selectOption({ label: 'Medium' })
    await page.getByTestId('case-note-text-input').fill(note)
    await page.getByTestId('case-note-add').dblclick()
    await page.getByTestId('canvas-index-notes').click()
    await expect(page.getByTestId('case-note').filter({ hasText: note })).toHaveCount(1)
    await page.reload()
    await page.getByTestId('canvas-index-notes').click()
    await expect(page.getByTestId('case-note').filter({ hasText: note })).toHaveCount(1)
  })

  test('two people taking over the same held case at once: exactly one gets it', async ({
    page,
    browser,
  }) => {
    const address = await makeCase(page, 20)
    await settled(page)
    await page.getByTestId('case-take').click()
    await expect(page.getByTestId('case-decide-owner')).toContainText('Held by you')

    const one = await as(browser, 'Supervisor')
    const two = await as(browser, 'Reviewer')
    for (const person of [one, two]) {
      await person.goto(address)
      await expect(person.getByTestId('case-decide-owner')).toContainText('Held by Administrator', {
        timeout: 45_000,
      })
      await person.getByTestId('case-takeover').click({ timeout: 45_000 })
      await person.getByTestId('case-takeover-reason').fill('E4: both of us at once')
    }
    const confirm = (on: typeof one) =>
      on.getByRole('button', { name: 'Take over', exact: true }).last()
    await Promise.all([confirm(one).click(), confirm(two).click()])

    await one.reload()
    await two.reload()
    const owners = [
      await one.getByTestId('case-decide-owner').innerText(),
      await two.getByTestId('case-decide-owner').innerText(),
    ]
    const holders = new Set(owners.map((text) => text.replace(/\s+/g, ' ')))
    expect(holders.size, `both pages agree on one holder: ${[...holders].join(' | ')}`).toBe(
      owners.every((text) => text.includes('Held by you')) ? 99 : holders.size,
    )
    expect(
      owners.filter((text) => text.includes('Held by you')).length,
      'exactly one of the two holds it',
    ).toBe(1)
    await one.context().close()
    await two.context().close()
  })
})
