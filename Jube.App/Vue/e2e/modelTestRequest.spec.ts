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
import { expect, type Locator, type Page, type Request } from '@playwright/test'
import { test } from './fixtures'
import { me, stubHierarchy } from './hierarchyStub'
import { settleAnimations } from './support'

const guid = 'c830a238-301c-4666-8615-ae03d945f96c'
const entry = '0b7a4b06-52a5-4c0c-9d55-4a1f63d9b2b1'

const example = {
  entityAnalysisModelGuid: guid,
  name: 'Payments',
  contentType: 'application/json',
  path: `/api/Invoke/EntityAnalysisModel/${guid}`,
  body: '{\n  "TxnId": "1"\n}',
  couldNotPlace: ['Amount'],
  maximumRequestBytes: 4000,
  enableProxy: false,
  proxyStub: null as string | null,
}

async function stub(
  page: Page,
  options: { permissions?: number[]; example?: Partial<typeof example> } = {},
) {
  const invocations: Request[] = []

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await stubHierarchy(page)
  await page.route('**/api/EntityAnalysisModel/1', (route) =>
    route.fulfill({ json: { id: 1, guid, name: 'Payments' } }),
  )
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, permissions: options.permissions ?? [97] } }),
  )
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
  await page.route('**/api/EntityAnalysisModelIntegrity/Models', (route) =>
    route.fulfill({ json: [{ id: 1, name: 'Payments', active: true }] }),
  )
  await page.route('**/api/EntityAnalysisModel', (route) =>
    route.fulfill({ json: [{ id: 1, guid, name: 'Payments' }] }),
  )
  await page.route('**/api/EntityAnalysisModelInvokeExample/1', (route) =>
    route.fulfill({ json: { ...example, ...options.example } }),
  )
  await page.route('**/api/Invoke/EntityAnalysisModel/**', (route) => {
    invocations.push(route.request())

    return route.fulfill({ json: { entityAnalysisModelInstanceEntryGuid: entry } })
  })

  return invocations
}

const longDocument = Object.fromEntries(
  Array.from({ length: 400 }, (_, index) => [`field${index + 1}`, index + 1]),
)

async function settleFrames(page: Page) {
  await page.evaluate(
    () =>
      new Promise((resolve) =>
        requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(resolve, 100))),
      ),
  )
}

async function expectDrawnWhileScrolling(editor: Locator) {
  const scroller = editor.locator('.cm-scroller')

  for (const [share, field] of [
    [1, 'field400'],
    [0.5, 'field200'],
    [0.75, 'field300'],
    [0, 'field1'],
    [1, 'field400'],
  ] as const) {
    await scroller.evaluate(
      (element, share) =>
        element.scrollTo(0, (element.scrollHeight - element.clientHeight) * share),
      share,
    )
    await settleFrames(editor.page())
    await expect(
      editor.locator('.cm-line').filter({ hasText: new RegExp(`"${field}":`) }),
    ).toBeInViewport()
  }
}

async function open(page: Page) {
  await page.goto('/models?path=EntityAnalysisModel:1,~test-request')
  await expect(page.getByTestId('model-test-request')).toBeVisible()
}

