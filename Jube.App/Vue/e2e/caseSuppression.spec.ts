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

import AxeBuilder from '@axe-core/playwright'
import { expect, type Page } from '@playwright/test'
import { test } from './fixtures'
import { setTheme } from './support'
import { noMarks, counts, suppression, stub } from './caseSuppressionStub'

test.describe('case suppression', () => {
  test('shows the Overrides tile only with the Override permission', async ({ page }) => {
    await stub(page, { permissions: [1], items: [] })
    await page.goto('/cases/9041')
    await expect(page.getByTestId('case-decide-tab-research')).toBeVisible()
    await expect(page.getByTestId('case-decide-tab-overrides')).toHaveCount(0)

    await stub(page, { permissions: [1, 2, 70], items: [] })
    await page.reload()
    await expect(page.getByTestId('case-decide-tab-overrides')).toBeVisible()
  })

  test('walks the transaction path to a request with a drafted reason and a required expiry', async ({
    page,
  }) => {
    const { requests } = await stub(page, { items: [] })

    await page.goto('/cases/9041')
    await page.getByTestId('case-decide-tab-overrides').click()

    const dialog = page.getByTestId('case-overrides-dialog')

    await expect(page.getByTestId('overrides-empty')).toBeVisible()
    await page.getByTestId('overrides-new').click()

    await expect(dialog).toBeVisible()
    await expect(page.getByTestId('suppress-key-disabled-AccountId')).toBeVisible()
    await expect(page.getByTestId('suppress-key-AccountId')).toBeDisabled()
    await page.getByTestId('suppress-key-IpAddress').check()
    await page.getByTestId('suppress-next').click()

    await expect(page.getByTestId('suppress-values')).toBeVisible()
    await expect(page.getByTestId('suppress-values')).toContainText('10.0.0.1')
    await expect(page.getByTestId('suppress-values')).toContainText('192.0.2.9')
    await page
      .getByTestId('suppress-values')
      .getByRole('button', { name: 'Review' })
      .first()
      .click()

    await expect(page.getByTestId('suppress-evidence')).toBeVisible()
    await expect(page.getByTestId('suppress-context')).toContainText('10.0.0.1')
    await expect(page.getByTestId('suppress-evidence-count')).toContainText('2 of 2')
    await page.getByTestId('suppress-show-evidence').click()
    await page.getByTestId('suppress-next').click()

    await expect(page.getByTestId('override-manager')).toBeVisible()
  })

  test('the case key path skips the value picker', async ({ page }) => {
    await stub(page, { items: [] })
    await page.route(/\/api\/CaseSuppressionCandidates\/Keys/, (route) =>
      route.fulfill({
        json: [{ name: 'AccountId', isCaseKey: true, enabled: true, reason: null }],
      }),
    )
    await page.goto('/cases/9041')
    await page.getByTestId('case-decide-tab-overrides').click()
    await page.getByTestId('overrides-new').click()
    await page.getByTestId('suppress-key-AccountId').check()
    await page.getByTestId('suppress-next').click()
    await expect(page.getByTestId('suppress-values')).toHaveCount(0)
    await expect(page.getByTestId('override-manager')).toBeVisible()
  })

  test('an approver reviews counts then and now, what will change, and approves', async ({
    page,
  }) => {
    const { decisions } = await stub(page)

    await page.goto('/cases/9041')
    await page.getByTestId('case-decide-tab-overrides').click()

    await expect(page.getByTestId('case-overrides-dialog')).toBeVisible()
    await expect(page.getByTestId('overrides-row-5')).toHaveAttribute('aria-expanded', 'true')
    await expect(page.getByTestId('suppression-approval-then')).toContainText('14 transactions')
    await expect(page.getByTestId('suppression-approval-now')).toContainText('15 transactions')
    await expect
      .poll(async () => noMarks(await page.getByTestId('suppression-approval-changes').innerText()))
      .toContain('Suppress Retail / Velocity 9d for IpAddress 10.0.0.1')
    await expect(page.getByTestId('suppression-approval-reason')).toContainText(
      'A shared office address',
    )

    await page.getByTestId('suppression-note-5').fill('Looks right')
    await page.getByTestId('suppression-approve-5').click()

    await expect.poll(() => decisions.length).toBe(1)
    expect(decisions[0]).toEqual({
      path: 'Approve',
      body: { id: 5, note: 'Looks right', expiryDate: expect.any(String) },
    })
  })

  test('the maker cannot approve their own request but can retract it', async ({ page }) => {
    await stub(page, { items: [suppression({ canDecide: false, canRetract: true })] })

    await page.goto('/cases/9041')
    await page.getByTestId('case-decide-tab-overrides').click()

    const panel = page.getByTestId('approval-panel')

    await expect(panel.getByTestId('grid-action-retract')).toBeVisible()
    await expect(page.getByTestId('suppression-approve-5')).toHaveCount(0)
    await expect(page.getByTestId('suppression-reject-5')).toHaveCount(0)
    await expect(page.getByTestId('suppression-note-5')).toHaveCount(0)
  })

  test('an approver rejects with a note from the decision card', async ({ page }) => {
    const { decisions } = await stub(page)

    await page.goto('/cases/9041')
    await page.getByTestId('case-decide-tab-overrides').click()
    await page.getByTestId('suppression-note-5').fill('Not enough evidence')
    await page.getByTestId('suppression-reject-5').click()

    await expect.poll(() => decisions.length).toBe(1)
    expect(decisions[0]).toEqual({
      path: 'Reject',
      body: { id: 5, note: 'Not enough evidence', expiryDate: expect.any(String) },
    })
  })

  test('opens the approval straight from the Cases page panel', async ({ page }) => {
    await stub(page)

    await page.goto('/cases')
    await expect(page.getByTestId('cases-approvals')).toBeVisible()
    await expect(page.getByTestId('cases-approvals')).toContainText('IpAddress = 10.0.0.1')
    await page.getByTestId('cases-approvals').getByRole('button', { name: 'Review' }).click()
    await expect(page).toHaveURL(/\/cases\/9041(\?section=\w+)?$/)
    await expect(page.getByTestId('case-overrides-dialog')).toBeVisible()
    await expect(page.getByTestId('suppression-approval-key')).toContainText('10.0.0.1')
  })

  test('hides the Approvals panel without the approval permission', async ({ page }) => {
    await stub(page, { permissions: [1, 2] })
    await page.goto('/cases')
    await expect(page.getByTestId('cases-page')).toBeVisible()
    await expect(page.getByTestId('cases-approvals')).toHaveCount(0)
  })

  test('the canvas band lists what was set from this case and what is already in force', async ({
    page,
  }) => {
    await stub(page, { items: [suppression({ stateId: 2, standingId: 2, canDecide: false })] })

    await page.goto('/cases/9041?section=journal')
    await expect(page.getByTestId('case-suppressions')).toBeVisible()
    await expect
      .poll(async () => noMarks(await page.getByTestId('suppression-card').innerText()))
      .toContain('IpAddress = 10.0.0.1')
    await expect(page.getByTestId('suppression-standing-approved')).toBeVisible()
    await expect(page.getByTestId('suppression-in-force')).toContainText('192.0.2.9')
    await expect(
      page
        .getByTestId('case-suppressions')
        .getByRole('button', { name: /approve|reject|retract|resubmit/i }),
    ).toHaveCount(0)
  })

  test('the canvas band shows two zero counts and no lists when nothing is set', async ({
    page,
  }) => {
    await stub(page, { items: [] })
    await page.route(/\/api\/CaseSuppressionCandidates\/InForce/, (route) =>
      route.fulfill({ json: [] }),
    )

    await page.goto('/cases/9041?section=journal')

    await expect(page.getByTestId('suppression-own-count')).toHaveText('0')
    await expect(page.getByTestId('suppression-elsewhere-count')).toHaveText('0')
    await expect(page.getByTestId('case-suppressions').getByRole('list')).toHaveCount(0)
    await expect(page.getByTestId('case-suppressions')).toContainText('launched from Decide')
  })

  for (const theme of ['light', 'dark'] as const) {
    test(`has no axe violations in the dialog and the band in the ${theme} theme`, async ({
      page,
    }) => {
      await stub(page)
      await page.goto('/cases/9041?section=journal')
      await page.getByTestId('account-button').click()
      await setTheme(page, theme)
      await page.keyboard.press('Escape')
      await expect(page.getByTestId('case-suppressions')).toBeVisible()

      const band = await new AxeBuilder({ page })
        .include('[data-testid="case-suppressions"]')
        .analyze()

      expect(band.violations).toEqual([])

      await page.getByTestId('case-decide-tab-overrides').click()
      await expect(page.getByTestId('suppression-approval-key')).toBeVisible()
      await page
        .getByTestId('case-overrides-dialog')
        .evaluate((element) =>
          Promise.all(
            element.getAnimations({ subtree: true }).map((animation) => animation.finished),
          ),
        )

      const dialog = await new AxeBuilder({ page })
        .include('[data-testid="case-overrides-dialog"]')
        .analyze()

      expect(dialog.violations).toEqual([])
    })
  }
})
