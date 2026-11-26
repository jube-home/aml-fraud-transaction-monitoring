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
import { expect, type Page } from '@playwright/test'
import { test } from './fixtures'
import { formField, modelOf, nameListColumn, stubFormModels } from './formModels'
import { me } from './hierarchyStub'

const statusOptions = [
  { value: 0, label: 'Not Allocated' },
  { value: 1, label: 'Allocated' },
  { value: 2, label: 'Initial Count' },
  { value: 3, label: 'Processing' },
  { value: 4, label: 'Completed' },
  { value: 5, label: 'Failed' },
]

const modelForm = modelOf({
  area: 'EntityAnalysisModel',
  keys: { id: 'id', parent: null, naturalKey: 'name' },
  children: [
    {
      area: 'EntityAnalysisModelReprocessingRule',
      label: 'Reprocessing',
      hub: '',
      order: 10,
      parentKey: 'entityAnalysisModelId',
      parentField: 'id',
      listRoute: '/api/EntityAnalysisModelReprocessingRule/ByEntityAnalysisModelId',
    },
  ],
})

const ruleForm = modelOf({
  area: 'EntityAnalysisModelReprocessingRule',
  keys: { id: 'id', parent: 'entityAnalysisModelId', naturalKey: 'name' },
  fields: [{ name: 'name', type: 'string' }],
  listColumns: [nameListColumn],
  children: [
    {
      area: 'EntityAnalysisModelReprocessingRuleInstance',
      label: 'Reprocessing Instances',
      hub: '',
      order: 10,
      parentKey: 'entityAnalysisModelReprocessingRuleId',
      parentField: 'id',
      listRoute:
        '/api/EntityAnalysisModelReprocessingRuleInstance/ByEntityAnalysisModelReprocessingId',
    },
  ],
})

const instanceForm = modelOf({
  area: 'EntityAnalysisModelReprocessingRuleInstance',
  operations: ['list', 'read', 'create', 'delete'],
  keys: { id: 'id', parent: 'entityAnalysisModelReprocessingRuleId', naturalKey: null },
  groups: [{ path: 'Status', label: 'Status', order: 10, collapsed: false, widget: 'default' }],
  fields: [
    formField({
      name: 'statusId',
      label: 'Status',
      type: 'integer',
      group: 'Status',
      order: 10,
      readOnly: true,
      widget: 'select',
      options: statusOptions,
    }),
    formField({
      name: 'matchedCount',
      label: 'Matched Count',
      type: 'integer',
      group: 'Status',
      order: 20,
      readOnly: true,
    }),
    formField({ name: 'id', label: 'Id', type: 'integer', group: 'Status', order: 90 }),
  ],
  listColumns: [
    {
      field: 'statusId',
      title: 'Status',
      order: 10,
      sortable: true,
      filterable: true,
      hidden: false,
    },
    {
      field: 'matchedCount',
      title: 'Matched Count',
      order: 20,
      sortable: true,
      filterable: true,
      hidden: false,
    },
    { field: 'id', title: 'Id', order: 0, sortable: true, filterable: true, hidden: true },
  ],
})

const instance = (id: number, statusId: number, matchedCount: number) => ({
  id,
  statusId,
  matchedCount,
  entityAnalysisModelReprocessingRuleId: 3,
})

async function stub(page: Page) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await stubFormModels(page, [modelForm, ruleForm, instanceForm])
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, permissions: [5, 6, 26, 73, 74] } }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/EntityAnalysisModel', (route) =>
    route.fulfill({ json: [{ id: 12, guid: 'g12', name: 'Fraud model', active: true }] }),
  )
  await page.route('**/api/EntityAnalysisModel/12', (route) =>
    route.fulfill({ json: { id: 12, guid: 'g12', name: 'Fraud model', active: true } }),
  )
  await page.route(
    '**/api/EntityAnalysisModelReprocessingRule/ByEntityAnalysisModelId/12',
    (route) =>
      route.fulfill({
        json: [{ id: 3, guid: 'r3', name: 'Replay March', entityAnalysisModelId: 12 }],
      }),
  )
  await page.route('**/api/EntityAnalysisModelReprocessingRule/3', (route) =>
    route.fulfill({
      json: { id: 3, guid: 'r3', name: 'Replay March', entityAnalysisModelId: 12 },
    }),
  )
  await page.route('**/api/EntityAnalysisModelReprocessingRuleInstance**', (route) => {
    const request = route.request()
    const path = new URL(request.url()).pathname

    if (path.endsWith('/ByEntityAnalysisModelReprocessingId/3')) {
      return route.fulfill({
        json: [instance(4, 4, 120), instance(5, 5, 7), instance(6, 3, 40)],
      })
    }

    return route.fulfill({ json: instance(5, 5, 7) })
  })
}

async function openInstances(page: Page) {
  await page.goto('/models')
  await page
    .getByRole('grid', { name: 'Models' })
    .locator('.tabulator-row', { hasText: 'Fraud model' })
    .getByTestId('grid-action-open')
    .click()
  await page.getByTestId('hub-open-EntityAnalysisModelReprocessingRule').click()
  await page
    .getByTestId('beat-EntityAnalysisModelReprocessingRule:12')
    .locator('.tabulator-row', { hasText: 'Replay March' })
    .getByTestId('grid-action-open')
    .click()
  await page.getByTestId('hub-open-EntityAnalysisModelReprocessingRuleInstance').click()
}

test.describe('Reprocessing Instances', () => {
  test.use({ viewport: { width: 1500, height: 1200 } })

  test('lists the instances of a reprocessing rule with the status name and not its number', async ({
    page,
  }) => {
    await stub(page)
    await openInstances(page)

    const rows = page.locator('.tabulator-row')

    await expect(rows).toHaveCount(3)
    await expect(rows.filter({ hasText: 'Completed' })).toContainText('120')
    await expect(rows.filter({ hasText: 'Failed' })).toContainText('7')
    await expect(rows.filter({ hasText: 'Processing' })).toContainText('40')
    await expect(rows.filter({ hasText: /^\s*5\b/ })).toHaveCount(0)
  })

  test('opens the new instance form with every field read-only because the engine assigns them', async ({
    page,
  }) => {
    await stub(page)
    await openInstances(page)
    await page.getByTestId('crud-new').click()

    await expect(page.getByTestId('field-statusId')).toHaveJSProperty('tagName', 'OUTPUT')
    await expect(page.getByTestId('field-matchedCount')).toHaveJSProperty('tagName', 'OUTPUT')

    await expect(page.getByTestId('crud-save')).toBeDisabled()
  })
})
