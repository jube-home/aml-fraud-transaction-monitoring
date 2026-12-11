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
import { settleAnimations } from './support'

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

interface Scene {
  held: boolean
  version: number
  reason: string | null
  nodes: object[]
  puts: unknown[]
}

function scene(patch: Partial<Scene> = {}): Scene {
  return { held: false, version: 1, reason: null, nodes: [], puts: [], ...patch }
}

function node(instance: string, quiesced: boolean) {
  return {
    instance,
    reportedDate: '2026-11-27T10:00:00Z',
    appliedVersion: 1,
    held: true,
    invokeInFlight: quiesced ? 0 : 3,
    jobsRunning: 0,
    requestsInFlight: 0,
    quiesced,
    stopped: false,
    notResponding: false,
  }
}

async function stub(page: Page, overrides: Record<string, unknown>, state: Scene) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...base, ...overrides } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/Authentication/Methods', (route) =>
    route.fulfill({ json: { negotiate: false, oauth: false } }),
  )
  await page.route('**/api/PlatformHold/Status', (route) =>
    route.fulfill({ json: { held: state.held } }),
  )
  await page.route(/\/api\/PlatformHold$/, (route) => {
    if (route.request().method() === 'PUT') {
      const body = route.request().postDataJSON() as { held: boolean; reason: string | null }

      state.puts.push(body)
      state.held = body.held
      state.reason = body.reason
      state.version += 1
    }

    return route.fulfill({
      json: {
        held: state.held,
        reason: state.reason,
        version: state.version,
        updatedDate: '2026-11-27T09:00:00Z',
        updatedUser: 'Administrator',
        nodes: state.held ? state.nodes : [],
      },
    })
  })
}

test.describe('Platform hold', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('is denied to anyone who is not the landlord', async ({ page }) => {
    await stub(page, {}, scene())
    await page.goto('/administration/platform-hold')
    await expect(page.getByTestId('platform-hold-denied')).toBeVisible()
    await expect(page.getByTestId('platform-hold-hold')).toHaveCount(0)
  })

  test('holds with a reason, shows the nodes, says when it is safe to migrate and releases', async ({
    page,
  }) => {
    const state = scene({ nodes: [node('node-a', true), node('node-b', false)] })

    await stub(page, { landlord: true }, state)
    await page.goto('/administration/platform-hold')
    await expect(page.getByTestId('adminPlatformHold-page')).toBeVisible()
    await expect(page.getByTestId('platform-hold-state')).toContainText('Running')
    await expect(page.getByTestId('platform-hold-hold')).toBeDisabled()

    await page.getByTestId('platform-hold-reason-input').fill('Moving the database')
    await page.getByTestId('platform-hold-hold').click()

    await expect(page.getByTestId('platform-hold-state')).toContainText('Held')
    expect(state.puts[0]).toEqual({ held: true, reason: 'Moving the database', version: 1 })
    await expect(page.getByTestId('platform-hold-nodes')).toContainText('node-a')
    await expect(page.getByTestId('platform-hold-nodes')).toContainText('node-b')
    await expect(page.getByTestId('platform-hold-waiting')).toContainText('1 of 2')
    await expect(page.getByTestId('platform-hold-safe')).toHaveCount(0)

    state.nodes = [node('node-a', true), node('node-b', true)]
    await expect(page.getByTestId('platform-hold-safe')).toBeVisible({ timeout: 15000 })

    await page.getByTestId('platform-hold-release').click()
    await expect(page.getByTestId('platform-hold-state')).toContainText('Running')
    expect(state.puts[1]).toEqual({ held: false, reason: 'Moving the database', version: 2 })
  })

  test('does not count a stopped node or a node that is not responding', async ({ page }) => {
    const state = scene({
      held: true,
      reason: 'Moving the database',
      nodes: [
        node('node-a', true),
        { ...node('node-b', false), stopped: true },
        { ...node('node-c', false), notResponding: true },
      ],
    })

    await stub(page, { landlord: true }, state)
    await page.goto('/administration/platform-hold')
    await expect(page.getByTestId('platform-hold-safe')).toBeVisible()
    await expect(page.getByTestId('platform-hold-waiting')).toHaveCount(0)
    await expect(page.getByTestId('platform-hold-ignored')).toContainText('2 nodes')
    await expect(page.getByTestId('platform-hold-nodes')).toContainText('Stopped')
    await expect(page.getByTestId('platform-hold-nodes')).toContainText('Not responding')
  })

  test('cuts the menu and the header to the two pages and sign out while held', async ({
    page,
  }) => {
    await stub(
      page,
      { landlord: true, permissions: [1, 2, 3, 6, 34] },
      scene({ held: true, reason: 'Moving the database', nodes: [node('node-a', true)] }),
    )
    await page.goto('/administration/platform-hold')
    await expect(page.getByTestId('platform-hold-state')).toContainText('Held')
    await expect(page.getByTestId('menu-group-admin')).toBeVisible()
    await expect(page.getByTestId('menu-link-cases')).toHaveCount(0)
    await expect(page.getByTestId('menu-link-models')).toHaveCount(0)
    await expect(page.getByTestId('menu-link-askJooby')).toHaveCount(0)
    await expect(page.getByTestId('notifications-button')).toHaveCount(0)
    await expect(page.getByTestId('widget-launcher')).toHaveCount(0)
    await expect(page.getByTestId('palette')).toHaveCount(0)
    await expect(page.getByTestId('account-button')).toBeVisible()

    await page.goto('/administration/hubs/platform')
    await expect(page.getByTestId('hub-open-platformHold')).toBeVisible()
    await expect(page.getByTestId('hub-open-environmentSettings')).toBeVisible()
    await expect(page.getByTestId('hub-open-tenants')).toHaveCount(0)
    await expect(page.getByTestId('hub-open-performance')).toHaveCount(0)
  })

  test('sends a landlord whose page call is turned away to the platform hold page', async ({
    page,
  }) => {
    const state = scene({
      held: true,
      reason: 'Moving the database',
      nodes: [node('node-a', true)],
    })

    await stub(page, { landlord: true, permissions: [6] }, state)
    await page.route('**/api/InboundQueue/**', (route) =>
      route.fulfill({
        status: 503,
        headers: { 'X-Platform-Hold': 'true', 'Retry-After': '5', 'Cache-Control': 'no-store' },
        json: { code: 'PlatformHold', message: 'The platform is held.' },
      }),
    )
    await page.goto('/administration/queue')
    await expect(page).toHaveURL(/section:platformHold/)
    await expect(page.getByTestId('adminPlatformHold-page')).toBeVisible()
  })
})

