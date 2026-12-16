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
import { setLanguage, setTheme, settleAnimations } from './support'

const me = {
  userName: 'alex',
  landlord: false,
  permissions: [],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const registry = {
  id: 5,
  guid: 'reg-guid',
  name: 'Sales overview',
  columns: 2,
  columnWidth: 400,
  rowHeight: 260,
}

const parameters = [
  { id: 11, name: 'Region', dataTypeId: 1, defaultValue: 'North', required: true },
  { id: 12, name: 'Since', dataTypeId: 4, defaultValue: '7', required: false },
  { id: 13, name: 'Include refunds', dataTypeId: 5, defaultValue: '0', required: false },
]

const tiles = [
  { id: 21, name: 'Totals', columnSpan: 1, rowSpan: 1, priority: 2 },
  { id: 22, name: 'Table', columnSpan: 2, rowSpan: 1, priority: 1 },
]

const svg =
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 40" role="img" aria-label="Totals chart"><rect width="100" height="40"/></svg>'

const card = (id: number, overrides: Record<string, unknown> = {}) => ({
  id,
  guid: '00000000-0000-0000-0000-000000000000',
  name: id === 21 ? 'Totals' : 'Table',
  columnSpan: 1,
  rowSpan: 1,
  priority: 0,
  stateId: 1,
  message: null,
  rowCount: 2,
  truncated: false,
  executionMilliseconds: 4,
  display: id === 21 ? { kindId: 2, markupKindId: 1, markup: svg } : null,
  grid:
    id === 22
      ? {
          columns: [
            { name: 'region', ordinal: 1, dataTypeId: 1 },
            { name: 'total', ordinal: 2, dataTypeId: 3 },
          ],
          rows: [
            ['North', 10.5],
            ['South', 20],
          ],
        }
      : null,
  style: { modeId: 1, version: 'v1', css: null },
  ...overrides,
})

interface Options {
  permissions?: number[]
  noParameters?: boolean
  registryStatus?: number
  failTile?: number
  noTiles?: boolean
}

async function stub(page: Page, calls: string[] = [], options: Options = {}) {
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, permissions: options.permissions ?? [28] } }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/VisualisationRegistry/Summary', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/VisualisationRegistry/GetByShowInDirectory', (route) =>
    route.fulfill({
      json: [{ id: 5, guid: 'reg-guid', name: 'Sales overview', contextKindId: 1 }],
    }),
  )
  await page.route('**/api/VisualisationRegistry/GetByGuidActiveOnly/*', (route) =>
    options.registryStatus
      ? route.fulfill({ status: options.registryStatus, body: '' })
      : route.fulfill({ json: registry }),
  )
  await page.route(
    '**/api/VisualisationRegistryParameter/ByVisualisationRegistryIdActiveOnly/5',
    (route) => route.fulfill({ json: options.noParameters ? [] : parameters }),
  )
  await page.route(
    '**/api/VisualisationRegistryDatasource/ByVisualisationRegistryIdActiveOnly/5',
    (route) => route.fulfill({ json: options.noTiles ? [] : tiles }),
  )
  await page.route('**/api/VisualisationRegistryDatasource/*/Card', (route) => {
    const id = Number(new URL(route.request().url()).pathname.split('/').slice(-2)[0])

    calls.push(`Card ${id} ${route.request().postData() ?? ''}`)

    if (options.failTile === id) return route.fulfill({ status: 500, body: '' })

    return route.fulfill({ json: card(id) })
  })
}

async function open(page: Page) {
  await page.goto('/visualisation/reg-guid')
}

