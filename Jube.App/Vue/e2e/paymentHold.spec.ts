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
import { me, stubHierarchy } from './hierarchyStub'
import { settleAnimations } from './support'

const guid = '44444444-4444-4444-4444-444444444444'
const address = '/models?path=EntityAnalysisModel:12,~holds'

interface Server {
  user: string
  stateId: number
  request: { actionId: number; reason: string; maker: string; version: number } | null
  decided: { actor: string; reason: string } | null
  posts: { path: string; body: unknown }[]
}

const hold = (server: Server) => ({
  id: 1,
  entityAnalysisModelInstanceEntryGuid: guid,
  entryKeyValue: 'ACC-441',
  referenceDate: '2026-11-20T09:00:00Z',
  stateId: server.stateId,
  rangeName: 'High value',
  elevation: 4,
  stampedDate: '2026-11-20T09:00:00Z',
  decision: server.decided
    ? {
        actor: server.decided.actor,
        reason: server.decided.reason,
        date: '2026-11-20T10:00:00Z',
        releaseHookId: 1,
        releaseHookName: 'Core banking',
        httpStatus: 200,
        approvers: [server.decided.actor],
      }
    : null,
  legs: [],
  releaseHookName: 'Core banking',
  refuseCallsHook: false,
  dueDate: null,
  request: server.request
    ? {
        id: 7,
        version: server.request.version,
        actionId: server.request.actionId,
        reason: server.request.reason,
        maker: server.request.maker,
        createdDate: '2026-11-20T09:30:00Z',
        statusId: 1,
        approvers: [],
        approvalsRequired: 1,
        note: null,
        canApprove: server.user !== server.request.maker,
        canApply: false,
        canRetract: server.user === server.request.maker,
        canResubmit: false,
      }
    : null,
})

async function stub(page: Page, permissions: number[] = [6, 92]) {
  const server: Server = { user: 'maker', stateId: 1, request: null, decided: null, posts: [] }

  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await stubHierarchy(page)
  await page.route('**/api/Me', (route) =>
    route.fulfill({ json: { ...me, userName: server.user, permissions } }),
  )
  await page.route('**/api/PaymentHold/ByEntityAnalysisModelId/12**', (route) => {
    const wanted = Number(new URL(route.request().url()).searchParams.get('stateId') ?? 0)

    return route.fulfill({
      json: {
        rows: wanted === 0 || wanted === server.stateId ? [hold(server)] : [],
        nextCursor: null,
        canRequest: true,
      },
    })
  })
  await page.route('**/api/PaymentHold/Request', (route) => {
    const body = route.request().postDataJSON() as { actionId: number; reason: string }

    server.posts.push({ path: 'Request', body })
    server.request = {
      actionId: body.actionId,
      reason: body.reason,
      maker: server.user,
      version: 1,
    }

    return route.fulfill({ json: {} })
  })
  await page.route('**/api/PaymentHold/Approve', (route) => {
    server.posts.push({ path: 'Approve', body: route.request().postDataJSON() })
    server.decided = { actor: server.user, reason: server.request!.reason }
    server.stateId = 3
    server.request = null

    return route.fulfill({ json: { statusId: 4 } })
  })

  return server
}

test.describe('Payment hold release from the model', () => {
  test.use({ viewport: { width: 1500, height: 1200 } })

  test('a maker asks, a second person approves, and the payment is released', async ({ page }) => {
    const server = await stub(page)
    const card = page.getByTestId(`held-payment-${guid}`)

    await page.goto(address)
    await page.getByTestId('grid-expand').first().click()
    await card.getByTestId('held-payment-release').click()
    await expect(card.getByTestId('held-payment-confirm')).toBeDisabled()
    await card.getByTestId('held-payment-reason').fill('Customer confirmed by phone')
    await card.getByTestId('held-payment-confirm').click()

    await expect(card.getByTestId('held-payment-request')).toContainText(
      'Customer confirmed by phone',
    )
    await expect(card.getByTestId('held-payment-retract')).toBeVisible()
    await expect(card.getByTestId('held-payment-approve')).toHaveCount(0)
    await expect(card.getByTestId('held-payment-release')).toHaveCount(0)

    server.user = 'checker'
    await page.reload()
    await page.getByTestId('grid-expand').first().click()
    await card.getByTestId('held-payment-approve').click()

    await expect(page.getByTestId('held-payments-none')).toBeVisible()
    await page.getByTestId('held-payments-state').selectOption('3')
    await page.getByTestId('grid-expand').first().click()
    await expect(card.getByTestId('held-payment-decision')).toContainText('checker')
    await expect(card.getByTestId('held-payment-decision')).toContainText(
      'Customer confirmed by phone',
    )
    await expect(card.getByTestId('held-payment-request')).toHaveCount(0)
    expect(server.posts).toEqual([
      {
        path: 'Request',
        body: {
          entityAnalysisModelId: 12,
          entityAnalysisModelInstanceEntryGuid: guid,
          actionId: 1,
          reason: 'Customer confirmed by phone',
        },
      },
      { path: 'Approve', body: { id: 7, version: 1, note: null } },
    ])
  })

  test('is not offered to someone without a hold permission', async ({ page }) => {
    await stub(page, [6])
    await page.goto('/models?path=EntityAnalysisModel:12')

    await expect(page.getByTestId('beat-model')).toBeVisible()
    await expect(page.getByTestId('hub-open-holds')).toHaveCount(0)

    await stub(page)
    await page.reload()
    await expect(page.getByTestId('hub-open-holds')).toBeVisible()
  })

  test('has no accessibility violations with a request awaiting a decision', async ({ page }) => {
    const server = await stub(page)

    server.request = { actionId: 1, reason: 'Checked', maker: 'someone', version: 1 }
    await page.goto(address)
    await page.getByTestId('grid-expand').first().click()
    await expect(page.getByTestId('held-payment-approve')).toBeVisible()
    await settleAnimations(page)

    expect(
      (await new AxeBuilder({ page }).include('[data-testid="held-payments"]').analyze())
        .violations,
    ).toEqual([])
  })
})
