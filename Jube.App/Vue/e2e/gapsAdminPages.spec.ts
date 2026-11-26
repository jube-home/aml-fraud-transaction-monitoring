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

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

async function stub(page: Page, permissions: number[]) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...base, permissions } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
}

const fail = (status: number) => (route: { fulfill: (o: object) => Promise<void> }) =>
  route.fulfill({ status, json: { title: 'refused' } })

/*
 * These pages have no in-page denial: the server is the gate and the page says it could not load. Each page is
 * asserted in the empty state, on a 500 and on the 403 a user without the permission receives on a direct visit.
 */
interface Surface {
  name: string
  path: string
  page: string
  permissions: number[]
  failing: Record<string, number>
  empty: Record<string, unknown>
  emptyTestIds: string[]
}

const surfaces: Surface[] = [
  {
    name: 'Model governance',
    path: '/administration/governance',
    page: 'adminGovernance-page',
    permissions: [6],
    failing: { '**/api/ModelGovernance': 0 },
    empty: { '**/api/ModelGovernance': [] },
    emptyTestIds: ['governance-empty'],
  },
  {
    name: 'Inbound queue',
    path: '/administration/queue',
    page: 'adminQueue-page',
    permissions: [6],
    failing: { '**/api/InboundQueue/Depth': 0, '**/api/InboundQueue/Dead': 0 },
    empty: {
      '**/api/InboundQueue/Depth': { pending: 0, processing: 0, dead: 0 },
      '**/api/InboundQueue/Dead': [],
    },
    emptyTestIds: ['queue-empty'],
  },
  {
    name: 'Agent replay',
    path: '/administration/replay',
    page: 'adminReplay-page',
    permissions: [18],
    failing: { '**/api/CaseAgentReplay': 0 },
    empty: { '**/api/CaseAgentReplay': [] },
    emptyTestIds: ['replay-empty'],
  },
  {
    name: 'Entity resolution',
    path: '/administration/resolution',
    page: 'adminResolution-page',
    permissions: [51],
    failing: { '**/api/GraphEntityMatch': 0 },
    empty: { '**/api/GraphEntityMatch': [] },
    emptyTestIds: ['resolution-empty'],
  },
  {
    name: 'Entity risk',
    path: '/administration/entity-risk',
    page: 'adminEntityRisk-page',
    permissions: [18, 80],
    failing: { '**/api/EntityRiskRating/Requests': 0 },
    empty: { '**/api/EntityRiskRating/Requests': [], '**/api/EntityRiskRating/Due': [] },
    emptyTestIds: ['entity-risk-empty', 'entity-risk-due-empty'],
  },
  {
    name: 'Erasure',
    path: '/administration/erasure',
    page: 'adminErasure-page',
    permissions: [78, 79],
    failing: { '**/api/Erasure': 0 },
    empty: { '**/api/Erasure': [] },
    emptyTestIds: ['erasure-empty'],
  },
]

for (const surface of surfaces) {
  test.describe(`${surface.name} page states`, () => {
    test.use({ viewport: { width: 1440, height: 900 } })

    async function open(page: Page, behave: (page: Page) => Promise<void>) {
      await stub(page, surface.permissions)
      await behave(page)
      await page.goto(surface.path)
      await expect(page.getByTestId(surface.page)).toBeVisible()
    }

    test('shows its empty state', async ({ page }) => {
      await open(page, async (p) => {
        for (const [pattern, json] of Object.entries(surface.empty)) {
          await p.route(pattern, (route) => route.fulfill({ json }))
        }
      })

      for (const id of surface.emptyTestIds) await expect(page.getByTestId(id)).toBeVisible()
      await expect(page.getByTestId(surface.page).getByRole('alert')).toHaveCount(0)
    })

    for (const status of [500, 403]) {
      test(`says it could not load on a ${status} and shows no empty state`, async ({ page }) => {
        await open(page, async (p) => {
          for (const pattern of Object.keys(surface.failing)) await p.route(pattern, fail(status))
          for (const [pattern, json] of Object.entries(surface.empty)) {
            if (!(pattern in surface.failing))
              await p.route(pattern, (route) => route.fulfill({ json }))
          }
        })

        await expect(page.getByTestId(surface.page).getByRole('alert').first()).toBeVisible()
        await expect(page.getByTestId(surface.emptyTestIds[0]!)).toHaveCount(0)
      })
    }
  })
}