test.describe('Model test request', () => {
  test.use({ viewport: { width: 1300, height: 1000 } })

  test('posts the example with the pasted key and no cookie', async ({ page }) => {
    const invocations = await stub(page)
    await open(page)

    await expect(page.getByTestId('test-request-could-not-place')).toContainText('Amount')
    await expect(page.getByTestId('test-request-api-key')).toHaveCount(0)
    await page.getByTestId('test-request-mode-key').check()
    await expect(page.getByTestId('test-request-missing-key')).toBeVisible()
    await page.getByTestId('test-request-api-key').fill('a-key')
    await expect(page.getByTestId('test-request-missing-key')).toHaveCount(0)
    await page.getByTestId('test-request-send').click()

    await expect(page.getByTestId('status-1')).toContainText('200')
    await expect(page.getByTestId('status-1')).toBeInViewport()
    await expect(page.getByTestId('response-1')).toContainText(
      'entityAnalysisModelInstanceEntryGuid',
    )
    await page.getByTestId('tab-http').click()
    await expect(page.getByTestId('request-1')).toContainText('X-API-KEY: <your API key>')
    await expect(page.getByTestId('request-1')).not.toContainText('a-key')
    expect(invocations).toHaveLength(1)

    const headers = await invocations[0]!.allHeaders()

    expect(headers['x-api-key']).toBe('a-key')
    expect(headers['cookie']).toBeUndefined()
    await expect(page.getByTestId('test-request-callback')).toHaveCount(0)
  })

  test('keeps drawing a long response while it is scrolled', async ({ page }) => {
    await stub(page, { example: { body: JSON.stringify(longDocument, null, 2) } })
    await page.route('**/api/Invoke/EntityAnalysisModel/**', (route) =>
      route.fulfill({ json: longDocument }),
    )
    await open(page)
    await page.getByTestId('test-request-send').click()

    const response = page.getByTestId('response-1')

    await expect(response).toContainText('"field1": 1')
    await expectDrawnWhileScrolling(response)

    const exchange = page.getByTestId('exchange-1')

    await exchange.getByRole('tab', { name: 'Response headers' }).click()
    await exchange.getByRole('tab', { name: 'Body' }).click()
    await expectDrawnWhileScrolling(response)

    for (const tab of ['tab-http', 'tab-curl']) {
      await page.getByTestId(tab).click()
      await expectDrawnWhileScrolling(page.getByTestId('request-1'))
    }
  })

  test('draws every part of a long body as it is scrolled to', async ({ page }) => {
    await stub(page, { example: { body: JSON.stringify(longDocument, null, 2) } })
    await open(page)
    await expect(page.getByTestId('test-request-body')).toBeVisible()

    await expectDrawnWhileScrolling(page.getByTestId('test-request-body'))
  })

  test('marks a replayed answer and keeps the key that asked for it', async ({ page }) => {
    const invocations = await stub(page)
    await page.route('**/api/Invoke/EntityAnalysisModel/**', (route) => {
      invocations.push(route.request())

      return route.fulfill({
        json: {
          entityAnalysisModelInstanceEntryGuid: entry,
          ...(invocations.length > 1 ? { IdempotentReplayed: true } : {}),
        },
      })
    })
    await open(page)

    await page.getByTestId('tab-headers').click()
    await page.getByTestId('test-request-add-idempotency').click()
    await page.getByTestId('test-request-send').click()
    await expect(page.getByTestId('status-1')).toBeVisible()
    await expect(page.getByTestId('replayed-1')).toHaveCount(0)
    await page.getByTestId('test-request-send').click()

    await expect(page.getByTestId('replayed-1')).toBeVisible()
    const keys = await Promise.all(
      invocations.map(async (request) => (await request.allHeaders())['idempotency-key']),
    )

    expect(keys[0]).toMatch(/^[0-9a-f]{32}$/)
    expect(keys[1]).toBe(keys[0])
  })

  test('collects an asynchronous result at once as a second exchange', async ({ page }) => {
    const invocations = await stub(page)
    await open(page)

    await page.getByTestId('test-request-async').check()
    await expect(page.getByTestId('test-request-url')).toHaveValue(/\/Async$/)
    await page.getByTestId('test-request-send').click()

    await expect(page.getByTestId('exchange-2')).toBeVisible()
    await expect(page.getByTestId('line-2')).toContainText(`/Callback/${entry}?timeout=10`)
    await page.getByTestId('tab-http').click()
    await expect(page.getByTestId('request-2')).toContainText(`/Callback/${entry}?timeout=10`)
    expect(invocations.map((request) => request.method())).toEqual(['POST', 'GET'])

    await expect(page.getByTestId('test-request-callback')).toHaveCount(0)

    await page.getByTestId('test-request-exchange-1').check()
    await expect(page.getByTestId('line-1')).toContainText('/Async')
    await expect(page.getByTestId('exchange-2')).toHaveCount(0)
  })

  test('edits the body in the coloured editor and sends what was typed', async ({ page }) => {
    const invocations = await stub(page)
    await open(page)

    const body = page.getByTestId('test-request-body')

    await expect(body.locator('.cm-line span').first()).toBeVisible()
    await body.locator('.cm-content').fill('{"TxnId":"2"}')
    await page.getByTestId('test-request-format').click()
    await expect(body).toContainText('"TxnId": "2"')
    await page.getByTestId('test-request-send').click()

    await expect(page.getByTestId('status-1')).toContainText('200')
    expect(invocations[0]!.postData()).toBe('{\n  "TxnId": "2"\n}')
  })

  test('puts the response beside the request when wide and beneath it when narrow', async ({
    page,
  }) => {
    await stub(page)
    await open(page)

    const request = page.getByTestId('test-request-body')
    const response = page.getByTestId('test-request-awaiting')
    const wide = [await request.boundingBox(), await response.boundingBox()]

    expect(wide[1]!.x).toBeGreaterThan(wide[0]!.x + wide[0]!.width)
    await expect(response).toBeInViewport()

    await page.setViewportSize({ width: 420, height: 900 })

    const narrow = [await request.boundingBox(), await response.boundingBox()]

    expect(narrow[1]!.y).toBeGreaterThan(narrow[0]!.y + narrow[0]!.height)
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
    ).toBe(true)
  })

  test('cannot send when the proxy has no address', async ({ page }) => {
    await stub(page, { example: { enableProxy: true } })
    await open(page)

    await expect(page.getByTestId('test-request-not-configured')).toBeVisible()
    await expect(page.getByTestId('test-request-send')).toBeDisabled()
  })

  test('is not offered without the permission', async ({ page }) => {
    await stub(page, { permissions: [] })
    await page.goto('/models?path=EntityAnalysisModel:1,~test-request')

    await expect(page.getByTestId('model-test-request')).toHaveCount(0)
  })

  test('has no accessibility violations', async ({ page }) => {
    await stub(page)
    await open(page)
    await page.getByTestId('test-request-send').click()
    await expect(page.getByTestId('status-1')).toBeVisible()
    await settleAnimations(page)

    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
  })
})
