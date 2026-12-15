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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../checklist/__tests__/support'
import CaseDecisionBanner from '../CaseDecisionBanner.vue'
import {
  blockedProcesses,
  decisionPending,
  gateUnavailable,
  noteBlocked,
  noteDecision,
  noteGateRefusal,
  sentNotice,
  type DecisionDetail,
  type DecisionRequest,
} from '../decisionApi'
import { dismissedStorageKey } from '../decisionText'
import { ApiError } from '../../../api/useApi'

const me = vi.fn()

vi.mock('../../../auth/me', async (original) => ({
  ...(await original<typeof import('../../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-decision-test'], queryFn: () => me() },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

function request(overrides: Partial<DecisionRequest> = {}): DecisionRequest {
  return {
    id: 7,
    caseId: 12,
    kind: 1,
    state: 1,
    requester: 'ana',
    createdDate: '2026-11-18T09:00:00Z',
    decisionReason: null,
    ...overrides,
  }
}

describe('decision helpers', () => {
  it('recognises a pending result and a refused gate and nothing else', () => {
    expect(decisionPending({ code: 'DecisionPending', requestId: 7 })).toBe(true)
    expect(decisionPending({ id: 3 })).toBe(false)
    expect(decisionPending(null)).toBe(false)
    expect(decisionPending('DecisionPending')).toBe(false)

    expect(gateUnavailable(new ApiError(503, { code: 'DecisionGateUnavailable' }))).toBe(true)
    expect(gateUnavailable(new ApiError(503, { code: 'Other' }))).toBe(false)
    expect(gateUnavailable(new ApiError(409, { code: 'DecisionGateUnavailable' }))).toBe(false)
    expect(gateUnavailable(new Error('x'))).toBe(false)
  })
})

describe('decision notices', () => {
  const translate = (key: string) => key

  it('tells the person a pending result was sent for review and refreshes the banner', () => {
    const info = vi.fn(() => 1)
    const invalidate = vi.fn()
    const client = { invalidateQueries: invalidate } as unknown as Parameters<
      typeof noteDecision
    >[3]

    expect(
      noteDecision({ code: 'DecisionPending' }, { info, error: vi.fn() }, translate, client, 9),
    ).toBe(true)
    expect(info).toHaveBeenCalledWith('caseDetail.decision.sent')
    expect(invalidate).toHaveBeenCalled()

    info.mockClear()

    expect(noteDecision({ id: 1 }, { info, error: vi.fn() }, translate, client, 9)).toBe(false)
    expect(info).not.toHaveBeenCalled()
  })

  it('explains a refused gate and leaves every other error to the caller', () => {
    const error = vi.fn(() => 1)

    expect(
      noteGateRefusal(
        new ApiError(503, { code: 'DecisionGateUnavailable' }),
        { info: vi.fn(), error },
        translate,
      ),
    ).toBe(true)
    expect(error).toHaveBeenCalledWith('caseDetail.decision.unavailable')
    expect(noteGateRefusal(new ApiError(500, {}), { info: vi.fn(), error }, translate)).toBe(false)
  })
})

describe('completion policy refusals', () => {
  it('reads which processes hold a case and what it was trying to do', () => {
    expect(
      blockedProcesses(
        new ApiError(409, { code: 'ProcessBlocksAction', processes: ['a', 'b'], action: 'leave' }),
      ),
    ).toEqual({ processes: ['a', 'b'], action: 'leave' })
    expect(blockedProcesses(new ApiError(409, { code: 'ProcessBlocksAction' }))).toEqual({
      processes: [],
      action: 'close',
    })
    expect(blockedProcesses(new ApiError(409, { code: 'Conflict' }))).toBeNull()
    expect(blockedProcesses(new ApiError(500, { code: 'ProcessBlocksAction' }))).toBeNull()
  })

  it('tells the person which kind of action is held and by what', () => {
    const error = vi.fn(() => 1)
    const t = (key: string, named?: Record<string, unknown>) => `${key}:${String(named?.processes)}`

    expect(
      noteBlocked(
        new ApiError(409, { code: 'ProcessBlocksAction', processes: ['a'], action: 'close' }),
        { info: vi.fn(), error },
        t,
      ),
    ).toBe(true)
    expect(error).toHaveBeenCalledWith('caseDetail.policy.blockedClose:a')
    expect(noteBlocked(new ApiError(409, { code: 'Conflict' }), { info: vi.fn(), error }, t)).toBe(
      false,
    )
  })
})

describe('CaseDecisionBanner', () => {
  it('shows nothing when no decision is pending', async () => {
    me.mockResolvedValue({ userName: 'ana', permissions: [1], landlord: false })
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: 'ana' })

    expect(harness.byTestId('decision-banner')).toBeNull()
  })

  it('asks only for pending requests of this case', async () => {
    me.mockResolvedValue({ userName: 'ana', permissions: [1], landlord: false })
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: 'ana' })

    const call = api.calls.find((c) => c.path.startsWith('/api/CaseDecisionRequest'))

    expect(call?.path).toBe('/api/CaseDecisionRequest/Search')
    expect(call?.body).toEqual({ caseId: 12, stateId: 1 })
  })

  it('lets the requester withdraw a pending request', async () => {
    me.mockResolvedValue({ userName: 'ana', permissions: [1], landlord: false })
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [request()] })],
      [
        'POST',
        /\/api\/CaseDecisionRequest\/7\/Withdraw$/,
        () => ({ status: 200, body: request({ state: 6 }) }),
      ],
    ])
    harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: 'ana' })

    expect(harness.byTestId('decision-pending')).not.toBeNull()

    const button = harness.byTestId('decision-withdraw') as HTMLButtonElement

    expect(button).not.toBeNull()
    button.click()
    await harness.settle()

    expect(api.calls.some((c) => c.method === 'POST' && c.path.endsWith('/7/Withdraw'))).toBe(true)
  })

  it('hides withdraw from other people unless they administer process incidents', async () => {
    me.mockResolvedValue({ userName: 'ben', permissions: [1], landlord: false })
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [request()] })],
    ])
    harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: 'ben' })

    expect(harness.byTestId('decision-pending')).not.toBeNull()
    expect(harness.byTestId('decision-withdraw')).toBeNull()
  })

  it('shows withdraw to an administrator of process incidents', async () => {
    me.mockResolvedValue({ userName: 'ben', permissions: [1, 84], landlord: false })
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [request()] })],
    ])
    harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: 'ben' })

    expect(harness.byTestId('decision-withdraw')).not.toBeNull()
  })
})