test.describe('Maintenance page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('says the platform is in a hold state and offers sign out', async ({ page }) => {
    await stub(page, {}, scene({ held: true }))
    await page.goto('/maintenance')
    await expect(
      page.getByRole('heading', { name: 'The platform is in a hold state for maintenance' }),
    ).toBeVisible()
    await expect(page.getByTestId('maintenance-sign-out')).toBeVisible()
  })

  test('returns the user to where they were when the hold is released', async ({ page }) => {
    const state = scene({ held: true })

    await stub(page, { permissions: [34] }, state)
    await page.goto('/maintenance?redirect=/administration/hubs/platform')
    await expect(page.getByTestId('maintenance-page')).toBeVisible()

    state.held = false

    await expect(page).toHaveURL(/\/administration\/hubs\/platform$/, { timeout: 15000 })
    await expect(page.getByTestId('adminHub-page')).toBeVisible()
  })

  test('takes a signed-in user whose page call is turned away to maintenance, and back on release', async ({
    page,
  }) => {
    const state = scene({ held: true })

    await stub(page, { permissions: [6] }, state)
    await page.route('**/api/InboundQueue/**', (route) =>
      route.fulfill({
        status: 503,
        headers: { 'X-Platform-Hold': 'true' },
        json: { code: 'PlatformHold', message: 'The platform is held.' },
      }),
    )
    await page.goto('/administration/queue')
    await expect(page).toHaveURL(/\/maintenance\?redirect=/)
    await expect(page.getByTestId('maintenance-page')).toBeVisible()
  })

  test('signs out through the open endpoint', async ({ page }) => {
    await stub(page, {}, scene({ held: true }))
    await page.route('**/api/Authentication/Logout', (route) => route.fulfill({ status: 204 }))
    await page.goto('/maintenance')

    const logout = page.waitForRequest('**/api/Authentication/Logout')

    await page.getByTestId('maintenance-sign-out').click()
    await logout
    await expect(page).toHaveURL(/\/($|\?)/)
  })
})

