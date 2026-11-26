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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import type { DecisionWaiting } from '../../cases/detail/decisionApi'
import DecisionWaitingPanel from '../DecisionWaitingPanel.vue'
import { byAttention, decisionWaitingItem, expiresSoon } from '../decisionWaitingGrid'
import {
  actionOf,
  cellOf,
  gridOrder,
  gridReady,
} from '../../components/__tests__/waitingGridSupport'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
})

const hours = (n: number) => new Date(Date.now() + n * 3_600_000).toISOString()

function row(patch: Partial<DecisionWaiting>): DecisionWaiting {
  return {
    id: 1,
    caseId: 9041,
    caseKeyValue: 'ACC-9041',
    kind: 1,
    requester: 'alex',
    createdDate: hours(-5),
    expiresDate: hours(72),
    definitionKey: 'close-review',
    definitionName: 'Close review',
    stepName: 'Approve the close',
    waitingOnKind: 1,
    waitingOnName: 'Supervisor',
    waitingSince: hours(-4),
    approversKnown: true,
    approverCount: 2,
    requesterIsOnlyApprover: false,
    hasIncident: false,
    ...patch,
  }
}

async function mount(
  rows: DecisionWaiting[],
  permissions: number[] = [1],
  withdrawn: number[] = [],
): Promise<Harness> {
  stub = stubApi([
    [
      'GET',
      /^\/api\/Me$/,
      () => ({
        status: 200,
        body: { userName: 'alex', tenantRegistryId: 1, permissions, landlord: false },
      }),
    ],
    ['GET', /^\/api\/CaseDecisionRequest\/Waiting$/, () => ({ status: 200, body: rows })],
    [
      'POST',
      /^\/api\/CaseDecisionRequest\/\d+\/Withdraw$/,
      (call) => {
        withdrawn.push(Number(call.path.split('/')[3]))

        return { status: 200, body: {} }
      },
    ],
  ])

  const page = { template: '<div></div>' }

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: page },
      { path: '/cases/:caseId', name: 'caseDetail', component: page },
    ],
  })

  await router.push('/')
  await router.isReady()

  const mounted = await mountWith(DecisionWaitingPanel, {}, [], [router])

  if (rows.length > 0) await gridReady(mounted.settle)

  return mounted
}

describe('DecisionWaitingPanel', () => {
  it('lists each pending request with its case, kind, process, step, who it waits for and who asked', async () => {
    harness = await mount([row({})])

    expect(cellOf('1', 'key').textContent).toBe('ACC-9041')
    expect(cellOf('1', 'kindLabel').textContent).toBe('Closing this case')
    expect(cellOf('1', 'process').textContent).toBe('Close review')
    expect(cellOf('1', 'stepName').textContent).toContain('Approve the close')
    expect(cellOf('1', 'stepName').textContent).toContain('Supervisor')
    expect(cellOf('1', 'requester').textContent).toBe('alex')
    expect(cellOf('1', 'createdIso').textContent).toContain('ago')
    expect(harness.byTestId('decision-waiting-count')!.textContent).toBe('1')
  })

  it('flags a request only its own requester could approve', async () => {
    harness = await mount([row({ approverCount: 0, requesterIsOnlyApprover: true })])

    expect(
      cellOf('1', 'attention').querySelector(
        '[data-testid="decision-waiting-flag-onlyRequester-1"]',
      ),
    ).not.toBeNull()
    expect(
      cellOf('1', 'attention').querySelector('[data-testid="decision-waiting-flag-nobody-1"]'),
    ).toBeNull()
  })

  it('flags a request nobody can approve, one that will expire soon and one whose process is stuck', async () => {
    harness = await mount([
      row({ id: 1, approverCount: 0 }),
      row({ id: 2, expiresDate: hours(3) }),
      row({ id: 3, hasIncident: true }),
    ])

    expect(
      cellOf('1', 'attention').querySelector('[data-testid="decision-waiting-flag-nobody-1"]'),
    ).not.toBeNull()
    expect(
      cellOf('2', 'attention').querySelector('[data-testid="decision-waiting-flag-expiresSoon-2"]'),
    ).not.toBeNull()
    expect(
      cellOf('3', 'attention').querySelector('[data-testid="decision-waiting-flag-stuck-3"]'),
    ).not.toBeNull()
  })

  it('puts the requests that need attention first and then the oldest', async () => {
    harness = await mount([
      row({ id: 1, createdDate: hours(-10) }),
      row({ id: 2, createdDate: hours(-2) }),
      row({ id: 3, createdDate: hours(-1), approverCount: 0 }),
    ])

    expect(gridOrder()).toEqual(['3', '1', '2'])
  })

  it('says when a request never expires and when the process has not reached a step', async () => {
    harness = await mount([
      row({ expiresDate: null, stepName: null, waitingOnKind: null, waitingOnName: null }),
    ])

    expect(cellOf('1', 'expiresIso').textContent).toBe('Never')
    expect(cellOf('1', 'stepName').textContent).toContain('No step yet')
  })

  it('offers withdraw to the requester and to an administrator of process incidents only', async () => {
    harness = await mount([row({ id: 1, requester: 'alex' }), row({ id: 2, requester: 'sam' })])

    expect(cellOf('1', 'actions').querySelectorAll('button')).toHaveLength(2)
    expect(cellOf('2', 'actions').querySelectorAll('button')).toHaveLength(1)

    harness.unmount()
    stub?.restore()

    harness = await mount([row({ id: 2, requester: 'sam' })], [1, 84])

    expect(cellOf('2', 'actions').querySelectorAll('button')).toHaveLength(2)
  })

  it('withdraws a request from the list', async () => {
    const withdrawn: number[] = []

    harness = await mount([row({ id: 5 })], [1], withdrawn)

    const buttons = cellOf('5', 'actions').querySelectorAll('button')

    ;(buttons[1] as HTMLButtonElement).click()
    await harness.settle()

    expect(withdrawn).toEqual([5])
    expect(actionOf('5')).not.toBeNull()
  })

  it('shows an empty list and not an error when nothing is waiting', async () => {
    harness = await mount([])

    expect(harness.byTestId('decision-waiting-count')!.textContent).toBe('0')
  })

  it('shows nothing and asks for nothing without the case permission', async () => {
    harness = await mount([row({})], [82])

    expect(harness.byTestId('decision-waiting-count')).toBeNull()
    expect(stub?.calls.some((c) => c.path.includes('/Waiting'))).toBe(false)
  })
})

describe('decision waiting rows', () => {
  const t = (key: string) => key

  it('knows what expires within a day', () => {
    const now = Date.now()

    expect(expiresSoon(null, now)).toBe(false)
    expect(expiresSoon(hours(23), now)).toBe(true)
    expect(expiresSoon(hours(30), now)).toBe(false)
    expect(expiresSoon(hours(-1), now)).toBe(true)
  })

  it('does not accuse the requester when the people who can approve are not known', () => {
    const item = decisionWaitingItem(
      row({ approversKnown: false, approverCount: 0, requesterIsOnlyApprover: false }),
      {
        t,
        nowMs: Date.now(),
        href: null,
        userName: 'alex',
        administrator: false,
      },
    )

    expect(item.nobody).toBe(false)
    expect(item.onlyRequester).toBe(false)
    expect(byAttention(item, item)).toBe(0)
  })
})
