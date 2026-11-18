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

import {afterEach, describe, expect, it, vi} from 'vitest'
import {mountWith, stubApi, type Harness} from '../../checklist/__tests__/support'
import CaseDecisionBanner from '../CaseDecisionBanner.vue'
import {
  blockedProcesses,
  decisionPending,
  gateUnavailable,
  noteBlocked,
  noteDecision,
  noteGateRefusal,
  type DecisionRequest,
} from '../decisionApi'
import {ApiError} from '../../../api/useApi'

const me = vi.fn()

vi.mock('../../../auth/me', async (original) => ({
  ...(await original<typeof import('../../../auth/me')>()),
  meQueryOptions: {queryKey: ['me-decision-test'], queryFn: () => me()},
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
    expect(decisionPending({code: 'DecisionPending', requestId: 7})).toBe(true)
    expect(decisionPending({id: 3})).toBe(false)
    expect(decisionPending(null)).toBe(false)
    expect(decisionPending('DecisionPending')).toBe(false)

    expect(gateUnavailable(new ApiError(503, {code: 'DecisionGateUnavailable'}))).toBe(true)
    expect(gateUnavailable(new ApiError(503, {code: 'Other'}))).toBe(false)
    expect(gateUnavailable(new ApiError(409, {code: 'DecisionGateUnavailable'}))).toBe(false)
    expect(gateUnavailable(new Error('x'))).toBe(false)
  })
})

describe('decision notices', () => {
  const translate = (key: string) => key

  it('tells the person a pending result was sent for review and refreshes the banner', () => {
    const info = vi.fn(() => 1)
    const invalidate = vi.fn()
    const client = {invalidateQueries: invalidate} as unknown as Parameters<typeof noteDecision>[3]

    expect(noteDecision({code: 'DecisionPending'}, {info, error: vi.fn()}, translate, client, 9)).toBe(true)
    expect(info).toHaveBeenCalledWith('caseDetail.decision.sent')
    expect(invalidate).toHaveBeenCalled()

    info.mockClear()

    expect(noteDecision({id: 1}, {info, error: vi.fn()}, translate, client, 9)).toBe(false)
    expect(info).not.toHaveBeenCalled()
  })

  it('explains a refused gate and leaves every other error to the caller', () => {
    const error = vi.fn(() => 1)

    expect(noteGateRefusal(new ApiError(503, {code: 'DecisionGateUnavailable'}), {info: vi.fn(), error}, translate)).toBe(true)
    expect(error).toHaveBeenCalledWith('caseDetail.decision.unavailable')
    expect(noteGateRefusal(new ApiError(500, {}), {info: vi.fn(), error}, translate)).toBe(false)
  })
})

describe('completion policy refusals', () => {
  it('reads which processes hold a case and what it was trying to do', () => {
    expect(blockedProcesses(new ApiError(409, {code: 'ProcessBlocksAction', processes: ['a', 'b'], action: 'leave'})))
      .toEqual({processes: ['a', 'b'], action: 'leave'})
    expect(blockedProcesses(new ApiError(409, {code: 'ProcessBlocksAction'}))).toEqual({processes: [], action: 'close'})
    expect(blockedProcesses(new ApiError(409, {code: 'Conflict'}))).toBeNull()
    expect(blockedProcesses(new ApiError(500, {code: 'ProcessBlocksAction'}))).toBeNull()
  })

  it('tells the person which kind of action is held and by what', () => {
    const error = vi.fn(() => 1)
    const t = (key: string, named?: Record<string, unknown>) => `${key}:${String(named?.processes)}`

    expect(noteBlocked(new ApiError(409, {code: 'ProcessBlocksAction', processes: ['a'], action: 'close'}), {info: vi.fn(), error}, t)).toBe(true)
    expect(error).toHaveBeenCalledWith('caseDetail.policy.blockedClose:a')
    expect(noteBlocked(new ApiError(409, {code: 'Conflict'}), {info: vi.fn(), error}, t)).toBe(false)
  })
})

describe('CaseDecisionBanner', () => {
  it('shows nothing when no decision is pending', async () => {
    me.mockResolvedValue({userName: 'ana', permissions: [1], landlord: false})
    api = stubApi([['GET', /\/api\/CaseDecisionRequest\?/, () => ({status: 200, body: []})]])
    harness = await mountWith(CaseDecisionBanner, {caseId: 12, userName: 'ana'})

    expect(harness.byTestId('decision-banner')).toBeNull()
  })

  it('asks only for pending requests of this case', async () => {
    me.mockResolvedValue({userName: 'ana', permissions: [1], landlord: false})
    api = stubApi([['GET', /\/api\/CaseDecisionRequest\?/, () => ({status: 200, body: []})]])
    harness = await mountWith(CaseDecisionBanner, {caseId: 12, userName: 'ana'})

    const call = api.calls.find((c) => c.path.startsWith('/api/CaseDecisionRequest'))

    expect(call?.path).toContain('caseId=12')
    expect(call?.path).toContain('state=1')
  })

  it('lets the requester withdraw a pending request', async () => {
    me.mockResolvedValue({userName: 'ana', permissions: [1], landlord: false})
    api = stubApi([
      ['GET', /\/api\/CaseDecisionRequest\?/, () => ({status: 200, body: [request()]})],
      ['POST', /\/api\/CaseDecisionRequest\/7\/Withdraw$/, () => ({status: 200, body: request({state: 6})})],
    ])
    harness = await mountWith(CaseDecisionBanner, {caseId: 12, userName: 'ana'})

    expect(harness.byTestId('decision-pending')).not.toBeNull()

    const button = harness.byTestId('decision-withdraw') as HTMLButtonElement

    expect(button).not.toBeNull()
    button.click()
    await harness.settle()

    expect(api.calls.some((c) => c.method === 'POST' && c.path.endsWith('/7/Withdraw'))).toBe(true)
  })

  it('hides withdraw from other people unless they administer process incidents', async () => {
    me.mockResolvedValue({userName: 'ben', permissions: [1], landlord: false})
    api = stubApi([['GET', /\/api\/CaseDecisionRequest\?/, () => ({status: 200, body: [request()]})]])
    harness = await mountWith(CaseDecisionBanner, {caseId: 12, userName: 'ben'})

    expect(harness.byTestId('decision-pending')).not.toBeNull()
    expect(harness.byTestId('decision-withdraw')).toBeNull()
  })

  it('shows withdraw to an administrator of process incidents', async () => {
    me.mockResolvedValue({userName: 'ben', permissions: [1, 84], landlord: false})
    api = stubApi([['GET', /\/api\/CaseDecisionRequest\?/, () => ({status: 200, body: [request()]})]])
    harness = await mountWith(CaseDecisionBanner, {caseId: 12, userName: 'ben'})

    expect(harness.byTestId('decision-withdraw')).not.toBeNull()
  })
})