test.describe('Decisions the server refuses', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('a 409 on an erasure approval is told to the user and the row stays pending', async ({
    page,
  }) => {
    await stub(page, [78, 79])
    const row = {
      guid: 'e0000000-0000-0000-0000-000000000001',
      keyName: 'AccountId',
      keyValue: 'ACC-1',
      reason: 'DSR-77',
      stateId: 1,
      refusalReasonId: null,
      archiveRowsFound: 4,
      archiveRowsRemoved: null,
      graphNodesRemoved: null,
      graphEdgesRemoved: null,
      casePayloadsNulled: null,
      requestedUser: 'sam',
      requestedDate: '2026-11-10T09:00:00Z',
      decidedUser: null,
      decidedDate: null,
      decisionNote: null,
      executedDate: null,
    }
    await page.route('**/api/Erasure', (route) => route.fulfill({ json: [row] }))
    const approve = page.waitForRequest('**/api/Erasure/Approve')
    await page.route('**/api/Erasure/Approve', (route) =>
      route.fulfill({ status: 409, json: 'Already decided' }),
    )
    await page.goto('/administration/erasure')

    await page.getByTestId(`erasure-approve-${row.guid}`).click()
    await approve
    await expect(page.getByTestId('toasts')).toContainText(/./)
    await expect(page.getByTestId(`erasure-state-${row.guid}`)).toHaveText('Pending approval')
  })

  test('a 409 on a queue requeue is told to the user', async ({ page }) => {
    await stub(page, [6])
    await page.route('**/api/InboundQueue/Depth', (route) =>
      route.fulfill({ json: { pending: 0, processing: 0, dead: 1 } }),
    )
    await page.route('**/api/InboundQueue/Dead', (route) =>
      route.fulfill({
        json: [
          {
            id: 7,
            entityAnalysisModelGuid: 'b0000000-0000-0000-0000-000000000001',
            attempts: 5,
            lastError: 'The model failed',
            enqueuedBy: 'integration',
            createdDate: '2026-11-10T09:00:00Z',
          },
        ],
      }),
    )
    await page.route('**/api/InboundQueue/Dead/7/Requeue', (route) =>
      route.fulfill({ status: 409, json: 'Already requeued' }),
    )
    await page.goto('/administration/queue')

    await page.getByTestId('queue-requeue-7').click()
    await expect(page.getByTestId('toasts')).toContainText(/./)
    await expect(page.getByTestId('queue-table')).toContainText('The model failed')
  })
})

test.describe('Administration hub holds back what a user may not open', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  for (const [permissions, shown, hidden] of [
    [[6], ['queue', 'governance'], ['replay', 'erasure', 'resolution', 'entityRisk']],
    [[18], ['replay', 'entityRisk'], ['queue', 'erasure', 'resolution']],
    [[51], ['resolution'], ['queue', 'replay', 'erasure']],
    [[80], ['entityRisk'], ['queue', 'replay', 'erasure', 'resolution']],
  ] as const) {
    test(`with permissions ${permissions.join(',')} the hubs offer only ${shown.join(', ')}`, async ({
      page,
    }) => {
      await stub(page, [...permissions])

      const seen: string[] = []

      for (const hub of ['data', 'governance']) {
        await page.goto(`/administration/hubs/${hub}`)
        await expect(page.getByTestId('adminHub-page')).toBeVisible()
        await expect(page.getByTestId('adminHub-loading')).toHaveCount(0)

        const counts = await Promise.all(
          [...shown, ...hidden].map(
            async (card) => [card, await page.getByTestId(`hub-open-${card}`).count()] as const,
          ),
        )

        seen.push(...counts.filter(([, count]) => count > 0).map(([card]) => card))
      }

      expect(seen.sort()).toEqual([...shown].sort())
    })
  }
})
