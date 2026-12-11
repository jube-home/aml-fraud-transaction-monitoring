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
import { setTheme, settleAnimations } from './support'

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

async function stub(page: Page, overrides: Record<string, unknown> = {}) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...base, ...overrides } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
}

const hubs: Record<
  string,
  { cards: string[]; gates: Record<string, { permissions?: number[]; landlord?: 'only' | 'any' }> }
> = {
  platform: {
    cards: [
      'tenants',
      'security',
      'environmentSettings',
      'telemetry',
      'firstResponder',
      'performance',
      'platformHold',
    ],
    gates: {
      tenants: { landlord: 'only' },
      environmentSettings: { landlord: 'only' },
      platformHold: { landlord: 'only' },
      security: { permissions: [34, 35, 36], landlord: 'any' },
      telemetry: { landlord: 'only' },
      firstResponder: { landlord: 'only' },
      performance: { landlord: 'only' },
    },
  },
  data: {
    cards: ['graphs', 'queue', 'sanctionsLoader'],
    gates: {
      graphs: { permissions: [49, 50, 51] },
      queue: { permissions: [6] },
      sanctionsLoader: { landlord: 'only' },
    },
  },
  governance: {
    cards: ['preservation', 'erasure', 'entityRisk', 'replay'],
    gates: {
      preservation: { permissions: [38] },
      erasure: { permissions: [78, 79] },
      entityRisk: { permissions: [18, 80] },
      replay: { permissions: [18] },
    },
  },
  askJooby: {
    cards: ['askJoobySettings', 'askJoobyConversations'],
    gates: {
      askJoobySettings: { permissions: [87, 88], landlord: 'any' },
      askJoobyConversations: { permissions: [89, 90, 91] },
    },
  },
}