function detail(overrides: Partial<DecisionDetail> = {}): DecisionDetail {
  return {
    request: { ...request(), decidedUser: null, decidedDate: null, errorCode: null },
    definitionKey: 'close-review',
    definitionName: 'Close review',
    versionNumber: 1,
    diagramXml: '<x/>',
    activities: [],
    engineReachable: true,
    reviewers: [],
    stepName: 'Approve the close',
    waitingOnKind: 1,
    waitingOnName: 'Supervisor',
    waitingSince: new Date(Date.now() - 90 * 60_000).toISOString(),
    approversKnown: true,
    approverCount: 2,
    approvers: ['ben', 'cara'],
    requesterIsOnlyApprover: false,
    viewerCanApprove: false,
    ...overrides,
  }
}

async function mountPending(
  user: string,
  patch: Partial<DecisionDetail>,
  expiresDate: string | null = '2026-11-25T09:00:00Z',
) {
  me.mockResolvedValue({ userName: user, permissions: [1], landlord: false })
  api = stubApi([
    [
      'POST',
      /\/api\/CaseDecisionRequest\/Search$/,
      () => ({ status: 200, body: [{ ...request(), expiresDate }] }),
    ],
    ['GET', /\/api\/CaseDecisionRequest\/7\/Detail$/, () => ({ status: 200, body: detail(patch) })],
  ])
  harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: user })
}

