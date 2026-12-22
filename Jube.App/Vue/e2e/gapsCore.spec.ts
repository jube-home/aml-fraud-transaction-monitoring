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

const baseUser = {
  userName: 'alex',
  landlord: false,
  permissions: [] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

async function stubShell(page: Page, user: Record<string, unknown>) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...baseUser, ...user } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/TenantRegistry/1', (route) =>
    route.fulfill({ json: { id: 1, name: 'Acme' } }),
  )
}

test.describe('Main navigation permission gate', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  const entries: [number, string][] = [
    [1, 'Cases'],
    [5, 'Models'],
    [28, 'Visualisation'],
    [49, 'Graph'],
    [29, 'Sanctions'],
    [30, 'Watcher'],
  ]

  for (const [permission, label] of entries) {
    test(`permission ${permission} alone offers ${label} and no other page`, async ({ page }) => {
      await stubShell(page, { permissions: [permission] })
      await page.route('**/api/Sanction**', (route) => route.fulfill({ json: [] }))
      await page.goto('/ask-jooby')

      const nav = page.getByRole('navigation', { name: 'Main navigation' })

      await expect(nav.getByRole('link', { name: label, exact: true })).toBeVisible()
      await expect(nav.getByRole('link')).toHaveText(['Ask Jooby', label])
    })
  }

  test('permission 2 alone offers Models, where Override now lives, and no other page', async ({
    page,
  }) => {
    await stubShell(page, { permissions: [2] })
    await page.goto('/ask-jooby')

    const nav = page.getByRole('navigation', { name: 'Main navigation' })

    await expect(nav.getByRole('link')).toHaveText(['Ask Jooby', 'Models'])
  })

  test('a user with no permission is offered only Ask Jooby, and Administration is absent', async ({
    page,
  }) => {
    await stubShell(page, { permissions: [] })
    await page.goto('/ask-jooby')

    const nav = page.getByRole('navigation', { name: 'Main navigation' })

    await expect(nav.getByRole('link')).toHaveText(['Ask Jooby'])
    await expect(nav.locator('summary')).toHaveCount(0)
  })
})

test.describe('Not-found page', () => {
  test('an address no route serves shows the not-found page with a way back', async ({ page }) => {
    await stubShell(page, { permissions: [1] })
    await page.goto('/no-such-page-c2')

    await expect(page.getByTestId('not-found-start')).toBeVisible()
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
  })
})

const whenOn = [{ property: 'enableProcess', op: 'equals', values: [true], matchMode: 'all' }]

const processModel = modelOf({
  area: 'OpenTelemetryLogCounter',
  keys: { id: 'id', parent: null, naturalKey: 'name' },
  groups: [{ path: 'Process', label: 'Process', order: 10, widget: 'default' }],
  fields: [
    formField({ name: 'name', label: 'Name', required: true, order: 5, group: 'Process' }),
    formField({
      name: 'enableProcess',
      label: 'Start a process',
      type: 'boolean',
      widget: 'switch',
      nullable: false,
      newDefault: false,
      order: 10,
      group: 'Process',
    }),
    formField({
      name: 'processDefinitionKey',
      label: 'Process',
      widget: 'select',
      order: 20,
      group: 'Process',
      visibleWhen: whenOn,
      requiredWhen: whenOn,
      lookup: {
        source: '/api/EntityAnalysisModelActivationRule/Processes',
        textField: 'name',
        valueField: 'definitionKey',
        parentField: null,
        allowEmpty: true,
      },
    }),
  ],
})

async function openProcessForm(
  page: Page,
  processes: number | unknown[] = [],
  refusal?: Record<string, string[]>,
) {
  const posted: string[] = []

  await stubShell(page, { landlord: true })
  await stubFormModels(page, [processModel])
  await page.route('**/api/OpenTelemetryLogCounter', (route) =>
    route.request().method() === 'POST'
      ? (posted.push(route.request().postData() ?? ''),
        refusal
          ? route.fulfill({ status: 400, json: { errors: refusal } })
          : route.fulfill({ json: { id: 9, name: 'x', enableProcess: false } }))
      : route.fulfill({ json: [] }),
  )
  await page.route('**/api/EntityAnalysisModelActivationRule/Processes', (route) =>
    typeof processes === 'number'
      ? route.fulfill({ status: processes, json: {} })
      : route.fulfill({ json: processes }),
  )
  await page.goto('/administration/telemetry')
  await page.getByTestId('crud-new').click()

  return posted
}

