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
import { me, models as baseModels, stubHierarchy } from './hierarchyStub'
import { settleAnimations } from './support'

const modelForm = modelOf({
  area: 'EntityAnalysisModel',
  keys: { id: 'id', parent: null, naturalKey: 'name' },
  fields: [{ name: 'active', type: 'boolean' }],
  approval: { kind: 1, historyRoute: '/api/EntityAnalysisModelVersionHistory' },
  children: [
    {
      area: 'EntityAnalysisModelTag',
      label: 'Tags',
      hub: 'References',
      order: 10,
      parentKey: 'entityAnalysisModelId',
      parentField: 'id',
      listRoute: '/api/EntityAnalysisModelTag/ByEntityAnalysisModelId',
    },
  ],
})

const tagForm = modelOf({
  area: 'EntityAnalysisModelTag',
  keys: { id: 'id', parent: 'entityAnalysisModelId', naturalKey: 'name' },
  fields: [formField({ name: 'name', label: 'Name', required: true })],
  approval: { kind: 3, historyRoute: '/api/EntityAnalysisModelTagVersionHistory' },
})

interface Pending {
  kind: number
  entityId: number
  name: string
  version: number
  deleted: boolean
  makerUser: string
  parentId: number | null
}

interface Server {
  pending: Pending[]
  posts: { path: string; body: unknown }[]
}

async function stub(
  page: Page,
  options: { pending?: Pending[]; pendingStatus?: number; refuse?: boolean } = {},
) {
  const server: Server = {
    pending: options.pending ?? [
      {
        kind: 3,
        entityId: 1,
        name: 'high-risk',
        version: 2,
        deleted: false,
        makerUser: 'bob',
        parentId: 12,
      },
    ],
    posts: [],
  }

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await stubHierarchy(page)
  await stubFormModels(page, [
    modelForm,
    tagForm,
    ...baseModels.filter(
      (model) => !['EntityAnalysisModel', 'EntityAnalysisModelTag'].includes(model.area),
    ),
  ])
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, permissions: [5, 6, 44, 45, 60] } }),
  )
  await page.route('**/api/EntityAnalysisModel', (route) =>
    route.fulfill({
      json: [{ id: 12, guid: 'g12', name: 'Fraud model', version: 1, active: true, locked: false }],
    }),
  )
  await page.route('**/api/EntityApproval/Status**', (route) =>
    route.fulfill({
      json: {
        kind: 1,
        entityId: 12,
        name: 'Fraud model',
        currentVersion: 1,
        effectiveVersion: 1,
        deleted: false,
        pending: false,
        rejected: false,
        makerUser: null,
        approvalsRecorded: 0,
        approvalsRequired: 0,
        canApprove: false,
      },
    }),
  )
  await page.route('**/api/EntityApproval/Pending**', (route) =>
    options.pendingStatus
      ? route.fulfill({ status: options.pendingStatus, json: {} })
      : route.fulfill({ json: server.pending }),
  )
  await page.route('**/api/EntityApproval/Approve', (route) => {
    const body = route.request().postDataJSON() as { kind: number; entityId: number }

    server.posts.push({ path: 'Approve', body })
    server.pending = server.pending.filter(
      (row) => !(row.kind === body.kind && row.entityId === body.entityId),
    )

    return route.fulfill({ json: {} })
  })
  await page.route('**/api/EntityApproval/Reject', (route) => {
    server.posts.push({ path: 'Reject', body: route.request().postDataJSON() })

    return route.fulfill({
      status: 400,
      json: {
        message: 'The maker cannot reject their own change.',
        reasons: ['The maker cannot reject their own change.'],
      },
    })
  })
  await page.route('**/api/EntityAnalysisModelTag', (route) => {
    if (route.request().method() !== 'POST') return route.fallback()

    const body = route.request().postDataJSON() as { name: string }
    const created = { id: 2, guid: 't2', version: 1, name: body.name, entityAnalysisModelId: 12 }

    server.posts.push({ path: 'Create', body })
    server.pending = [
      ...server.pending,
      {
        kind: 3,
        entityId: 2,
        name: body.name,
        version: 1,
        deleted: false,
        makerUser: 'alex',
        parentId: 12,
      },
    ]

    return route.fulfill({ json: created })
  })
  await page.route('**/api/EntityAnalysisModelTag/2', (route) =>
    route.fulfill({
      json: { id: 2, guid: 't2', version: 1, name: 'watch', entityAnalysisModelId: 12 },
    }),
  )
  await page.route('**/api/ProcessTask', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/ProcessInstance/Search', (route) => route.fulfill({ json: [] }))

  return server
}

async function expand(page: Page) {
  await page.getByTestId('models-waiting').getByTestId('grid-expand').first().click()
}