describe('CaseDecisionBanner enrichment', () => {
  it('says what is being decided, by which process, where it waits and for whom', async () => {
    await mountPending('ana', {})

    expect(harness?.byTestId('decision-process')?.textContent).toContain('Close review')
    expect(harness?.byTestId('decision-waiting')?.textContent).toContain('Approve the close')
    expect(harness?.byTestId('decision-waiting')?.textContent).toContain('Supervisor')
    expect(harness?.byTestId('decision-waiting')?.textContent).toContain('1.5 h')
  })

  it('states the expiry date and what happens at expiry, or that there is none', async () => {
    await mountPending('ana', {})

    expect(harness?.byTestId('decision-expiry')?.textContent).toContain('expires')

    harness?.unmount()
    api?.restore()

    await mountPending('ana', {}, null)

    expect(harness?.byTestId('decision-expiry')?.textContent).toContain('does not expire by itself')
  })

  it('tells the requester someone else must approve and names who can', async () => {
    await mountPending('ana', {})

    expect(harness?.byTestId('decision-four-eyes')?.textContent).toContain('other than you')
    expect(harness?.byTestId('decision-approvers')?.textContent).toContain('ben, cara')
    expect(harness?.byTestId('decision-you-can-approve')).toBeNull()
  })

  it('counts the people it does not name', async () => {
    await mountPending('ana', { approverCount: 5 })

    expect(harness?.byTestId('decision-approvers')?.textContent).toContain('3 more')
  })

  it('tells an eligible approver they can act from the case and not who else can', async () => {
    await mountPending('ben', { viewerCanApprove: true })

    expect(harness?.byTestId('decision-four-eyes')?.textContent).toContain('other than ana')
    expect(harness?.byTestId('decision-you-can-approve')).not.toBeNull()
    expect(harness?.byTestId('decision-approvers')).toBeNull()
    expect(harness?.byTestId('decision-withdraw')).toBeNull()
  })

  it('says the request is stuck when the requester is the only person who could approve it', async () => {
    await mountPending('ana', { approverCount: 0, approvers: [], requesterIsOnlyApprover: true })

    expect(harness?.byTestId('decision-only-requester')?.textContent).toContain(
      'only person who could approve',
    )
    expect(harness?.byTestId('decision-withdraw')).not.toBeNull()
  })

  it('names the requester to everyone else when they are the only possible approver', async () => {
    await mountPending('ben', { approverCount: 0, approvers: [], requesterIsOnlyApprover: true })

    expect(harness?.byTestId('decision-only-requester')?.textContent).toContain(
      'ana is the only person',
    )
  })

  it('says when nobody at all can approve it', async () => {
    await mountPending('ana', { approverCount: 0, approvers: [] })

    expect(harness?.byTestId('decision-nobody')).not.toBeNull()
    expect(harness?.byTestId('decision-only-requester')).toBeNull()
  })

  it('says nothing about approvers when the step does not wait for a role or a person', async () => {
    await mountPending('ana', { approversKnown: false, waitingOnKind: 3, waitingOnName: null })

    expect(harness?.byTestId('decision-approvers')).toBeNull()
    expect(harness?.byTestId('decision-nobody')).toBeNull()
    expect(harness?.byTestId('decision-waiting')?.textContent).toContain('Approve the close')
  })

  it('still shows what was asked when the detail cannot be read', async () => {
    me.mockResolvedValue({ userName: 'ana', permissions: [1], landlord: false })
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [request()] })],
    ])
    harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: 'ana' })

    expect(harness.byTestId('decision-pending')).not.toBeNull()
    expect(harness.byTestId('decision-waiting')).toBeNull()
  })

  it('makes no detail request when nothing is pending', async () => {
    me.mockResolvedValue({ userName: 'ana', permissions: [1], landlord: false })
    api = stubApi([
      ['POST', /\/api\/CaseDecisionRequest\/Search$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: 'ana' })

    expect(api.calls.some((c) => c.path.includes('/Detail'))).toBe(false)
  })
})