test.describe('Activation rule launch process switch', () => {
  test.use({ viewport: { width: 1500, height: 1100 } })

  const approved = [
    { definitionKey: 'sar-filing', name: 'SAR filing' },
    { definitionKey: 'edd', name: 'Enhanced due diligence' },
  ]

  test('hides the process choice while the switch is off and shows it when on', async ({
    page,
  }) => {
    await openProcessForm(page, approved)

    await expect(page.getByTestId('field-enableProcess')).not.toBeChecked()
    await expect(page.getByTestId('field-processDefinitionKey')).toHaveCount(0)

    await page.getByTestId('field-enableProcess').check()
    await expect(page.getByTestId('field-processDefinitionKey')).toBeVisible()
    await expect(page.getByTestId('field-processDefinitionKey').locator('option')).toHaveText([
      'Choose',
      'SAR filing',
      'Enhanced due diligence',
    ])

    await page.getByTestId('field-enableProcess').uncheck()
    await expect(page.getByTestId('field-processDefinitionKey')).toHaveCount(0)
  })

  test('marks the process required only while the switch is on, and sends the definition key', async ({
    page,
  }) => {
    const posted = await openProcessForm(page, approved)

    await page.getByTestId('field-name').fill('rule one')
    await page.getByTestId('field-enableProcess').check()
    await expect(page.getByTestId('field-processDefinitionKey')).toHaveAttribute(
      'aria-required',
      'true',
    )
    await expect(
      page.getByTestId('schema-field-processDefinitionKey').getByText('Required'),
    ).toBeVisible()

    await page.getByTestId('field-processDefinitionKey').selectOption('sar-filing')
    await page.getByTestId('crud-save').click()

    await expect.poll(() => posted.length).toBe(1)
    expect(JSON.parse(posted[0]!)).toMatchObject({
      name: 'rule one',
      enableProcess: true,
      processDefinitionKey: 'sar-filing',
    })
  })

  test('shows the server refusal against the process when none is chosen', async ({ page }) => {
    await openProcessForm(page, approved, {
      processDefinitionKey: ['The Process is required when Start a process is on.'],
    })
    await page.getByTestId('field-name').fill('rule four')
    await page.getByTestId('field-enableProcess').check()
    await page.getByTestId('crud-save').click()

    await expect(page.getByTestId('error-processDefinitionKey')).toHaveText(
      'The Process is required when Start a process is on.',
    )
  })

  test('saves without a process when the switch stays off', async ({ page }) => {
    const posted = await openProcessForm(page, approved)

    await page.getByTestId('field-name').fill('rule two')
    await expect(page.getByTestId('crud-save')).toBeEnabled()
    await page.getByTestId('crud-save').click()

    await expect.poll(() => posted.length).toBe(1)
    expect(JSON.parse(posted[0]!)).toMatchObject({ name: 'rule two', enableProcess: false })
  })

  test('offers nothing to choose when no process has an approved version', async ({ page }) => {
    await openProcessForm(page, [])
    await page.getByTestId('field-enableProcess').check()

    await expect(page.getByTestId('field-processDefinitionKey').locator('option')).toHaveText([
      'Choose',
    ])
  })

  test('keeps the switch usable and the choice disabled when the process list cannot be loaded', async ({
    page,
  }) => {
    await openProcessForm(page, 500)
    await page.getByTestId('field-enableProcess').check()

    await expect(page.getByTestId('field-processDefinitionKey')).toBeDisabled()
    await expect(page.getByTestId('field-enableProcess')).toBeChecked()
  })
})

test.describe('Legacy case addresses and the login address', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  for (const [path, tab] of [
    ['/cases/queue-health', 'health'],
    ['/cases/quality', 'quality'],
    ['/cases/supervision', 'supervision'],
  ] as const) {
    test(`${path} lands on the Cases page tab ${tab} and keeps the query`, async ({ page }) => {
      await stubShell(page, { permissions: [1] })
      await page.goto(`${path}?workflow=abc`)

      await expect(page).toHaveURL(new RegExp(`/cases\\?(?=.*tab=${tab})(?=.*workflow=abc)`))
    })
  }

  test('/login goes to the sign-in page and keeps the query', async ({ page }) => {
    await page.route('**/api/Me', (route) => route.fulfill({ status: 401, json: {} }))
    await page.route('**/api/ServiceChange/Stream', (route) =>
      route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
    )
    await page.goto('/login?redirect=%2Fcases')

    await expect(page).toHaveURL(/^[^?]*\/\?redirect=(%2F|\/)cases$/)
    await expect(page.getByLabel('User name')).toBeVisible()
  })

  test('a protected page sends an unauthenticated visitor to sign-in with the way back', async ({
    page,
  }) => {
    await page.route('**/api/Me', (route) => route.fulfill({ status: 401, json: {} }))
    await page.goto('/graph')

    await expect(page).toHaveURL(/redirect=(%2F|\/)graph/)
    await expect(page.getByLabel('User name')).toBeVisible()
  })
})