test.describe('Approvals round trip', () => {
  test.use({ viewport: { width: 1500, height: 1200 } })

  test('approve in the waiting panel, the row leaves and the model and its hub are clear', async ({
    page,
  }) => {
    const server = await stub(page)
    const row = page.getByRole('grid', { name: 'Models' }).locator('.tabulator-row')

    await page.goto('/models')
    await expect(page.getByTestId('models-waiting-count')).toHaveText('1')
    await expect(row).toContainText('1 awaiting approval')

    await expand(page)
    await page.getByTestId('waiting-note-3-1').fill('Checked against the typology')
    await page.getByTestId('waiting-approve-3-1').click()

    await expect(page.getByTestId('models-waiting')).toHaveCount(0)
    await expect(row).toContainText('Fraud model')
    await expect(row).not.toContainText('awaiting approval')
    expect(server.posts).toEqual([
      {
        path: 'Approve',
        body: { kind: 3, entityId: 1, version: 2, note: 'Checked against the typology' },
      },
    ])

    await row.getByTestId('grid-action-open').click()

    await expect(page.getByTestId('hub-EntityAnalysisModelTag')).toBeVisible()
    await expect(page.getByTestId('hub-pill-EntityAnalysisModelTag')).toHaveCount(0)
  })

  test('a model with a change waiting shows it on its hub before it is approved', async ({
    page,
  }) => {
    await stub(page)
    await page.goto('/models?path=EntityAnalysisModel:12')

    await expect(page.getByTestId('hub-pill-EntityAnalysisModelTag')).toHaveText('1 awaiting')
  })

  test('the list of an area marks the record that is waiting and its pill opens it', async ({
    page,
  }) => {
    await stub(page)
    await page.route('**/api/EntityAnalysisModelTag/ByEntityAnalysisModelId/*', (route) =>
      route.fulfill({
        json: [
          { id: 1, guid: 't1', version: 2, name: 'high-risk', entityAnalysisModelId: 12 },
          { id: 3, guid: 't3', version: 1, name: 'settled', entityAnalysisModelId: 12 },
        ],
      }),
    )
    await page.route('**/api/EntityAnalysisModelTag/1', (route) =>
      route.fulfill({
        json: { id: 1, guid: 't1', version: 2, name: 'high-risk', entityAnalysisModelId: 12 },
      }),
    )
    await page.goto('/models?path=EntityAnalysisModel:12')
    await page.getByTestId('hub-open-EntityAnalysisModelTag').click()

    const rows = page.getByTestId('crud-list').locator('.tabulator-row')

    await expect(rows).toHaveCount(2)
    await expect(page.getByTestId('row-awaiting')).toHaveCount(1)
    await expect(rows.first().getByTestId('row-awaiting')).toHaveText('Awaiting approval')
    await expect(rows.nth(1).getByTestId('row-awaiting')).toHaveCount(0)

    await page.getByTestId('row-awaiting').click()

    await expect(page).toHaveURL(/path=EntityAnalysisModel:12,EntityAnalysisModelTag:1/)
  })

  test('create a record, go back, see it waiting, approve it and the model is clear', async ({
    page,
  }) => {
    const server = await stub(page, { pending: [] })
    const models = page.getByRole('grid', { name: 'Models' }).locator('.tabulator-row')

    await page.goto('/models?path=EntityAnalysisModel:12')
    await expect(page.getByTestId('hub-EntityAnalysisModelTag')).toBeVisible()
    await expect(page.getByTestId('hub-pill-EntityAnalysisModelTag')).toHaveCount(0)

    await page.getByTestId('hub-add-EntityAnalysisModelTag').click()
    await page.getByTestId('crud-form').getByLabel('Name').fill('watch')
    await page.getByTestId('crud-save').click()
    await expect.poll(() => server.posts.map((post) => post.path)).toEqual(['Create'])

    await page.getByTestId('receipt-model').click()
    await expect(page.getByTestId('hub-pill-EntityAnalysisModelTag')).toHaveText('1 awaiting')

    await page.getByRole('link', { name: 'Models', exact: true }).first().click()
    await expect(page.getByTestId('models-waiting-count')).toHaveText('1')
    await expect(models).toContainText('1 awaiting approval')
    await expand(page)
    await page.getByTestId('waiting-approve-3-2').click()

    await expect(page.getByTestId('models-waiting')).toHaveCount(0)
    await expect(models).not.toContainText('awaiting approval')
    await models.getByTestId('grid-action-open').click()
    await expect(page.getByTestId('hub-EntityAnalysisModelTag')).toBeVisible()
    await expect(page.getByTestId('hub-pill-EntityAnalysisModelTag')).toHaveCount(0)
  })

  test('a refused rejection keeps the row and gives the server reason', async ({ page }) => {
    const server = await stub(page)

    await page.goto('/models')
    await expand(page)
    await page.getByTestId('waiting-reject-3-1').click()

    await expect(page.getByTestId('pending-problems')).toContainText(
      'The maker cannot reject their own change.',
    )
    await expect(page.getByTestId('models-waiting-count')).toHaveText('1')
    expect(server.posts.map((post) => post.path)).toEqual(['Reject'])
  })

  test('a user who may not see pending approvals is told so', async ({ page }) => {
    await stub(page, { pendingStatus: 403 })
    await page.goto('/models')

    await expect(page.getByTestId('pending-error')).toContainText(
      'do not have permission to view pending approvals',
    )
  })

  test('has no accessibility violations with a waiting row open', async ({ page }) => {
    await stub(page)
    await page.goto('/models')
    await expand(page)
    await expect(page.getByTestId('waiting-approve-3-1')).toBeVisible()
    await page.mouse.move(0, 0)
    await settleAnimations(page)

    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
  })
})