describe('CaseDecisionBanner outcomes', () => {
  const settled = (state: number, patch: Partial<DecisionRequest> = {}): DecisionRequest =>
    request({
      state,
      decidedUser: 'ben',
      decidedDate: new Date(Date.now() - 3_600_000).toISOString(),
      ...patch,
    })

  async function mountSettled(rows: DecisionRequest[]) {
    me.mockResolvedValue({ userName: 'ana', permissions: [1], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/CaseDecisionRequest\/Search$/,
        (call) => ({ status: 200, body: call.path.includes('state=1') ? [] : rows }),
      ],
    ])
    harness = await mountWith(CaseDecisionBanner, { caseId: 12, userName: 'ana' })
  }

  it('shows an applied decision after the fact', async () => {
    await mountSettled([settled(2)])

    expect(harness?.byTestId('decision-outcome-7')?.textContent).toContain('approved and applied')
  })

  it('shows a rejection with its reason and the person who settled it', async () => {
    await mountSettled([settled(3, { decisionReason: 'not enough evidence' })])

    const text = harness?.byTestId('decision-outcome-7')?.textContent ?? ''

    expect(text).toContain('rejected')
    expect(text).toContain('not enough evidence')
    expect(text).toContain('ben')
  })

  it('shows an expiry, a withdrawal and a failure with a plain reason', async () => {
    await mountSettled([
      settled(4, { id: 7 }),
      settled(6, { id: 8 }),
      settled(5, { id: 9, errorCode: 'decision_stale' }),
    ])

    expect(harness?.byTestId('decision-outcome-7')?.textContent).toContain('expired')
    expect(harness?.byTestId('decision-outcome-8')?.textContent).toContain('withdrawn')
    expect(harness?.byTestId('decision-outcome-9')?.textContent).toContain(
      'case changed after the request',
    )
  })

  it('does not echo a database or engine message for an unknown failure code', async () => {
    await mountSettled([settled(5, { errorCode: 'ERROR: relation "x" does not exist' })])

    const text = harness?.byTestId('decision-outcome-7')?.textContent ?? ''

    expect(text).toContain('refused when it was applied')
    expect(text).not.toContain('relation')
  })

  it('leaves out an outcome older than the window and one the person dismissed', async () => {
    localStorage.setItem(dismissedStorageKey, JSON.stringify([8]))
    await mountSettled([
      settled(2, { id: 7, decidedDate: new Date(Date.now() - 4 * 86_400_000).toISOString() }),
      settled(2, { id: 8 }),
      settled(2, { id: 9 }),
    ])

    expect(harness?.byTestId('decision-outcome-7')).toBeNull()
    expect(harness?.byTestId('decision-outcome-8')).toBeNull()
    expect(harness?.byTestId('decision-outcome-9')).not.toBeNull()

    localStorage.removeItem(dismissedStorageKey)
  })

  it('removes an outcome when it is dismissed and remembers it', async () => {
    localStorage.removeItem(dismissedStorageKey)
    await mountSettled([settled(2)])
    ;(harness?.byTestId('decision-dismiss-7') as HTMLButtonElement).click()
    await harness?.settle()

    expect(harness?.byTestId('decision-outcome-7')).toBeNull()
    expect(localStorage.getItem(dismissedStorageKey)).toBe('[7]')

    localStorage.removeItem(dismissedStorageKey)
  })
})

describe('sentNotice', () => {
  const t = (key: string, named?: Record<string, unknown>) => `${key}:${String(named?.kind ?? '')}`

  it('names what was sent when the result carries a kind and falls back otherwise', () => {
    expect(sentNotice({ code: 'DecisionPending', kind: 1 }, t)).toBe(
      'caseDetail.decision.sentFor:caseDetail.decision.kinds.1:',
    )
    expect(sentNotice({ code: 'DecisionPending' }, t)).toBe('caseDetail.decision.sent:')
    expect(sentNotice({ kind: 99 }, t)).toBe('caseDetail.decision.sent:')
  })
})