async function stubTileWorkspace(page: Page) {
  await page.route('**/api/VisualisationRegistryDatasource/CheckSql', (route) =>
    route.fulfill({ json: { valid: true, findings: [] } }),
  )
  await page.route('**/api/VisualisationRegistryDatasource/Preview', (route) =>
    route.fulfill({ status: 200, json: { id: 0, stateId: 2, message: null, rowCount: 0 } }),
  )
  await page.route('**/api/VisualisationRegistryDatasource/ChartKinds', (route) =>
    route.fulfill({ json: [] }),
  )
  await page.route('**/api/VisualisationRegistryDatasource/Introspect', (route) =>
    route.fulfill({
      json: {
        valid: true,
        columns: [],
        error: null,
        kinds: [],
        resolvedMapping: [],
        mappingError: null,
        templateError: null,
      },
    }),
  )
  for (const id of [21, 22])
    await page.route(`**/api/VisualisationRegistryDatasource/${id}`, (route) =>
      route.fulfill({
        json: {
          id,
          guid: `guid-${id}`,
          version: 3,
          name: 'Tile',
          command: 'select 1',
          displayKindId: 0,
          includeGrid: true,
          mapping: [],
          templateText: null,
          locked: false,
        },
      }),
    )
}

test.describe('visualisation dashboard', () => {
  test('sends the typed parameters as strings with a date as an instant and a flag as 1 or 0', async ({
    page,
  }) => {
    const calls: string[] = []

    await stub(page, calls)
    await open(page)
    await expect.poll(() => calls.length).toBe(2)

    calls.length = 0

    await page.getByTestId('parameter-11').fill('South')
    await page.getByTestId('parameter-13').check()
    await page.getByTestId('visualisation-run').click()

    await expect.poll(() => calls.length).toBe(2)

    const body = JSON.parse(calls[0]!.replace(/^Card \d+ /, ''))

    expect(body.parameters).toHaveLength(3)
    expect(body.parameters[0]).toEqual({ id: 11, value: 'South' })
    expect(body.parameters[1].value).toMatch(/^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}Z$/)
    expect(body.parameters[2]).toEqual({ id: 13, value: '1' })
    expect(body.width).toBeGreaterThan(0)
    expect(body.height).toBeGreaterThan(0)
  })

  test('refuses to run while a required parameter is blank', async ({ page }) => {
    const calls: string[] = []

    await stub(page, calls)
    await open(page)
    await expect.poll(() => calls.length).toBe(2)
    await page.getByTestId('parameter-11').fill('')

    const before = calls.length

    await page.getByTestId('visualisation-run').click()

    await expect(page.getByTestId('parameter-11-missing')).toBeVisible()
    expect(calls).toHaveLength(before)
  })

  test('runs at once when there are no parameters', async ({ page }) => {
    const calls: string[] = []

    await stub(page, calls, { noParameters: true })
    await open(page)

    await expect(page.getByTestId('visualisation-parameters')).toHaveCount(0)
    await expect(page.getByTestId('tile-21')).toBeVisible()
    await expect.poll(() => calls.length).toBe(2)
  })

  test('says so when the visualisation is missing or not permitted', async ({ page }) => {
    await stub(page, [], { registryStatus: 404 })
    await open(page)

    await expect(page.getByTestId('dashboard-unavailable')).toContainText('could not be found')
  })

  test('says so when the server answers an inactive or unallocated registry with an empty body', async ({
    page,
  }) => {
    await stub(page, [], { registryStatus: 200 })
    await open(page)

    await expect(page.getByTestId('dashboard-unavailable')).toContainText('could not be found')
  })

  test('says so when there are no active datasources', async ({ page }) => {
    await stub(page, [], { noParameters: true, noTiles: true })
    await open(page)

    await expect(page.getByTestId('dashboard-empty')).toBeVisible()
  })
})

