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

import type { Locator, Page } from '@playwright/test'
import { expect, password, settled, signIn, test } from './stack'

async function builderDrawn(scope: Locator): Promise<void> {
  await expect(scope.locator('.rules-group-container').first()).toBeVisible({ timeout: 30_000 })
}

async function addRule(scope: Locator): Promise<void> {
  const before = await scope.locator('.rule-container').count()
  await scope.locator('[data-add="rule"]').first().click()
  await expect(scope.locator('.rule-container')).toHaveCount(before + 1)
}

async function openFirstCase(page: Page): Promise<void> {
  await page.goto('/cases')
  await expect(page).toHaveURL(/\/cases\?wf=/)
  await settled(page)
  const grid = page.getByRole('grid', { name: 'Cases in triage order' })
  await grid.getByRole('button', { name: 'Open case' }).first().click()
  await expect(page).toHaveURL(/\/cases\/\d+/)
}

test.describe('the pages that once needed eval work under the content security policy', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page, 'Administrator', password)
  })

  test('the policy served allows script from the origin only', async ({ page }) => {
    const response = await page.goto('/')
    const policy = response?.headers()['content-security-policy'] ?? ''

    expect(policy).toContain("script-src 'self';")
    expect(policy).not.toContain('unsafe-eval')
    expect(policy).not.toMatch(/script-src[^;]*unsafe-inline/)
  })

  test('the policy served allows style from the origin only', async ({ page }) => {
    const response = await page.goto('/')
    const policy = response?.headers()['content-security-policy'] ?? ''

    expect(policy).toContain("style-src 'self';")
    expect(policy).not.toContain('unsafe-inline')
    expect(policy).not.toMatch(/style-src-(?:elem|attr)/)
    await expect(page.locator('style')).toHaveCount(0)
  })

  test('the menus anchored to their buttons open beside them', async ({ page }) => {
    await settled(page)

    for (const [button, menu] of [
      [page.getByTestId('account-button'), page.locator('#account-menu')],
      [page.locator('[popovertarget="tenant-panel"]'), page.locator('#tenant-panel')],
      [page.locator('[popovertarget="notifications-menu"]'), page.locator('#notifications-menu')],
    ] as const) {
      await button.click()
      await expect(menu).toBeVisible()
      const anchor = (await button.boundingBox())!
      const opened = (await menu.boundingBox())!

      expect(opened.y).toBeGreaterThanOrEqual(anchor.y + anchor.height - 1)
      expect(opened.y).toBeLessThan(anchor.y + anchor.height + 40)
      expect(Math.abs(opened.x + opened.width - (anchor.x + anchor.width))).toBeLessThan(40)
      await page.keyboard.press('Escape')
      await expect(menu).toBeHidden()
    }
  })

  test('the rule builder draws, takes a rule, codes and backtests', async ({ page }) => {
    await page.goto('/models?path=EntityAnalysisModel:1,EntityAnalysisModelActivationRule:1')
    const coder = page.getByTestId('builder-coder')
    await expect(coder).toBeVisible({ timeout: 30_000 })
    const pane = coder.getByTestId('builder-pane')
    await expect(pane.locator('.rules-group-container').first()).toBeAttached({ timeout: 30_000 })
    if (await coder.getByTestId('builder-locked').isVisible()) {
      await coder.getByTestId('builder-reset').click()
      await page.getByRole('button', { name: 'Reset to builder' }).last().click()
    }
    await builderDrawn(pane)
    await addRule(pane)
    await pane
      .locator('.rule-container')
      .last()
      .locator('.rule-filter-container select')
      .selectOption({ index: 1 })
    await expect(
      pane.locator('.rule-container').last().locator('.rule-operator-container select'),
    ).toBeAttached()

    const editor = coder.locator('.cm-content').first()
    await editor.click()
    await page.keyboard.press('End')
    await page.keyboard.type(' ')
    await coder.getByTestId('coder-beautify').click()

    const backtest = page.getByTestId('rule-tools-backtest')
    await backtest.locator('summary').click()
    const panel = page.getByTestId('backtest-panel')
    await expect(panel).toBeVisible()
    await panel.getByTestId('backtest-run').focus()
    await page.keyboard.press('Enter')
    await settled(page)
  })

  test('the exhaustive training data filter builder draws and takes a rule', async ({ page }) => {
    await page.goto('/models?path=EntityAnalysisModel:1')
    await page.getByTestId('hub-add-ExhaustiveSearchInstance').click()
    await page.getByTestId('field-filter').check()
    const builder = page.getByTestId('exhaustive-filter-builder')
    await builderDrawn(builder)
    await builder.getByRole('combobox', { name: 'Field' }).first().selectOption('Payload.AmountEUR')
    await builder.getByRole('combobox', { name: 'Operator' }).first().selectOption('greater')
    await addRule(builder)
  })

  test('the case filter builder draws and takes a rule', async ({ page }) => {
    await page.goto('/models?path=EntityAnalysisModel:1,CaseWorkflow:1,CaseWorkflowFilter:1')
    const builder = page.getByTestId('case-filter-builder')
    await builderDrawn(builder)
    await addRule(builder.getByTestId('case-where-section'))
  })

  test('the journal filter builder of a case draws and takes a rule', async ({ page }) => {
    await openFirstCase(page)
    const journal = page.getByTestId('canvas-journal')
    const summary = journal.locator('summary').first()
    if ((await journal.locator('details').first().getAttribute('open')) === null)
      await summary.click()
    await page.getByTestId('journal-filter-open').click()
    const builder = page.getByTestId('journal-filter-builder')
    await builderDrawn(builder)
    await addRule(builder)
    await page.getByTestId('journal-filter-cancel').click()

    const chart = journal.getByTestId('jube-chart').locator(':scope > svg').first()
    await expect(chart).toBeVisible({ timeout: 30_000 })
    await expect(chart).toHaveClass(/(?:^|\s)jc(?:\s|$)/)
    expect(await chart.evaluate((svg) => getComputedStyle(svg).display)).toBe('block')
  })

  test('the Ask Jooby chat and a stored transcript render', async ({ page }) => {
    await page.goto('/ask-jooby')
    const chat = page.locator('deep-chat').first()
    await expect(chat).toBeVisible({ timeout: 30_000 })
    await expect(chat.locator('#text-input')).toBeAttached()

    await page.goto('/administration/ask-jooby/conversations')
    await page.getByRole('grid').first().getByTestId('grid-action-open').first().click()
    await expect(page.locator('deep-chat').first()).toBeVisible({ timeout: 30_000 })
    await settled(page)
  })

  test('the activation map draws', async ({ page }) => {
    await page.goto('/watcher')
    const map = page.getByTestId('activation-map')
    await expect(map).toBeVisible({ timeout: 30_000 })
    await expect(map.locator('canvas').first()).toBeVisible()
    await page.getByTestId('watcher-fit').click()
    await settled(page)
  })

  test('the process editor draws a stored process and zooms', async ({ page }) => {
    await page.goto('/administration/processes?path=definition:1')
    await expect(page.getByTestId('editor-canvas')).toContainText('Review the request', {
      timeout: 30_000,
    })
    await page.getByTestId('editor-zoom-in').click()
    await page.getByTestId('editor-zoom-out').click()
    await page.getByTestId('editor-zoom-fit').click()
    await page
      .getByTestId('editor-canvas')
      .locator('.djs-element', { hasText: 'Review the request' })
      .first()
      .click()
    await settled(page)
  })

  test('the code editor of a case display template takes typing', async ({ page }) => {
    await page.goto('/models?path=EntityAnalysisModel:1,CaseWorkflow:1,CaseWorkflowDisplay:1')
    const editor = page.locator('.cm-content').first()
    await expect(editor).toBeVisible({ timeout: 30_000 })
    await editor.click()
    await page.keyboard.press('Control+End')
    await page.keyboard.type(' ')
    await settled(page)
    await expect(page.locator('style')).toHaveCount(0)

    const preview = page.frameLocator('[data-testid="template-preview"]').locator('body')
    await expect(preview).toBeAttached()
    await expect(preview).toHaveCSS('padding-top', '12px')
  })
})
