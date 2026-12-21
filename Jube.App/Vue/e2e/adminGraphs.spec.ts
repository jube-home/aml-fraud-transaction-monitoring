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
import { formField, modelOf, stubFormModels } from './formModels'
import { setLanguage, setTheme, settleAnimations } from './support'

const me = {
  userName: 'alex',
  landlord: false,
  permissions: [50] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const record = { id: 3, guid: 'g3', name: 'Counterparty network', active: true }

async function stub(
  page: Page,
  overrides: Record<string, unknown> = {},
  list: () => { status: number; json: unknown } = () => ({ status: 200, json: [record] }),
) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await stubFormModels(page, [
    modelOf({
      area: 'GraphRegistry',
      keys: { id: 'id', parent: null, naturalKey: 'name' },
      fields: [{ name: 'active', type: 'boolean' }],
    }),
  ])
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...me, ...overrides } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/GraphRegistry', (route) => route.fulfill(list()))
  await page.route('**/api/GraphRegistry/3', (route) => route.fulfill({ json: record }))
}

const modelGuid = '6f1a2b3c-0000-4000-8000-000000000001'

const column = (field: string, title: string, order: number) => ({
  field,
  title,
  order,
  sortable: true,
  filterable: true,
  hidden: false,
})

const lookup = (source: string, textField: string, valueField: string, parentField?: string) => ({
  source,
  textField,
  valueField,
  parentField: parentField ?? null,
  allowEmpty: false,
  upperField: null,
})

const connectsField = (name: string, label: string, order: number) =>
  formField({
    name,
    label,
    order,
    widget: 'select',
    lookup: lookup('/api/GraphRegistryEdge/Fields', 'label', 'key', 'entityAnalysisModelGuid'),
  })

const graphWithEdges = modelOf({
  area: 'GraphRegistry',
  keys: { id: 'id', parent: null, naturalKey: 'name' },
  fields: [{ name: 'active', type: 'boolean' }],
  children: [
    {
      area: 'GraphRegistryEdge',
      label: 'Edges',
      hub: '',
      order: 10,
      parentKey: 'graphRegistryId',
      parentField: 'id',
      listRoute: '/api/GraphRegistryEdge/ByGraphRegistryId',
    },
  ],
})

const edgeForm = modelOf({
  area: 'GraphRegistryEdge',
  keys: { id: 'id', parent: 'graphRegistryId', naturalKey: 'name' },
  fields: [
    formField({ name: 'name', label: 'Name', order: 10 }),
    formField({
      name: 'kindId',
      label: 'Kind',
      type: 'integer',
      nullable: false,
      order: 20,
      widget: 'select',
      options: [
        { value: 1, label: 'Identity link' },
        { value: 2, label: 'Money flow' },
        { value: 3, label: 'Ownership' },
      ],
      otherOptions: [
        { value: 4, label: 'Resolution' },
        { value: 5, label: 'Case' },
      ],
    }),
    formField({
      name: 'entityAnalysisModelGuid',
      label: 'Model',
      type: 'guid',
      order: 30,
      widget: 'select',
      lookup: lookup('/api/GraphRegistryEdge/Models', 'name', 'guid'),
    }),
    connectsField('fromKey', 'From', 40),
    connectsField('toKey', 'To', 50),
    connectsField('amountKey', 'Amount', 60),
  ],
  listColumns: [
    column('name', 'Name', 10),
    column('entityAnalysisModelName', 'Model', 20),
    column('kindId', 'Kind', 30),
  ],
})

const pays = {
  id: 7,
  graphRegistryId: 3,
  name: 'Pays',
  kindId: 2,
  entityAnalysisModelGuid: modelGuid,
  entityAnalysisModelName: 'Retail payments',
  fromKey: 'AccountId',
  toKey: 'ToAccountId',
  amountKey: 'AmountEUR',
}

const inCase = {
  id: 8,
  graphRegistryId: 3,
  name: 'In case',
  kindId: 5,
  locked: true,
  entityAnalysisModelGuid: null,
  entityAnalysisModelName: null,
  fromKey: 'AccountId',
  toKey: null,
  amountKey: null,
}