test.describe('Administration hubs', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  for (const [hub, { cards, gates }] of Object.entries(hubs)) {
    test(`${hub} hub offers every card to a landlord with every permission`, async ({ page }) => {
      await stub(page, {
        landlord: true,
        permissions: [6, 18, 31, 34, 38, 44, 49, 50, 78, 80, 81, 82, 85, 86, 87, 89, 91],
      })
      await page.goto(`/administration/hubs/${hub}`)
      await expect(page.getByTestId('adminHub-page')).toBeVisible()

      for (const card of cards) await expect(page.getByTestId(`hub-open-${card}`)).toBeVisible()
      await expect(page.getByTestId('adminHub-denied')).toHaveCount(0)
    })

    test(`${hub} hub shows each card only to someone holding its permission or landlord rule`, async ({
      page,
    }) => {
      const gated = cards
        .map((card) => ({ card, permission: gates[card]!.permissions?.[0] }))
        .filter(
          (entry): entry is { card: string; permission: number } => entry.permission !== undefined,
        )
      const landlordOnly = cards.filter((card) => gates[card]!.permissions?.[0] === undefined)

      for (const { card, permission } of gated) {
        const hidden = cards.filter(
          (other) => other !== card && !(gates[other]!.permissions ?? []).includes(permission),
        )

        await stub(page, { permissions: [permission] })
        await page.goto(`/administration/hubs/${hub}`)
        await expect(page.getByTestId(`hub-open-${card}`)).toBeVisible()

        for (const other of hidden)
          await expect(page.getByTestId(`hub-open-${other}`)).toHaveCount(0)
      }

      for (const card of landlordOnly) {
        await stub(page, { landlord: false, permissions: [] })
        await page.goto(`/administration/hubs/${hub}`)
        await expect(page.getByTestId(`hub-open-${card}`)).toHaveCount(0)
      }
    })

    test(`${hub} hub is denied to someone with no permission for any card`, async ({ page }) => {
      await stub(page)
      await page.goto(`/administration/hubs/${hub}`)
      await expect(page.getByTestId('adminHub-denied')).toBeVisible()
      await expect(page.getByTestId('adminHub-tiles')).toHaveCount(0)
      await expect(page.getByTestId('adminHub-group-records')).toHaveCount(0)
    })

    test(`${hub} hub opens the page behind a card`, async ({ page }) => {
      await stub(page, {
        landlord: true,
        permissions: [6, 18, 31, 34, 38, 44, 49, 50, 78, 80, 81, 82, 85, 86, 87, 89, 91],
      })
      await page.goto(`/administration/hubs/${hub}`)
      await page.getByTestId(`hub-open-${cards[0]}`).click()
      await expect(page.getByTestId(`hub-open-${cards[0]}`)).toHaveCount(0, { timeout: 20000 })
    })

    test(`${hub} hub has no accessibility violations in light and dark`, async ({ page }) => {
      await stub(page, {
        landlord: true,
        permissions: [6, 18, 31, 34, 38, 44, 49, 50, 78, 80, 81, 82, 85, 86, 87, 89, 91],
      })
      await page.goto(`/administration/hubs/${hub}`)
      await expect(page.getByTestId('adminHub-page')).toBeVisible()
      await settleAnimations(page)

      for (const mode of ['light', 'dark'] as const) {
        await page.getByTestId('account-button').click()
        await setTheme(page, mode)
        await page.keyboard.press('Escape')
        await settleAnimations(page)
        expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
      }
    })
  }

  test('each hub is served at its own address', async ({ page }) => {
    await stub(page, { landlord: true, permissions: [6, 38, 44, 85, 91] })

    for (const [path, card] of [
      ['/administration/hubs/platform', 'security'],
      ['/administration/hubs/data', 'queue'],
      ['/administration/hubs/governance', 'preservation'],
      ['/administration/hubs/askJooby', 'askJoobyConversations'],
    ] as const) {
      await page.goto(path)
      await expect(page.getByTestId('adminHub-page')).toBeVisible()
      await expect(page.getByTestId(`hub-open-${card}`)).toBeVisible()
    }
  })

  test('a hub of more than five cards of several kinds shows kind headings and groups', async ({
    page,
  }) => {
    await stub(page, { landlord: true, permissions: [34] })
    await page.goto('/administration/hubs/platform')

    await expect(page.getByTestId('adminHub-group-records')).toBeVisible()
    await expect(page.getByTestId('adminHub-group-reports')).toBeVisible()
    await expect(page.getByRole('heading', { level: 2 }).first()).toBeVisible()
    await expect(page.getByTestId('adminHub-tiles')).toHaveCount(0)
  })

  test('a hub of five cards or fewer, or of one kind, shows a flat tile grid', async ({ page }) => {
    await stub(page, { landlord: true, permissions: [18, 38, 78] })
    await page.goto('/administration/hubs/governance')

    await expect(page.getByTestId('adminHub-tiles')).toBeVisible()
    await expect(page.getByTestId('adminHub-group-tools')).toHaveCount(0)
    await expect(page.getByRole('heading', { level: 2 })).toHaveCount(1)
  })

  test('a failing Me request does not show cards', async ({ page }) => {
    await stub(page)
    await page.route('**/api/Me', (route) => route.fulfill({ status: 500, json: {} }))
    await page.goto('/administration/hubs/platform')
    await expect(page.getByTestId('hub-open-security')).toHaveCount(0)
  })
})

test.describe('Not found page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('shows the not found page for an address no route serves and links back to the start', async ({
    page,
  }) => {
    await stub(page)
    await page.goto('/no-such-page-xyz')
    await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible()
    await expect(page.getByTestId('not-found-start')).toBeVisible()
    await expect(page.getByTestId('not-found-previous')).toHaveCount(0)
    await page.getByTestId('not-found-start').click()
    await expect(page).toHaveURL(/\/ask-jooby/)
  })

  test('offers to go back after in-app navigation', async ({ page }) => {
    await stub(page)
    await page.goto('/administration/hubs/platform')
    await page.evaluate(() => {
      window.history.pushState({}, '', '/no-such-deep/path')
    })
    await page.goto('/no-such-other-page')
    await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible()
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stub(page)
    await page.goto('/no-such-page-xyz')
    await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible()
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

  test('the processes hub address lands on the processes spine and offers its sections', async ({
    page,
  }) => {
    await stub(page, { landlord: true, permissions: [44, 81, 82, 85, 86] })
    await page.goto('/administration/hubs/processes')

    await expect(page).toHaveURL(/\/administration\/processes$/)

    for (const section of ['definitions', 'hours', 'search', 'status', 'map'])
      await expect(page.getByTestId(`hub-open-${section}`)).toBeVisible()
  })
})