test.describe('visualisation pages', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('lists the directory and opens a visualisation from it', async ({ page }) => {
    await stub(page, [], { noParameters: true })
    await page.goto('/visualisation')

    await expect(page.getByTestId('directory-list')).toContainText('Sales overview')

    await page
      .getByRole('row', { name: /Sales overview/ })
      .getByRole('button', { name: 'Open' })
      .click()

    await expect(page).toHaveURL(/\/visualisation\/reg-guid$/)
    await expect(page.getByTestId('beat-dashboard-reg-guid')).toContainText('Sales overview')
    await expect(page.getByTestId('tile-21')).toBeVisible()
  })

  test('fills the parameters from the address by name', async ({ page }) => {
    const calls: string[] = []

    await stub(page, calls)
    await page.goto('/visualisation/reg-guid?Region=West')

    await expect(page.getByTestId('parameter-11')).toHaveValue('West')
  })

  test('says so when the directory is empty', async ({ page }) => {
    await stub(page)
    await page.route('**/api/VisualisationRegistry/Summary', (route) => route.fulfill({ json: [] }))
    await page.route('**/api/VisualisationRegistry/GetByShowInDirectory', (route) =>
      route.fulfill({ json: [] }),
    )
    await page.goto('/visualisation')

    await expect(page.getByTestId('directory-empty')).toBeVisible()
  })

  test('is in the menu and leads to the directory', async ({ page }) => {
    await stub(page, [], { permissions: [28], noParameters: true })
    await page.goto('/visualisation/reg-guid')
    await page
      .getByRole('navigation', { name: 'Main navigation' })
      .getByRole('link', { name: 'Visualisation' })
      .click()

    await expect(page).toHaveURL(/\/visualisation$/)
  })
})

test.describe('visualisation dashboard accessibility', () => {
  for (const theme of ['light', 'dark'] as const) {
    test(`has no violations in the ${theme} theme`, async ({ page }) => {
      await stub(page)
      await open(page)
      await page.getByTestId('account-button').click()
      await setTheme(page, theme)
      await page.keyboard.press('Escape')
      await page.getByTestId('visualisation-run').click()
      await expect(page.getByTestId('tile-22').getByText('North')).toBeVisible()
      await settleAnimations(page)

      const results = await new AxeBuilder({ page })
        .include('[data-testid="visualisation-dashboard"]')
        .analyze()

      expect(
        results.violations.map(
          (v) => `${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90)).join(' | ')}`,
        ),
      ).toEqual([])
    })
  }

  test('has no violations in Arabic', async ({ page }) => {
    await stub(page)
    await open(page)
    await page.getByTestId('account-button').click()
    await setLanguage(page, 'ar')
    await page.keyboard.press('Escape')
    await page.getByTestId('visualisation-run').click()
    await expect(page.getByTestId('tile-22')).toBeVisible()
    await settleAnimations(page)

    const results = await new AxeBuilder({ page })
      .include('[data-testid="visualisation-dashboard"]')
      .analyze()

    expect(
      results.violations.map(
        (v) => `${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90)).join(' | ')}`,
      ),
    ).toEqual([])
  })
})

