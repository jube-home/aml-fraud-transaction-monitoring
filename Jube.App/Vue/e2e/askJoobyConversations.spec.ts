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
import { bodyParams, setTheme, settleAnimations } from './support'

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [91] as number[],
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

const row = (patch: Record<string, unknown> = {}) => ({
  id: 301,
  guid: null,
  tenantRegistryId: 1,
  tenantName: 'Tenant one',
  title: 'Velocity rules',
  createdUser: 'sam',
  runAsUser: null,
  origin: 'User',
  createdDate: '2026-11-10T09:00:00',
  lastActivityDate: '2026-11-10T09:05:00',
  deleted: false,
  deletedDate: null,
  deletedUser: null,
  messages: 4,
  turns: 2,
  flagged: false,
  guardRejected: false,
  excerpt: 'How do I count [[velocity]] events?',
  caseId: null,
  processInstanceId: null,
  ...patch,
})

const list = (rows: unknown[], patch: Record<string, unknown> = {}) => ({
  landlord: false,
  hasMore: false,
  nextAfterId: null,
  rows,
  ...patch,
})

const isList = (url: URL) => url.pathname === '/api/AskJoobyConversationSearch'

const url = '/administration/ask-jooby/conversations'

test.describe('Ask Jooby conversation search', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('lists conversations with owner, origin, marks and the matched words', async ({ page }) => {
    await stub(page)
    await page.route(isList, (route) =>
      route.fulfill({
        json: list([
          row(),
          row({
            id: 302,
            title: null,
            origin: 'CaseNarrative',
            createdUser: 'AskJooby',
            runAsUser: 'Administrator',
            deleted: true,
            deletedUser: 'Administrator',
            flagged: true,
            excerpt: null,
            caseId: 77,
          }),
        ]),
      }),
    )
    await page.goto(url)

    await expect(page.getByTestId('adminAskJoobyConversations-page')).toBeVisible()
    await expect(page.getByTestId('conversations-open-301')).toHaveText('Velocity rules')
    await expect(page.getByTestId('conversations-origin-302')).toHaveText('Case narrative')
    await expect(page.getByTestId('conversations-marks-302')).toContainText('Deleted')
    await expect(page.locator('mark')).toHaveText('velocity')
    await expect(page.getByTestId('conversations-filter-tenant')).toHaveCount(0)
  })

  test('is denied to someone without the permission', async ({ page }) => {
    await stub(page, { permissions: [65, 89] })
    await page.goto(url)

    await expect(page.getByTestId('conversations-denied')).toBeVisible()
  })

  test('sends the applied filters to the server', async ({ page }) => {
    const seen: string[] = []

    await stub(page, { landlord: true })
    await page.route(isList, (route) => {
      seen.push(bodyParams(route).toString())

      return route.fulfill({ json: list([row()], { landlord: true }) })
    })
    await page.goto(url)
    await expect(page.getByTestId('conversations-open-301')).toBeVisible()

    await page.getByTestId('conversations-filter-text').fill('fraud ring')
    await page.getByTestId('conversations-filter-origin').selectOption('CaseTriage')
    await page.getByTestId('conversations-filter-state').selectOption('Both')
    await page.getByTestId('conversations-filter-tenant').fill('7')
    await page.getByTestId('conversations-filter-flagged').check()
    await page.getByTestId('conversations-apply').click()

    await expect.poll(() => seen.at(-1)).toContain('origin=CaseTriage')

    const sent = new URLSearchParams(seen.at(-1))

    expect(sent.get('text')).toBe('fraud ring')
    expect(sent.get('state')).toBe('Both')
    expect(sent.get('tenantRegistryId')).toBe('7')
    expect(sent.get('flagged')).toBe('true')
  })

  test('opens a conversation as a read only transcript', async ({ page }) => {
    const opened = row({
      deleted: true,
      deletedUser: 'sam',
      deletedDate: '2026-11-11T08:00:00',
      origin: 'CaseTriage',
      caseId: 77,
    })

    await stub(page)
    await page.route(isList, (route) => route.fulfill({ json: list([opened]) }))
    await page.route('**/api/AskJoobyConversationSearch/301', (route) =>
      route.fulfill({
        json: {
          summary: opened,
          entries: [
            {
              kind: 'Message',
              id: 1,
              role: 'User',
              text: 'How do I count velocity events?',
              createdDate: '2026-11-10T09:00:00+00:00',
              attachments: null,
            },
            {
              kind: 'Step',
              text: 'Grazing the Pasture',
              detail: null,
              iconId: null,
              createdDate: '2026-11-10T09:00:01+00:00',
            },
            {
              kind: 'Message',
              id: 2,
              role: 'Assistant',
              text: 'Use a TTL counter.',
              createdDate: '2026-11-10T09:00:05+00:00',
              attachments: null,
            },
          ],
        },
      }),
    )
    await page.goto(url)
    await page.getByTestId('conversations-open-301').click()

    await expect(page.getByTestId('adminAskJoobyConversation-record')).toBeVisible()
    await expect(page).toHaveURL(/path=conversation(:|%3A)301/)
    await expect(page.getByTestId('conversation-deleted')).toContainText('sam')
    await expect(page.getByTestId('conversation-message-2')).toContainText('Use a TTL counter.')
    await expect(page.getByTestId('conversation-case')).toHaveAttribute('href', '/cases/77')
    await expect(page.getByTestId('conversation-activity')).toHaveCount(0)

    await page.getByTestId('conversation-working').check()
    await expect(page.getByTestId('conversation-activity')).toContainText('Grazing the Pasture')

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stub(page)
    await page.route(isList, (route) =>
      route.fulfill({ json: list([row(), row({ id: 302, deleted: true, flagged: true })]) }),
    )
    await page.goto(url)
    await expect(page.getByTestId('conversations-open-301')).toBeVisible()

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }
  })
})
