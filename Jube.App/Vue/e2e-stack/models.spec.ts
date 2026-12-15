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

import {as, expect, password, settled, signIn, stamp, test} from './stack'

test.describe('models', () => {
  test.beforeEach(async ({page}) => {
    await signIn(page, 'Administrator', password)
  })

  test.fixme('create, approved by a second person, go back and nothing is left waiting', async ({
                                                                                                  page,
                                                                                                  browser,
                                                                                                }) => {
    const name = `E4 script ${stamp}`
    await page.goto('/models?path=EntityAnalysisModel:1')
    const pill = page.getByTestId('hub-pill-EntityAnalysisModelInlineScript')
    await expect(page.getByTestId('hub-EntityAnalysisModelInlineScript')).toBeVisible()
    await settled(page)
    const before = (await pill.count()) ? await pill.innerText() : null
    const unchanged = async () =>
      before === null ? expect(pill).toHaveCount(0) : expect(pill).toHaveText(before)

    await page.getByTestId('hub-add-EntityAnalysisModelInlineScript').click()
    await page.getByTestId('field-name').fill(name)
    await page
      .getByTestId('field-entityAnalysisInlineScriptId')
      .selectOption({label: 'Event example: Stage Timing'})
    await page.getByTestId('field-active').check()
    await page.getByTestId('crud-save').click()

    const approval = page.getByTestId('approval-panel')
    await expect(approval.getByTestId('approval-state')).toContainText('Awaiting approval')
    await expect(approval.getByTestId('grid-action-approve')).toHaveCount(0)

    const second = await as(browser, 'Reviewer')
    await second.goto(page.url())
    const theirs = second.getByTestId('approval-panel')
    await expect(theirs.getByTestId('approval-state')).toContainText('Awaiting approval')
    await theirs.getByTestId('grid-action-approve').click()
    await expect(theirs.getByTestId('approval-state')).toContainText('Approved')
    await second.context().close()

    await page.reload()
    await expect(approval.getByTestId('approval-state')).toContainText('Approved')

    await page.getByTestId('receipt-model').click()
    await expect(page.getByTestId('hub-EntityAnalysisModelInlineScript')).toBeVisible()
    await unchanged()

    await page.getByTestId('hub-open-EntityAnalysisModelInlineScript').click()
    const row = page.getByRole('row').filter({hasText: name})
    await expect(row).toBeVisible()
    await expect(row).not.toContainText('Awaiting')
    await row.getByTestId('grid-action-open').click()
    await expect(page.getByTestId('approval-state')).toContainText('Approved')
    await page.getByTestId('crud-delete').click()
    await page.getByTestId('crud-confirm-yes').click()
    await expect(page.getByRole('row').filter({hasText: name})).toHaveCount(0)
  })

  test('an Exhaustive Adaptation with a training data filter is submitted and reopens clean', async ({
                                                                                                       page,
                                                                                                     }) => {
    const name = `E4_exhaustive_${stamp}`
    await page.goto('/models?path=EntityAnalysisModel:1')
    await page.getByTestId('hub-add-ExhaustiveSearchInstance').click()
    await page.getByTestId('field-name').fill(name)
    await page.getByTestId('field-filter').check()
    const filter = page.getByTestId('group-Training Data Filter')
    await filter.getByRole('combobox', {name: 'Field'}).selectOption('Payload.AmountEUR')
    await filter.getByRole('combobox', {name: 'Operator'}).selectOption('greater')
    await filter.getByRole('spinbutton', {name: 'Value'}).fill('0')
    await filter.getByRole('spinbutton', {name: 'Value'}).blur()
    await expect(filter.getByTestId('compile-status')).not.toContainText(/Errors|Incomplete/)
    await page.getByTestId('crud-save').click()

    await expect(page).toHaveURL(/ExhaustiveSearchInstance:\d+/)
    await expect(page.getByText(/validation problems|problems to fix/)).toHaveCount(0)
    const record = page.url()
    await page.reload()
    await expect(page.getByTestId('field-name')).toHaveValue(name)
    await expect(
      page.getByTestId('group-Training Data Filter').getByRole('combobox', {name: 'Field'}),
    ).toHaveValue('Payload.AmountEUR')
    await expect(page.getByTestId('crud-save')).toBeDisabled()
    await page.getByTestId('receipt-model').click()
    await expect(page.getByTestId('story-discard-dialog')).toBeHidden()

    await page.goto(record)
    await page.getByTestId('crud-delete').click()
    await page.getByTestId('crud-confirm-yes').click()
    await expect(page.getByRole('row').filter({hasText: name})).toHaveCount(0)
  })

  test('the seeded case workflow offers its visualisations and opens unchanged', async ({
                                                                                          page,
                                                                                        }) => {
    await page.goto('/models?path=EntityAnalysisModel:1,CaseWorkflow:1')
    const visualisation = page.getByTestId('field-visualisationRegistryGuid')
    await expect(visualisation.locator('option', {hasText: 'ExampleVisualisation'})).toHaveCount(
      1,
    )
    await expect(visualisation).not.toHaveValue('')
    await expect(page.getByTestId('field-valueField').locator('option')).not.toHaveCount(1)
    await expect(page.getByTestId('crud-save')).toBeDisabled()
    await page.getByTestId('receipt-model').click()
    await expect(page.getByTestId('story-discard-dialog')).toBeHidden()
  })
})
