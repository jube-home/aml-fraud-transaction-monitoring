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
  landlord: true,
  permissions: [] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const address = '/administration/ask-jooby/model-benchmark'
const profileGuid = '0a000000-0000-4000-8000-000000000001'
const runGuid = '0a000000-0000-4000-8000-000000000002'

const profile = {
  id: 1,
  guid: profileGuid,
  name: 'Local 24 GB model',
  description: null,
  endpoint: 'https://models.example.com/v1',
  model: 'local-24b',
  apiKeySet: true,
  thirdParty: false,
  thinkingDialectId: 2,
  enableThinking: false,
  thinkingEffort: 1,
  temperature: null,
  maxOutputTokens: null,
  contextWindowTokens: null,
  memoryTierId: 4,
  parameterBillions: 24,
  inputPricePerMillion: null,
  outputPricePerMillion: null,
  baseline: true,
  active: true,
  version: 1,
}

const run = {
  guid: runGuid,
  profileGuid,
  profileName: profile.name,
  kindId: 1,
  statusId: 3,
  cancelRequested: false,
  progress: 1,
  asksTotal: 0,
  asksDone: 0,
  asksPassed: 0,
  asksErrored: 0,
  probesTotal: 2,
  probesPassed: 1,
  probesWarned: 1,
  probesFailed: 0,
  inputTokens: 10,
  outputTokens: 20,
  createdDate: '2026-12-01T10:00:00Z',
}

const probes = [
  { probeId: 1, title: 'Tool calling', outcomeId: 1, blocking: true, durationMs: 120, hint: null },
  {
    probeId: 2,
    title: 'Thinking dialect',
    outcomeId: 2,
    blocking: false,
    durationMs: 90,
    hint: 'The endpoint ignored the thinking flag; choose another dialect.',
    sample: 'A sample of the answer.',
  },
]

async function open(page: Page, landlord: boolean, profiles: unknown[] = [profile]) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...base, landlord } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/AskJoobyModelProfile', (route) => route.fulfill({ json: profiles }))
  await page.route(`**/api/AskJoobyModelProfile/ByGuid/${profileGuid}`, (route) =>
    route.fulfill({ json: profile }),
  )
  await page.route('**/api/AskJoobyBenchmarkInstance?*', (route) => route.fulfill({ json: [run] }))
  await page.route('**/api/AskJoobyBenchmarkInstance', (route) =>
    route.request().method() === 'POST'
      ? route.fulfill({ json: { ...run, statusId: 1 } })
      : route.fulfill({ json: [run] }),
  )
  await page.route(`**/api/AskJoobyBenchmarkInstance/ByGuid/${runGuid}`, (route) =>
    route.fulfill({ json: run }),
  )
  await page.route(`**/api/AskJoobyBenchmarkInstance/ByGuid/${runGuid}/ProbeResults`, (route) =>
    route.fulfill({ json: probes }),
  )
  await page.goto(address)
  await expect(page.getByTestId('adminAskJoobyModelBenchmark-page')).toBeVisible()
}

test.describe('Ask Jooby model benchmark', () => {
  test('is denied to someone who is not the landlord', async ({ page }) => {
    await open(page, false)

    await expect(page.getByTestId('model-benchmark-denied')).toBeVisible()
    await expect(page.getByTestId('model-profile-new')).toHaveCount(0)
  })

  test('shows the empty state to the landlord', async ({ page }) => {
    await open(page, true, [])

    await expect(page.getByTestId('model-profiles-empty')).toBeVisible()
  })

  test('walks from a profile to a run and shows the hint of a warned probe', async ({ page }) => {
    await open(page, true)

    await expect(page.getByTestId('model-profiles-table')).toBeVisible()
    await page
      .getByTestId('model-profiles-table')
      .getByRole('button', { name: 'Open' })
      .first()
      .click()
    await expect(page.getByTestId('model-profile-key-badge')).toContainText('Key set')
    await expect(page.getByTestId('model-profile-key-input')).toHaveValue('')

    await page
      .getByTestId('benchmark-runs-table')
      .getByRole('button', { name: 'Open' })
      .first()
      .click()
    await expect(page.getByTestId('benchmark-probe-hints')).toContainText(
      'ignored the thinking flag',
    )
    await expect(page.getByTestId('presentation-sample')).toContainText('A sample of the answer.')
  })

  test('asks for consent before starting a run and sends nothing until it is given', async ({
    page,
  }) => {
    await open(page, true)

    let posted: unknown = null

    await page.route('**/api/AskJoobyBenchmarkInstance', (route) => {
      if (route.request().method() === 'POST') posted = route.request().postDataJSON()

      return route.fulfill({ json: { ...run, statusId: 1 } })
    })

    await page
      .getByTestId('model-profiles-table')
      .getByRole('button', { name: 'Open' })
      .first()
      .click()
    await page.getByTestId('model-profile-start-compatibility').click()
    await page.getByTestId('benchmark-start').click()
    await expect(page.getByTestId('benchmark-egress-confirm')).toBeDisabled()
    expect(posted).toBeNull()

    await page.getByTestId('benchmark-egress-consent').check()
    await page.getByTestId('benchmark-egress-confirm').click()
    await expect.poll(() => posted).toMatchObject({ confirmExternalEgress: true, kindId: 1 })
  })

  test('compares finished benchmarks and shows the recommendation grid without the CPU only tier', async ({
    page,
  }) => {
    await open(page, true)
    await page.route('**/api/AskJoobyBenchmarkInstance?*', (route) =>
      route.fulfill({ json: [{ ...run, kindId: 2 }] }),
    )
    await page.route('**/api/AskJoobyBenchmarkInstance/Compare', (route) =>
      route.fulfill({
        json: {
          rows: [],
          passRateBar: 0.8,
          recommendation: [
            { roleId: 1, memoryTierId: 4, profileName: profile.name, noteId: 0, durationP50Ms: 1 },
          ],
        },
      }),
    )
    await page.route('**/api/AskJoobyBenchmarkInstance', (route) =>
      route.fulfill({ json: [{ ...run, kindId: 2 }] }),
    )

    await page.goto(`${address}?tab=compare`)
    await page.getByTestId('benchmark-compare-run').click()
    await expect(page.getByTestId('recommendation-1-4')).toContainText(profile.name)
    await expect(page.getByTestId('benchmark-recommendation')).not.toContainText('CPU only')
  })
})
