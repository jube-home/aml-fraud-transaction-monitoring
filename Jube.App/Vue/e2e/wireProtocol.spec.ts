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
import { modelOf, stubFormModels } from './formModels'
import { setLanguage } from './support'
import { counter, fulfilPacked, stubSchema } from './wireStub'

const me = {
  userName: 'alex',
  landlord: true,
  permissions: [6, 34, 35, 36, 40, 60],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const areas = ['UserLogin', 'UserLogout', 'Third']
const tag = 'Jube.Tag'
const counterPath = '/api/OpenTelemetryLogCounter'

function schemaOf(hash: string, order: string[]) {
  const types: Record<string, string> = { id: 'int', name: 'string', version: 'int' }

  return {
    hash,
    modeId: 3,
    types: {
      [tag]: { fields: order.map((name, index) => ({ index, name, type: types[name] })) },
    },
    routes: [{ method: 'POST', template: 'api/OpenTelemetryLogCounter', shape: tag }],
  }
}

const schemaA = schemaOf('A', ['id', 'name', 'version'])
const schemaB = schemaOf('B', ['name', 'id', 'version'])

function gridModel(area: string) {
  const column = (field: string, type: string, format: string, order: number) => ({
    field,
    title: field,
    description: '',
    type,
    format,
    unit: null,
    order,
    sortable: true,
    hidden: false,
    numerator: null,
    denominator: null,
  })

  return {
    area,
    endpoint: `/api/${area}`,
    title: area,
    snapshot: false,
    sortField: 'createdDate',
    sortDirection: 'desc',
    take: 2000,
    timeField: 'createdDate',
    windowMinutes: 60,
    search: null,
    filters: [],
    columns: [
      column('createdDate', 'datetime', 'dateTime', 10),
      column('createdUser', 'string', 'text', 20),
    ],
  }
}

interface Scene {
  schema: object | number
  held: boolean
  signedOut: boolean
  failing: Set<string>
  packHeld?: Promise<void>
}

async function stub(page: Page): Promise<Scene> {
  const scene: Scene = { schema: schemaA, held: false, signedOut: false, failing: new Set() }

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await stubFormModels(page, [
    modelOf({
      area: 'RoleRegistry',
      keys: { id: 'id', parent: null, naturalKey: 'name' },
      fields: [{ name: 'active', type: 'boolean' }],
    }),
    modelOf({
      area: 'UserRegistry',
      keys: { id: 'id', parent: 'roleRegistryGuid', naturalKey: 'name' },
    }),
    modelOf({
      area: 'OpenTelemetryLogCounter',
      keys: { id: 'id', parent: null, naturalKey: 'name' },
      fields: [{ name: 'name', type: 'string' }],
      listColumns: [
        {
          field: 'name',
          title: 'Name',
          order: 10,
          sortable: true,
          filterable: true,
          hidden: false,
        },
      ],
    }),
  ])
  await page.route('**/api/Me', (route) =>
    scene.signedOut ? route.fulfill({ status: 401, json: {} }) : route.fulfill({ json: me }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/Authentication/Logout', (route) => {
    scene.signedOut = true

    return route.fulfill({ status: 204 })
  })
  await page.route('**/api/Authentication/Methods', (route) =>
    route.fulfill({ json: { negotiate: false, oauth: false } }),
  )
  await page.route('**/api/PlatformHold/Status', (route) =>
    route.fulfill({ json: { held: scene.held } }),
  )
  await page.route(/\/api\/PlatformHold$/, (route) =>
    route.fulfill({
      json: {
        held: scene.held,
        reason: null,
        version: 1,
        updatedDate: '2026-12-01T09:00:00Z',
        updatedUser: 'alex',
        nodes: [],
      },
    }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )

  for (const list of [
    'EntityAnalysisModel',
    'RoleRegistry',
    'UserRegistry',
    'PermissionSpecification',
  ])
    await page.route(`**/api/${list}`, (route) => route.fulfill({ json: [] }))

  await page.route('**/api/RoleRegistryPermission**', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/TenantRegistry', (route) =>
    route.fulfill({ json: [{ id: 1, name: 'Acme Bank' }] }),
  )
  await page.route('**/api/OpenTelemetryLogCounter', (route) =>
    route.request().method() === 'GET'
      ? route.fulfill({ json: [{ id: 7, name: 'alpha', version: 1 }] })
      : route.fulfill({ json: { id: 9, name: 'bravo', version: 1 } }),
  )
  await page.route('**/api/OpenTelemetryLogCounter/*', (route) =>
    route.fulfill({ json: { id: 9, name: 'bravo', version: 1 } }),
  )
  await page.route('**/api/GridModel/*', async (route) => {
    const area = new URL(route.request().url()).pathname.split('/').pop()!

    if (area === 'All') await scene.packHeld

    if (scene.signedOut) return route.fulfill({ status: 401, json: {} })

    if (scene.failing.delete(area)) return route.fulfill({ status: 500, json: {} })

    return route.fulfill({ json: area === 'All' ? areas.map(gridModel) : gridModel(area) })
  })

  for (const area of ['UserLogin', 'UserLogout'])
    await page.route(`**/api/${area}?**`, (route) =>
      route.fulfill({
        json: {
          rows: [{ createdDate: '2026-10-21T09:00:00Z', createdUser: 'sam' }],
          total: 1,
          statistics: { columns: {} },
        },
      }),
    )

  await stubSchema(page, () => scene.schema)

  return scene
}

function modelRequests(requests: ReturnType<typeof counter>) {
  return {
    schema: requests.count('/api/WireSchema'),
    forms: requests.count('/api/FormModel'),
    list: requests.count('/api/GridModel'),
    pack: requests.count('/api/GridModel/All'),
    areas: areas.map((area) => requests.count(`/api/GridModel/${area}`)),
  }
}

const once = { schema: 1, forms: 1, list: 0, pack: 1, areas: [0, 0, 0] }

async function shell(page: Page, requests: ReturnType<typeof counter>): Promise<void> {
  await page.goto('/models')
  await expect(page.getByTestId('account-button')).toBeVisible()
  await expect.poll(() => requests.count('/api/GridModel/All')).toBe(1)
  await requests.quiet()
}

async function toSecurity(page: Page): Promise<void> {
  const nav = page.getByRole('navigation', { name: 'Main navigation' })

  await nav
    .locator('summary')
    .filter({ hasText: /^\s*Administration\s*$/ })
    .click()
  await nav.getByRole('link', { name: 'Platform' }).click()
  await page.getByTestId('hub-open-security').click()
  await expect(page.getByTestId('hub-open-logins')).toBeVisible()
}

async function toSignIns(page: Page): Promise<void> {
  await toSecurity(page)
  await page.getByTestId('hub-open-logins').click()
  await expect(page.getByTestId('payload-grid-UserLogin')).toBeVisible()
  await expect(
    page.locator('.tabulator-col-title').filter({ hasText: 'createdUser' }),
  ).toBeVisible()
}

async function newRecord(page: Page): Promise<void> {
  await page.goto('/administration/telemetry')
  await expect(page.getByTestId('crud-panel')).toBeVisible()
  await page.getByTestId('crud-new').click()
  await page.getByTestId('field-name').fill('bravo')
}

async function signOut(page: Page): Promise<void> {
  await page.getByTestId('account-button').click()
  await page.getByRole('button', { name: 'Sign out' }).click()
}

test.describe('Wire protocol in the browser', () => {
  test.use({ viewport: { width: 1500, height: 1100 } })

  test('E-1 brings every type model down with the shell, once each', async ({ page }) => {
    await stub(page)

    const requests = counter(page)

    await shell(page, requests)

    expect(modelRequests(requests)).toEqual(once)
    await expect(page.getByTestId('payload-grid-UserLogin')).toHaveCount(0)
  })

  test('E-2 opens a grid page without asking for any model again', async ({ page }) => {
    await stub(page)

    const requests = counter(page)

    await shell(page, requests)
    await toSignIns(page)
    await requests.quiet()

    expect(requests.under('/api/GridModel').map((request) => request.path)).toEqual([
      '/api/GridModel/All',
    ])
    expect(modelRequests(requests)).toEqual(once)
  })

  test('E-3 asks once more for each after a reload', async ({ page }) => {
    await stub(page)

    const requests = counter(page)

    await shell(page, requests)
    await page.reload()
    await expect.poll(() => requests.count('/api/GridModel/All')).toBe(2)
    await requests.quiet()

    expect(modelRequests(requests)).toEqual({
      schema: 2,
      forms: 2,
      list: 0,
      pack: 2,
      areas: [0, 0, 0],
    })
  })

  test('E-4 saves after one refusal for the wire schema without showing an error', async ({
    page,
  }) => {
    const scene = await stub(page)
    const posts: (string | undefined)[] = []

    await page.route(`**${counterPath}`, (route) => {
      if (route.request().method() !== 'POST') return route.fallback()

      posts.push(route.request().headers()['x-wire-schema'])

      if (posts.length > 1) return route.fallback()

      scene.schema = schemaB

      return route.fulfill({ status: 412, headers: { 'X-Wire-Schema': 'B' } })
    })
    await newRecord(page)
    await page.getByTestId('crud-save').click()

    await expect(page.getByText('Edit Open Telemetry Log Counter')).toBeVisible()
    await expect(page.getByTestId('crud-dirty')).toHaveCount(0)
    await expect(page.locator('.toast .alert-error')).toHaveCount(0)
    expect(posts).toEqual(['A', 'B'])
  })

  test('E-5 gives up after two refusals and keeps what was typed', async ({ page }) => {
    const scene = await stub(page)
    let posts = 0

    await page.route(`**${counterPath}`, (route) => {
      if (route.request().method() !== 'POST') return route.fallback()

      posts += 1
      scene.schema = schemaB

      return route.fulfill({ status: 412, headers: { 'X-Wire-Schema': 'B' } })
    })
    const requests = counter(page)

    await newRecord(page)
    await page.getByTestId('crud-save').click()

    await expect(page.getByText(/your save was refused/)).toBeVisible()
    await expect(page.getByTestId('field-name')).toHaveValue('bravo')
    await requests.quiet()
    expect(posts).toBe(2)
  })

  test('E-6 reads a list sent under a newer schema into the right columns', async ({ page }) => {
    const scene = await stub(page)

    await page.route(`**${counterPath}`, (route) => {
      scene.schema = schemaB

      return fulfilPacked(route, `${tag}[]`, [['packed-name', 7, 1]], 'B')
    })

    const requests = counter(page)

    await page.goto('/administration/telemetry')

    await expect(page.locator('.tabulator-row')).toContainText('packed-name')
    await requests.quiet()
    expect(requests.count('/api/WireSchema')).toBe(2)
  })

  test('E-7 asks for no grid model once the user has signed out', async ({ page }) => {
    const scene = await stub(page)
    let release: () => void = () => undefined

    scene.packHeld = new Promise<void>((resolve) => {
      release = resolve
    })

    const requests = counter(page)

    await page.goto('/models')
    await expect.poll(() => requests.count('/api/GridModel/All')).toBe(1)
    await signOut(page)
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible()

    release()
    await requests.quiet()

    expect(requests.under('/api/GridModel').map((request) => request.path)).toEqual([
      '/api/GridModel/All',
    ])
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible()
    expect(await page.getByText(/session has expired|signed out/i).count()).toBeLessThanOrEqual(1)
  })

  test('E-8 stays quiet when the model pack fails to prefetch and fetches the area on use', async ({
    page,
  }) => {
    const scene = await stub(page)

    scene.failing.add('All')

    const requests = counter(page)

    await shell(page, requests)
    await expect(page.locator('.toast .alert-error')).toHaveCount(0)

    await toSignIns(page)

    expect(requests.count('/api/GridModel/UserLogin')).toBe(1)
  })

  test('E-9 asks for no type model while the platform is held', async ({ page }) => {
    const scene = await stub(page)

    scene.held = true

    const requests = counter(page)

    await page.goto('/administration/platform-hold')
    await expect(page.getByTestId('platform-hold-state')).toContainText('Held')
    await requests.quiet()

    expect(requests.count('/api/FormModel')).toBe(0)
    expect(requests.under('/api/GridModel')).toHaveLength(0)

    scene.held = false

    await expect.poll(() => requests.count('/api/GridModel/All'), { timeout: 20_000 }).toBe(1)
    expect(requests.count('/api/FormModel')).toBe(1)
  })

  test('E-10 fetches one more round for a new language and none on the way back', async ({
    page,
  }) => {
    await stub(page)

    const requests = counter(page)

    await shell(page, requests)
    await page.getByTestId('account-button').click()
    await setLanguage(page, 'ar')

    await expect.poll(() => requests.count('/api/GridModel/All')).toBe(2)
    await requests.quiet()

    const forms = requests.seen.filter((request) => request.path === '/api/FormModel')

    expect(forms.map((request) => request.headers['accept-language'])).toEqual(['en', 'ar'])

    const after = modelRequests(requests)

    await setLanguage(page, 'en')
    await requests.quiet()

    expect(modelRequests(requests)).toEqual(after)
  })

  test('E-11 lands on sign-in when the newer schema is refused to the session', async ({
    page,
  }) => {
    const scene = await stub(page)

    await page.route(`**${counterPath}`, (route) => {
      scene.schema = 401

      return fulfilPacked(route, `${tag}[]`, [['packed-name', 7, 1]], 'B')
    })
    await page.goto('/administration/telemetry')

    await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible()
  })

  test('E-12 asks for MessagePack everywhere signed in and names the layout it packs', async ({
    page,
  }) => {
    await stub(page)

    const requests = counter(page)

    await shell(page, requests)
    await toSignIns(page)
    await newRecord(page)
    await page.getByTestId('crud-save').click()
    await expect(page.getByText('Edit Open Telemetry Log Counter')).toBeVisible()

    const plain = [
      '/api/Me',
      '/api/AntiforgeryToken',
      '/api/WireSchema',
      '/api/PlatformHold/Status',
      '/api/ServiceChange/Stream',
    ]
    const unpacked = requests.seen
      .filter((request) => request.path.startsWith('/api/') && !plain.includes(request.path))
      .filter((request) => !request.headers.accept?.startsWith('application/x-msgpack'))
      .map((request) => `${request.method} ${request.path} ${request.headers.accept}`)
    const packed = requests.seen.filter(
      (request) => request.headers['content-type'] === 'application/x-msgpack',
    )

    expect(unpacked).toEqual([])
    expect(packed.length).toBeGreaterThan(0)
    expect(packed.map((request) => request.headers['x-wire-schema'])).toEqual(packed.map(() => 'A'))
  })
})