test.describe('Sign-in page while held', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('shows the maintenance notice and still offers the sign-in', async ({ page }) => {
    await stub(page, {}, scene({ held: true }))
    await page.goto('/')
    await expect(page.getByTestId('login-platform-hold')).toBeVisible()
    await expect(page.getByTestId('login-platform-hold')).toContainText(
      'hold state for maintenance',
    )
  })

  test('shows no notice when the platform is running', async ({ page }) => {
    await stub(page, {}, scene())
    await page.goto('/')
    await expect(page.getByRole('main')).toBeVisible()
    await expect(page.getByTestId('login-platform-hold')).toHaveCount(0)
  })
})

test.describe('Environment settings', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  const setting = (key: string, patch: object = {}) => ({
    guid: `0a000000-0000-4000-8000-0000000000${key.length}`,
    instance: 'node-1',
    key,
    value: 'Host=db;Password=[@DbPassword@]',
    sourceId: 2,
    overrideValue: null,
    reportedDate: '2026-11-27T10:00:00Z',
    version: 0,
    updatedDate: null,
    updatedUser: null,
    ...patch,
  })

  async function open(page: Page, landlord: boolean, puts: unknown[]) {
    await stub(page, { landlord }, scene())
    await page.route('**/api/EnvironmentSetting/Instances', (route) =>
      route.fulfill({
        json: [
          {
            instance: 'node-1',
            reportedDate: '2026-11-27T10:00:00Z',
            settingCount: 2,
            overrideCount: 1,
          },
        ],
      }),
    )
    await page.route(/\/api\/EnvironmentSetting\?instance=node-1$/, (route) =>
      route.fulfill({
        json: [
          setting('ConnectionString'),
          setting('RespConnectionString', { sourceId: 3, overrideValue: 'host:6379', version: 2 }),
        ],
      }),
    )
    await page.route(/\/api\/EnvironmentSetting$/, (route) => {
      puts.push(route.request().postDataJSON())

      return route.fulfill({ json: setting('ConnectionString') })
    })
    await page.goto('/administration/environment-settings')
  }

  test('is denied to anyone who is not the landlord', async ({ page }) => {
    await open(page, false, [])
    await expect(page.getByTestId('environment-settings-denied')).toBeVisible()
  })

  test('shows every setting as configured and sets and clears an override', async ({ page }) => {
    const puts: unknown[] = []

    await open(page, true, puts)
    await expect(page.getByTestId('adminEnvironmentSettings-page')).toBeVisible()
    await expect(page.getByTestId('environment-settings-table')).toContainText(
      'Host=db;Password=[@DbPassword@]',
    )
    await expect(page.getByTestId('environment-settings-table')).toContainText('host:6379')

    await page.getByRole('button', { name: 'Edit' }).first().click()
    await page.getByTestId('environment-setting-input').fill('Host=new')
    await page.getByTestId('environment-setting-all').check()
    await page.getByTestId('environment-setting-save').click()

    await expect(page.getByTestId('environment-setting-input')).toHaveCount(0)
    expect(puts[0]).toEqual({
      instance: 'node-1',
      key: 'ConnectionString',
      overrideValue: 'Host=new',
      allInstances: true,
      version: 0,
    })

    await page.getByRole('button', { name: 'Edit' }).nth(1).click()
    await page.getByTestId('environment-setting-clear').click()
    await expect(page.getByTestId('environment-setting-input')).toHaveCount(0)
    expect(puts[1]).toEqual({
      instance: 'node-1',
      key: 'RespConnectionString',
      overrideValue: null,
      allInstances: false,
      version: 2,
    })
  })
})

test.describe('Accessibility of the platform hold pages', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  for (const [name, path, ready] of [
    ['Platform hold', '/administration/platform-hold', 'platform-hold-state'],
    ['Maintenance', '/maintenance', 'maintenance-page'],
  ] as const) {
    test(`${name} has no accessibility violations in light and dark`, async ({ page }) => {
      await stub(
        page,
        { landlord: true },
        scene({ held: true, reason: 'Moving the database', nodes: [node('node-a', true)] }),
      )
      await page.goto(path)
      await expect(page.getByTestId(ready)).toBeVisible()
      await settleAnimations(page)

      for (const mode of ['light', 'dark'] as const) {
        await page.evaluate(
          (value) => document.documentElement.setAttribute('data-theme', value),
          mode,
        )
        await settleAnimations(page)
        expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
      }
    })
  }
})