async function stubEdges(page: Page) {
  await stub(page)
  await stubFormModels(page, [graphWithEdges, edgeForm])
  await page.route('**/api/GraphRegistryEdge/**', (route) => {
    const path = new URL(route.request().url()).pathname

    if (path.endsWith('/ByGraphRegistryId/3')) return route.fulfill({ json: [pays, inCase] })

    if (path.endsWith('/Models'))
      return route.fulfill({ json: [{ guid: modelGuid, name: 'Retail payments' }] })

    if (path.endsWith(`/Fields/${modelGuid}`))
      return route.fulfill({
        json: ['AccountId', 'ToAccountId', 'AmountEUR'].map((key) => ({ key, label: key })),
      })

    if (path.endsWith('/7')) return route.fulfill({ json: pays })

    return route.fulfill({ status: 404, json: {} })
  })
}

test.describe('Graph setup page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('lists graphs and opens one', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('adminGraphs-page')).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toBeVisible()
    await expect(page.getByTestId('adminGraphs-denied')).toHaveCount(0)
    await page.getByTestId('grid-action-open').click()
    await expect(page).toHaveURL(/path=section:graphs~adminGraphs:3/)
  })

  test('keeps the opened graph in the address across a reload', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/graphs')
    await page.getByTestId('grid-action-open').click()
    await expect(page).toHaveURL(/path=section:graphs~adminGraphs:3/)
    await page.reload()
    await expect(page).toHaveURL(/path=section:graphs~adminGraphs:3/)
    await expect(page.getByTestId('adminGraphs-page')).toBeVisible()
  })

  test('shows no rows for an empty registry', async ({ page }) => {
    await stub(page, {}, () => ({ status: 200, json: [] }))
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('adminGraphs-page')).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toHaveCount(0)
    await expect(page.getByTestId('adminGraphs-denied')).toHaveCount(0)
  })

  test('shows no rows and stays on the page when the list fails (500)', async ({ page }) => {
    await stub(page, {}, () => ({ status: 500, json: {} }))
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('adminGraphs-page')).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toHaveCount(0)
    await expect(page.getByTestId('adminGraphs-denied')).toHaveCount(0)
  })

  test('names every edge kind, groups edges by model and opens an edge complete', async ({
    page,
  }) => {
    await stubEdges(page)
    await page.goto('/administration/graphs')
    await page.getByTestId('grid-action-open').click()
    await page.getByTestId('hub-open-GraphRegistryEdge').click()

    const edges = page.getByTestId('beat-GraphRegistryEdge:3')
    const paysRow = edges.locator('.tabulator-row', { hasText: 'Pays' })

    await expect(paysRow).toContainText('Money flow')
    await expect(edges.locator('.tabulator-row', { hasText: 'In case' })).toContainText('Case')
    await expect(edges.locator('.tabulator-group', { hasText: 'Retail payments' })).toBeVisible()
    await expect(edges.locator('.tabulator-group', { hasText: 'Any model' })).toBeVisible()

    await paysRow.getByTestId('grid-action-open').click()

    const chosen = (name: string) => page.getByTestId(`schema-field-${name}`).locator('select')

    await expect(chosen('entityAnalysisModelGuid')).toHaveValue(modelGuid)
    await expect(chosen('fromKey')).toHaveValue('AccountId')
    await expect(chosen('toKey')).toHaveValue('ToAccountId')
    await expect(chosen('amountKey')).toHaveValue('AmountEUR')
  })

  test('is denied without the graph permission', async ({ page }) => {
    await stub(page, { permissions: [] })
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('adminGraphs-denied')).toBeVisible()
    await expect(page.getByTestId('grid-action-open')).toHaveCount(0)
  })

  test('is denied when the current user cannot be loaded', async ({ page }) => {
    await stub(page)
    await page.route('**/api/Me', (route) => route.fulfill({ status: 500, json: {} }))
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('grid-action-open')).toHaveCount(0)
  })

  test('has no accessibility violations in light, dark and Arabic', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/graphs')
    await expect(page.getByTestId('grid-action-open')).toBeVisible()
    await settleAnimations(page)

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }

    await page.getByTestId('account-button').click()
    await setLanguage(page, 'ar')
    await page.keyboard.press('Escape')
    await settleAnimations(page)
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
  })
})