test.describe('visualisation layout editor', () => {
  async function openEditor(page: Page, layouts: unknown[] = []) {
    await stub(page, [], { permissions: [28, 32, 33, 65], noParameters: true })
    await page.route(
      '**/api/VisualisationRegistryDatasource/ByVisualisationRegistryIdActiveOnly/5',
      (route) =>
        route.fulfill({
          json: tiles.map((tile) => ({ ...tile, version: 3, locked: false })),
        }),
    )
    await page.route('**/api/VisualisationRegistryDatasource/Layout', (route) => {
      layouts.push(route.request().postDataJSON())

      return route.fulfill({
        json: {
          visualisationRegistryId: 5,
          tiles: [
            { id: 21, version: 4 },
            { id: 22, version: 4 },
          ],
        },
      })
    })
    await open(page)
    await page.getByTestId('dashboard-edit').click()
    await expect(page.getByTestId('dashboard-canvas-grid')).toBeVisible()
  }

  test('puts Full screen, Print and Edit in the dashboard beat header, and none while arranging', async ({
    page,
  }) => {
    await openEditor(page)

    const header = page.getByTestId('beat-actions-dashboard-reg-guid')

    await expect(header.getByTestId('dashboard-edit')).toHaveCount(0)
    await expect(header.locator('button')).toHaveCount(0)

    await page.getByTestId('dashboard-canvas-done').click()
    await expect(header.getByTestId('dashboard-present')).toBeVisible()
    await expect(header.getByTestId('dashboard-print')).toBeVisible()
    await expect(header.getByTestId('dashboard-edit')).toBeVisible()
    await expect(page.getByTestId('visualisation-dashboard')).toHaveCSS(
      'background-color',
      'rgba(0, 0, 0, 0)',
    )
  })

  test('offers arranging only to someone who may write datasources', async ({ page }) => {
    await stub(page, [], { permissions: [28], noParameters: true })
    await open(page)
    await expect(page.getByTestId('tile-22')).toBeVisible()
    await expect(page.getByTestId('dashboard-edit')).toHaveCount(0)
  })

  test('drags a tile to a new cell and saves every tile in one request', async ({ page }) => {
    const layouts: unknown[] = []

    await page.setViewportSize({ width: 1280, height: 2200 })
    await openEditor(page, layouts)

    const handle = page.getByTestId('canvas-move-21')
    const box = (await handle.boundingBox())!
    const grid = (await page.getByTestId('dashboard-canvas-grid').boundingBox())!
    const pitchY = 260 + 12

    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2)
    await page.mouse.down()
    await page.mouse.move(box.x + box.width / 2 + 5, box.y + box.height / 2 + pitchY * 2, {
      steps: 6,
    })
    await page.mouse.up()

    await expect(page.getByTestId('unsaved-dashboard-reg-guid')).toBeVisible()
    expect(grid.width).toBeGreaterThan(0)

    await page.getByTestId('dashboard-canvas-save').click()
    await expect(page.getByTestId('dashboard-canvas-saved')).toBeVisible()

    expect(layouts).toHaveLength(1)

    const sent = layouts[0] as { visualisationRegistryId: number; tiles: Record<string, number>[] }

    expect(sent.visualisationRegistryId).toBe(5)
    expect(sent.tiles.map((t) => t.id).sort()).toEqual([21, 22])
    expect(sent.tiles.every((t) => t.version === 3 && t.columnStart > 0 && t.rowStart > 0)).toBe(
      true,
    )
    expect(sent.tiles.find((t) => t.id === 21)!.rowStart).toBeGreaterThanOrEqual(3)
  })

  test('moves and resizes a focused tile with the keyboard', async ({ page }) => {
    await openEditor(page)

    const tile = page.getByTestId('canvas-tile-21')

    await tile.focus()
    await page.keyboard.press('ArrowDown')
    await expect(tile).toHaveCSS('grid-row-start', '3')
    await page.keyboard.press('Shift+ArrowRight')
    await expect(page.getByTestId('dashboard-canvas-announce')).toContainText('2 columns')
  })

  test('is still arranging after a trip to a tile beat and back through the spine', async ({
    page,
  }) => {
    await stubTileWorkspace(page)
    await openEditor(page)

    await page.getByTestId('canvas-edit-21').click()
    await expect(page).toHaveURL(/path=tile%3A21|path=tile:21/)
    await expect(page.getByTestId('dashboard-canvas-grid')).toHaveCount(0)

    await page.getByTestId('receipt-dashboard-reg-guid').click()
    await expect(page.getByTestId('dashboard-canvas-grid')).toBeVisible()
  })

  test('is still arranging after the browser goes back from a tile beat', async ({ page }) => {
    await stubTileWorkspace(page)
    await openEditor(page)

    await page.getByTestId('canvas-edit-21').click()
    await expect(page).toHaveURL(/path=tile/)
    await page.goBack()
    await expect(page.getByTestId('dashboard-canvas-grid')).toBeVisible()
  })

  test('asks once before an unsaved arrangement is left for a tile, and keeps it on no', async ({
    page,
  }) => {
    await stubTileWorkspace(page)
    await openEditor(page)

    await page.getByTestId('canvas-tile-21').focus()
    await page.keyboard.press('ArrowDown')
    await expect(page.getByTestId('unsaved-dashboard-reg-guid')).toBeVisible()

    await page.getByTestId('canvas-edit-22').click()
    await expect(page.getByTestId('confirm-host-dialog')).toBeVisible()
    await page.getByTestId('confirm-host-cancel').click()
    await expect(page.getByTestId('unsaved-dashboard-reg-guid')).toBeVisible()
    await expect(page).not.toHaveURL(/path=tile/)

    await page.getByTestId('canvas-edit-22').click()
    await page.getByTestId('confirm-host-confirm').click()
    await expect(page).toHaveURL(/path=tile/)
    await expect(page.getByTestId('confirm-host-dialog')).toBeHidden()

    await page.getByTestId('receipt-dashboard-reg-guid').click()
    await expect(page.getByTestId('dashboard-canvas-grid')).toBeVisible()
    await expect(page.getByTestId('unsaved-dashboard-reg-guid')).toHaveCount(0)
  })

  test('has no accessibility violations while arranging', async ({ page }) => {
    await openEditor(page)
    await settleAnimations(page)

    const results = await new AxeBuilder({ page })
      .include('[data-testid="dashboard-canvas"]')
      .analyze()

    expect(
      results.violations.map(
        (v) => `${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90)).join(' | ')}`,
      ),
    ).toEqual([])
  })

  test('adds a tile and duplicates one, grants no roles to either, and saves them placed', async ({
    page,
  }) => {
    const layouts: unknown[] = []
    const created: Record<string, unknown>[] = []
    const grants: string[] = []

    page.on('request', (request) => {
      if (/\/api\/\w*Role(\/|$|\?)/.test(new URL(request.url()).pathname))
        grants.push(request.url())
    })
    await page.route('**/api/VisualisationRegistryDatasource', (route) => {
      if (route.request().method() !== 'POST') return route.fallback()

      created.push(route.request().postDataJSON())

      const id = 90 + created.length

      return route.fulfill({
        json: {
          id,
          guid: `guid-${id}`,
          name: String((created.at(-1) as { name: string }).name),
          columnSpan: 4,
          rowSpan: 2,
          priority: 100,
          version: 1,
        },
      })
    })
    await page.route('**/api/VisualisationRegistryDatasource/21', (route) =>
      route.fulfill({
        json: { id: 21, guid: 'guid-21', version: 3, name: 'Tile', command: 'select 1' },
      }),
    )

    await openEditor(page, layouts)

    await page.getByTestId('dashboard-canvas-add').click()
    await expect(page.getByTestId('canvas-tile-91')).toBeVisible()
    await page.getByTestId('canvas-duplicate-21').click()
    await expect(page.getByTestId('canvas-tile-92')).toBeVisible()

    expect(grants).toEqual([])
    expect(created[1]).not.toHaveProperty('guid')
    await expect(page.getByTestId('unsaved-dashboard-reg-guid')).toBeVisible()
  })

  test('edits a tile in the drawer, saves it and keeps the unsaved arrangement', async ({
    page,
  }) => {
    const updates: Record<string, unknown>[] = []

    await page.route('**/api/VisualisationRegistryDatasource/CheckSql', (route) =>
      route.fulfill({ json: { valid: true, findings: [] } }),
    )
    await page.route('**/api/VisualisationRegistryDatasource/Preview', (route) =>
      route.fulfill({ status: 200, json: { id: 0, stateId: 2, message: null, rowCount: 0 } }),
    )
    await page.route('**/api/VisualisationRegistryDatasource/ChartKinds', (route) =>
      route.fulfill({ json: [] }),
    )
    await page.route('**/api/VisualisationRegistryDatasource/Introspect', (route) =>
      route.fulfill({
        json: {
          valid: true,
          columns: [{ name: 'region', ordinal: 1, dataTypeName: 'text', dataTypeId: 1 }],
          error: null,
          kinds: [],
          resolvedMapping: [],
          mappingError: null,
          templateError: null,
        },
      }),
    )
    await page.route('**/api/VisualisationRegistryDatasource/21', (route) =>
      route.fulfill({
        json: {
          id: 21,
          guid: 'guid-21',
          version: 3,
          name: 'Tile',
          command: 'select 1',
          displayKindId: 0,
          includeGrid: true,
          mapping: [],
          templateText: null,
          locked: false,
        },
      }),
    )
    await page.route('**/api/VisualisationRegistryDatasource', (route) => {
      if (route.request().method() !== 'PUT') return route.fallback()

      updates.push(route.request().postDataJSON())

      return route.fulfill({ json: { id: 21, name: 'Renamed', version: 4 } })
    })

    await openEditor(page)
    await page.getByTestId('canvas-edit-21').click()
    await expect(page).toHaveURL(/path=tile(%3A|:)21/)
    await expect(page.getByTestId('tile-workspace')).toBeVisible()
    await expect(page.getByTestId('tile-workspace-save')).toBeDisabled()

    await page.getByTestId('tile-workspace-name').fill('Renamed')
    await expect(page.getByTestId('tile-workspace-save')).toBeEnabled()
    await page.getByTestId('tile-workspace-save').click()

    await expect(page.getByTestId('tile-workspace')).toHaveCount(0)
    await expect(page).not.toHaveURL(/path=/)
    expect(updates).toHaveLength(1)
    expect(updates[0]).toMatchObject({ id: 21, version: 3, name: 'Renamed', command: 'select 1' })
  })

  test('previews the saved arrangement at phone width and returns to arranging', async ({
    page,
  }) => {
    await openEditor(page)
    await page.getByTestId('dashboard-view-phone').click()

    const frame = page.getByTestId('dashboard-view-frame')

    await expect(frame).toBeVisible()
    expect((await frame.boundingBox())!.width).toBeLessThanOrEqual(24 * 16 + 1)
    await expect(page.getByTestId('dashboard-canvas-grid')).toBeHidden()

    await page.getByTestId('dashboard-view-edit').click()
    await expect(page.getByTestId('dashboard-canvas-grid')).toBeVisible()
  })

  test('undoes a keyboard move and shows the parameters', async ({ page }) => {
    await openEditor(page)
    await expect(page.getByTestId('visualisation-parameters')).toBeVisible()
    await expect(page.getByTestId('param-add')).toBeVisible()

    const tile = page.getByTestId('canvas-tile-21')
    const before = await tile.evaluate((element) => (element as HTMLElement).style.gridRow)

    await tile.focus()
    await page.keyboard.press('ArrowDown')
    await expect(page.getByTestId('unsaved-dashboard-reg-guid')).toBeVisible()
    await page.keyboard.press('Control+z')
    await expect(page.getByTestId('unsaved-dashboard-reg-guid')).toHaveCount(0)
    expect(await tile.evaluate((element) => (element as HTMLElement).style.gridRow)).toBe(before)
  })

  test('arranges a blank dashboard that has a required parameter, without running it first', async ({
    page,
  }) => {
    await stub(page, [], { permissions: [28, 32, 33, 65] })
    await page.route(
      '**/api/VisualisationRegistryDatasource/ByVisualisationRegistryIdActiveOnly/5',
      (route) => route.fulfill({ json: [] }),
    )
    await open(page)
    await page.getByTestId('dashboard-edit').click()
    await expect(page.getByTestId('dashboard-canvas-grid')).toBeVisible()
    await expect(page.getByTestId('dashboard-canvas-blank')).toBeVisible()
    await expect(page.getByTestId('dashboard-canvas-add')).toBeEnabled()
  })
})

