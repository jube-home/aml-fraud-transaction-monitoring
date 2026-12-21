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
    name: 'Case triage replay',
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
    empty: {
      '**/api/EntityRiskRating/Requests': [],
      '**/api/EntityRiskRating/Due': [],
      '**/api/EntityRiskRating/Search': [],
    },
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

test.describe('First responder page states', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  const guid = 'f0000000-0000-4000-8000-000000000001'
  const instance = {
    guid,
    statusId: 3,
    windowFromDate: '2026-11-26T09:45:00Z',
    windowToDate: '2026-11-26T10:00:00Z',
    checksEvaluated: 120,
    alertCount: 1,
    noteCount: 1,
    sourcesFailed: 0,
    resultsDropped: 2,
    catalogueHash: 'abcdef0123456789',
    progress: 1,
    error: null,
    createdUser: 'Administrator',
    createdDate: '2026-11-26T10:00:01Z',
    startedDate: '2026-11-26T10:00:02Z',
    completedDate: '2026-11-26T10:00:09Z',
    contrastFromDate: '2026-11-26T09:30:00Z',
    contrastToDate: '2026-11-26T09:45:00Z',
    newAlertCount: 1,
  }
  const results = [
    {
      id: 1,
      checkKey: 'postgres.connections',
      title: 'Connections are near the limit',
      meaning: 'The highest share of connections in use over the window.',
      familyId: 7,
      severityId: 1,
      subject: 'pg-1',
      value: 0.93,
      threshold: 0.9,
      comparisonId: 3,
      thresholdSourceId: 1,
      unit: 'ratio',
      sampleCount: 30,
      baselineMean: null,
      baselineStandardDeviation: null,
      createdDate: '2026-11-26T10:00:05Z',
      contrastValue: 0.5,
      contrastMatched: false,
    },
    {
      id: 2,
      checkKey: 'baseline.http.requests',
      title: 'Requests are below their usual level',
      meaning: 'The request rate compared with the retained history.',
      familyId: 17,
      severityId: 2,
      subject: null,
      value: 12,
      threshold: 40,
      comparisonId: 2,
      thresholdSourceId: 2,
      unit: 'per second',
      sampleCount: 30,
      baselineMean: 80,
      baselineStandardDeviation: 20,
      createdDate: '2026-11-26T10:00:05Z',
      contrastValue: 10,
      contrastMatched: true,
    },
  ]

  async function open(
    page: Page,
    landlord: boolean,
    behave: (page: Page) => Promise<void>,
    path = '/administration/first-responder',
  ) {
    await stub(page, [])
    await page.route('**/api/Me', (route) =>
      route.fulfill({ json: { ...base, landlord, permissions: [] } }),
    )
    await behave(page)
    await page.goto(path)
    await expect(page.getByTestId('adminFirstResponder-page')).toBeVisible()
  }

  test('is denied to someone who is not the landlord and asks the server for nothing', async ({
    page,
  }) => {
    let asked = 0

    await open(page, false, async (p) => {
      await p.route('**/api/FirstResponderInstance', (route) => {
        asked += 1

        return route.fulfill({ json: [] })
      })
    })

    await expect(page.getByTestId('first-responder-denied')).toBeVisible()
    await expect(page.getByTestId('first-responder-new')).toHaveCount(0)
    expect(asked).toBe(0)
  })

  test('shows its empty state to the landlord', async ({ page }) => {
    await open(page, true, async (p) => {
      await p.route('**/api/FirstResponderInstance', (route) => route.fulfill({ json: [] }))
    })

    await expect(page.getByTestId('first-responder-empty')).toBeVisible()
    await expect(page.getByTestId('adminFirstResponder-page').getByRole('alert')).toHaveCount(0)
  })

  for (const status of [500, 403]) {
    test(`says it could not load on a ${status} and shows no empty state`, async ({ page }) => {
      await open(page, true, async (p) => {
        await p.route('**/api/FirstResponderInstance', fail(status))
      })

      await expect(page.getByTestId('first-responder-failed')).toBeVisible()
      await expect(page.getByTestId('first-responder-empty')).toHaveCount(0)
    })
  }

  test('lists the reports and tells the user when one is already running', async ({ page }) => {
    const bodies: unknown[] = []

    await open(page, true, async (p) => {
      await p.route('**/api/FirstResponderInstance', (route) => {
        if (route.request().method() !== 'POST') return route.fulfill({ json: [instance] })

        bodies.push(route.request().postDataJSON())

        return route.fulfill({ status: 409, json: 'A report is already running' })
      })
    })

    await expect(page.getByTestId('first-responder-table')).toContainText('Administrator')

    await page.getByTestId('first-responder-new').click()
    await expect(page.getByTestId('first-responder-choice-quarter')).toBeChecked()
    await page.getByTestId('first-responder-start').click()

    await expect(page.getByTestId('first-responder-start-reasons')).toContainText(
      'A report is already running',
    )
    expect(bodies).toEqual([{ windowFromDate: null, windowToDate: null }])

    await page.getByTestId('first-responder-choice-custom').check()
    await expect(page.getByTestId('first-responder-start')).toBeDisabled()
    await page.getByTestId('first-responder-from').fill('2026-11-25T08:00')
    await page.getByTestId('first-responder-to').fill('2026-11-25T09:00')
    await expect(page.getByTestId('first-responder-start')).toBeEnabled()
  })

  test('shows the server validation messages for a refused window', async ({ page }) => {
    await open(page, true, async (p) => {
      await p.route('**/api/FirstResponderInstance', (route) =>
        route.request().method() === 'POST'
          ? route.fulfill({
              status: 400,
              json: {
                isValid: false,
                errors: [{ propertyName: 'WindowToDate', errorMessage: 'The window is too long.' }],
              },
            })
          : route.fulfill({ json: [] }),
      )
    })

    await page.getByTestId('first-responder-new').click()
    await page.getByTestId('first-responder-choice-hour').check()
    await expect(page.getByTestId('first-responder-contrast-before')).toBeChecked()
    await page.getByTestId('first-responder-contrast-day').check()

    const posted = page.waitForRequest(
      (request) =>
        request.method() === 'POST' && request.url().endsWith('/api/FirstResponderInstance'),
    )

    await page.getByTestId('first-responder-start').click()

    const body = (await posted).postDataJSON() as Record<string, string | null>

    expect(body.windowToDate).toBeNull()
    expect(Date.parse(body.windowFromDate!) - Date.parse(body.contrastFromDate!)).toBe(86_400_000)
    expect(Date.parse(body.contrastToDate!) - Date.parse(body.contrastFromDate!)).toBe(3_600_000)

    await expect(page.getByTestId('first-responder-start-reasons')).toContainText(
      'The window is too long.',
    )
  })

  test('opens a report with its figures, its dropped notice and its results, alerts first', async ({
    page,
  }) => {
    await open(
      page,
      true,
      async (p) => {
        await p.route('**/api/FirstResponderInstance', (route) =>
          route.fulfill({ json: [instance] }),
        )
        await p.route(`**/api/FirstResponderInstance/ByGuid/${guid}`, (route) =>
          route.fulfill({ json: instance }),
        )
        await p.route(`**/api/FirstResponderInstance/ByGuid/${guid}/Results`, (route) =>
          route.fulfill({ json: results }),
        )
      },
      `/administration/first-responder?path=instance:${guid}`,
    )

    await expect(page.getByTestId('first-responder-record-state')).toHaveText('Succeeded')
    await expect(page.getByTestId('first-responder-figure-checks')).toHaveText('120')
    await expect(page.getByTestId('first-responder-figure-alerts')).toHaveText('1')
    await expect(page.getByTestId('first-responder-record-dropped')).toBeVisible()
    await expect(page.getByTestId('first-responder-results-count')).toHaveText('2')
    await expect(page.getByTestId('first-responder-results-table')).toContainText(
      'Connections are near the limit',
    )

    await expect(page.getByTestId('first-responder-figure-new-alerts')).toHaveText('1')

    await page.getByTestId('first-responder-results-departure').selectOption('new')
    await expect(page.getByTestId('first-responder-results-count')).toHaveText('1')
    await expect(page.getByTestId('first-responder-result-change-1')).toHaveText('+0.43')
    await page.getByTestId('first-responder-results-departure').selectOption('all')

    await page.getByTestId('first-responder-results-severity').selectOption('2')
    await expect(page.getByTestId('first-responder-results-count')).toHaveText('1')
    await expect(page.getByTestId('first-responder-results-table')).toContainText(
      'Requests are below their usual level',
    )
  })

  test('opens one result with its meaning and its baseline', async ({ page }) => {
    await open(
      page,
      true,
      async (p) => {
        await p.route(`**/api/FirstResponderInstance/ByGuid/${guid}`, (route) =>
          route.fulfill({ json: instance }),
        )
        await p.route(`**/api/FirstResponderInstance/ByGuid/${guid}/Results`, (route) =>
          route.fulfill({ json: results }),
        )
      },
      `/administration/first-responder?path=instance:${guid}/result:2`,
    )

    await expect(page.getByTestId('first-responder-result-severity')).toHaveText('Note')
    await expect(page.getByTestId('first-responder-result-meaning')).toHaveText(
      'The request rate compared with the retained history.',
    )
    await expect(page.getByTestId('first-responder-result-verdict')).toContainText('12')
    await expect(page.getByTestId('first-responder-result-baseline')).toContainText('80')
    await expect(page.getByTestId('first-responder-result-departure')).toHaveText('Ongoing')
    await expect(page.getByTestId('first-responder-result-contrast')).toContainText('+2')
  })

  test('deletes a finished report after confirmation and returns to the list', async ({ page }) => {
    const deletes: string[] = []

    await open(
      page,
      true,
      async (p) => {
        await p.route('**/api/FirstResponderInstance', (route) => route.fulfill({ json: [] }))
        await p.route(`**/api/FirstResponderInstance/ByGuid/${guid}`, (route) => {
          if (route.request().method() !== 'DELETE') return route.fulfill({ json: instance })

          deletes.push(route.request().url())

          return route.fulfill({ status: 204 })
        })
        await p.route(`**/api/FirstResponderInstance/ByGuid/${guid}/Results`, (route) =>
          route.fulfill({ json: [] }),
        )
      },
      `/administration/first-responder?path=instance:${guid}`,
    )

    await page.getByTestId('first-responder-delete').click()
    await page.getByTestId('first-responder-delete-confirm').click()

    await expect(page.getByTestId('first-responder-empty')).toBeVisible()
    expect(deletes).toHaveLength(1)
  })
})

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
    [[6], ['queue'], ['replay', 'erasure', 'graphs', 'entityRisk', 'preservation']],
    [[18], ['replay', 'entityRisk'], ['queue', 'erasure', 'graphs']],
    [[51], ['graphs'], ['queue', 'replay', 'erasure']],
    [[80], ['entityRisk'], ['queue', 'replay', 'erasure', 'graphs']],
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