test.describe('visualisation parameter editor', () => {
  interface Writes {
    posts: Record<string, unknown>[]
    puts: Record<string, unknown>[]
    deletes: string[]
  }

  const declared = () => [
    {
      id: 11,
      name: 'Region',
      dataTypeId: 1,
      defaultValue: 'North',
      required: true,
      version: 2,
      visualisationRegistryId: 5,
      active: true,
      locked: false,
      description: null,
    },
    {
      id: 12,
      name: 'Since',
      dataTypeId: 4,
      defaultValue: '7',
      required: false,
      version: 1,
      visualisationRegistryId: 5,
      active: true,
      locked: false,
      description: null,
    },
  ]

  const editorTiles = [
    {
      id: 21,
      name: 'Totals',
      columnSpan: 1,
      rowSpan: 1,
      priority: 2,
      version: 3,
      locked: false,
      command: 'select @Region, @channel',
    },
    {
      id: 22,
      name: 'Table',
      columnSpan: 2,
      rowSpan: 1,
      priority: 1,
      version: 3,
      locked: true,
      command: 'select @Since',
    },
  ]

  async function arrange(page: Page, options: { refusePut?: string } = {}): Promise<Writes> {
    const writes: Writes = { posts: [], puts: [], deletes: [] }
    let current: Record<string, unknown>[] = declared()

    await stub(page, [], { permissions: [28, 32, 33, 65] })
    await page.route(
      '**/api/VisualisationRegistryParameter/ByVisualisationRegistryIdActiveOnly/5',
      (route) => route.fulfill({ json: current }),
    )
    await page.route(
      '**/api/VisualisationRegistryDatasource/ByVisualisationRegistryIdActiveOnly/5',
      (route) => route.fulfill({ json: editorTiles }),
    )
    await page.route('**/api/VisualisationRegistryParameter', (route) => {
      const body = route.request().postDataJSON() as Record<string, unknown>

      if (route.request().method() === 'POST') {
        writes.posts.push(body)
        const saved = { ...body, id: 30 + writes.posts.length, version: 1 }

        current = [...current, saved]

        return route.fulfill({ json: saved })
      }

      writes.puts.push(body)

      if (options.refusePut)
        return route.fulfill({
          status: 400,
          json: { errors: [{ propertyName: 'Name', errorMessage: options.refusePut }] },
        })

      const saved = { ...body, version: Number(body.version) + 1 }

      current = current.map((entry) => (entry.id === body.id ? saved : entry))

      return route.fulfill({ json: saved })
    })
    await page.route('**/api/VisualisationRegistryParameter/1*', (route) => {
      if (route.request().method() !== 'DELETE') return route.fallback()

      const id = Number(new URL(route.request().url()).pathname.split('/').pop())

      writes.deletes.push(String(id))
      current = current.filter((entry) => entry.id !== id)

      return route.fulfill({ status: 204, body: '' })
    })
    await open(page)
    await page.getByTestId('dashboard-edit').click()
    await expect(page.getByTestId('dashboard-canvas-grid')).toBeVisible()

    return writes
  }

  test('adds a parameter inline, saying how its name will be stored', async ({ page }) => {
    const writes = await arrange(page)

    await page.getByTestId('param-add').click()
    await expect(page.getByTestId('param-editor-new')).toBeVisible()
    await expect(page.getByTestId('visualisation-run')).not.toHaveClass(/btn-primary/)

    await page.getByTestId('param-name').fill('top n')
    await expect(page.getByTestId('param-saved-as')).toContainText('top_n')
    await page.getByTestId('param-type').selectOption('2')
    await page.getByTestId('param-default').fill('10')
    await page.getByTestId('param-save').click()

    await expect(page.getByTestId('param-editor-new')).toHaveCount(0)
    expect(writes.posts).toEqual([
      expect.objectContaining({
        id: 0,
        visualisationRegistryId: 5,
        name: 'top n',
        dataTypeId: 2,
        defaultValue: '10',
        active: true,
      }),
    ])
    await expect(page.getByTestId('param-edit-31')).toBeVisible()
  })

  test('declares a name a tile uses with its type guessed', async ({ page }) => {
    const writes = await arrange(page)

    await expect(page.getByTestId('param-usage-12')).toContainText('used by 1')
    await page.getByTestId('param-declare-channel').click()
    await expect(page.getByTestId('param-name')).toHaveValue('channel')
    await page.getByTestId('param-save').click()

    await expect(page.getByTestId('param-declare-channel')).toHaveCount(0)
    expect(writes.posts[0]).toMatchObject({ name: 'channel', dataTypeId: 1, defaultValue: null })
  })

  test('renames a parameter, telling which tiles change, and sends the version', async ({
    page,
  }) => {
    const writes = await arrange(page)

    await page.getByTestId('param-edit-11').click()
    await page.getByTestId('param-name').fill('Area')
    await expect(page.getByTestId('param-rename-effect')).toContainText('1 tile uses this name')
    await expect(page.getByTestId('unsaved-dashboard-reg-guid')).toBeVisible()
    await page.getByTestId('param-save').click()

    await expect(page.getByTestId('param-editor-11')).toHaveCount(0)
    expect(writes.puts).toEqual([
      expect.objectContaining({ id: 11, version: 2, name: 'Area', defaultValue: 'North' }),
    ])
  })

  test('shows the server refusal of a rename under the name', async ({ page }) => {
    await arrange(page, { refusePut: 'The tile Totals already uses @Area without declaring it.' })

    await page.getByTestId('param-edit-11').click()
    await page.getByTestId('param-name').fill('Area')
    await page.getByTestId('param-save').click()

    await expect(page.getByTestId('param-name-error')).toContainText('The tile Totals already uses')
    await expect(page.getByTestId('param-name')).toHaveAttribute('aria-invalid', 'true')
    await expect(page.getByTestId('param-editor-11')).toBeVisible()
  })

  test('disables the name of a parameter a locked tile uses, naming the tile', async ({ page }) => {
    const writes = await arrange(page)

    await page.getByTestId('param-edit-12').click()
    await expect(page.getByTestId('param-name')).toBeDisabled()
    await expect(page.getByTestId('param-name-locked')).toContainText('Table')

    await page.getByTestId('param-default').fill('30')
    await page.getByTestId('param-save').click()
    await expect(page.getByTestId('param-editor-12')).toHaveCount(0)
    expect(writes.puts[0]).toMatchObject({ id: 12, name: 'Since', defaultValue: '30' })
  })

  test('deletes a parameter through the confirm dialog', async ({ page }) => {
    const writes = await arrange(page)

    await page.getByTestId('param-edit-11').click()
    await page.getByTestId('param-delete').click()
    await expect(page.getByTestId('param-delete-dialog')).toBeVisible()
    await page.getByTestId('param-delete-confirm').click()

    await expect(page.getByTestId('param-edit-11')).toHaveCount(0)
    expect(writes.deletes).toEqual(['11'])
  })

  test('asks before an unsaved draft is left for a tile and keeps the draft for the return', async ({
    page,
  }) => {
    await stubTileWorkspace(page)
    await arrange(page)

    await page.getByTestId('param-edit-11').click()
    await page.getByTestId('param-name').fill('Area')

    await page.getByTestId('canvas-edit-21').click()
    await expect(page.getByTestId('confirm-host-dialog')).toBeVisible()
    await page.getByTestId('confirm-host-cancel').click()
    await expect(page).not.toHaveURL(/path=tile/)

    await page.getByTestId('canvas-edit-21').click()
    await page.getByTestId('confirm-host-confirm').click()
    await expect(page).toHaveURL(/path=tile/)

    await page.goBack()
    await expect(page.getByTestId('param-editor-11')).toBeVisible()
    await expect(page.getByTestId('param-name')).toHaveValue('Area')
  })

  async function dress(page: Page, look: 'light' | 'dark' | 'ar'): Promise<void> {
    if (look === 'light') return

    await page.getByTestId('account-button').click()

    if (look === 'dark') await setTheme(page, 'dark')
    else await setLanguage(page, 'ar')

    await page.keyboard.press('Escape')
  }

  for (const look of ['light', 'dark', 'ar'] as const) {
    test(`has no accessibility violations with the editor open (${look})`, async ({ page }) => {
      await arrange(page)

      await dress(page, look)

      await page.getByTestId('param-edit-11').click()
      await page.getByTestId('param-name').fill('Area code')
      await expect(page.getByTestId('param-saved-as')).toBeVisible()
      await settleAnimations(page)

      const results = await new AxeBuilder({ page })
        .include('[data-testid="visualisation-parameters"]')
        .analyze()

      expect(
        results.violations.map(
          (v) => `${v.id}: ${v.nodes.map((n) => n.html.slice(0, 90)).join(' | ')}`,
        ),
      ).toEqual([])
    })
  }
})
