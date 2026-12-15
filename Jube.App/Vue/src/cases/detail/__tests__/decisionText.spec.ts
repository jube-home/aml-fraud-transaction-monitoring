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

import { afterEach, describe, expect, it } from 'vitest'
import type { DecisionDetail, DecisionRequest } from '../decisionApi'
import {
  approverState,
  dismissedStorageKey,
  failureKey,
  outcomeWindowHours,
  readDismissed,
  recentOutcomes,
  rememberDismissed,
  waitingKey,
} from '../decisionText'

afterEach(() => localStorage.removeItem(dismissedStorageKey))

const now = new Date('2026-11-20T12:00:00Z').getTime()

function request(patch: Partial<DecisionRequest>): DecisionRequest {
  return {
    id: 1,
    caseId: 1,
    kind: 1,
    state: 2,
    requester: 'ana',
    createdDate: '2026-11-20T08:00:00Z',
    decisionReason: null,
    decidedDate: '2026-11-20T10:00:00Z',
    ...patch,
  }
}

function detail(patch: Partial<DecisionDetail>): DecisionDetail {
  return {
    request: { ...request({}), decidedUser: null, decidedDate: null, errorCode: null },
    definitionKey: 'k',
    versionNumber: 1,
    diagramXml: null,
    activities: [],
    engineReachable: true,
    reviewers: [],
    ...patch,
  }
}

describe('recentOutcomes', () => {
  it('keeps settled requests inside the window, newest first, and drops pending, old and dismissed ones', () => {
    const rows = [
      request({ id: 1, decidedDate: '2026-11-19T10:00:00Z' }),
      request({ id: 2, decidedDate: '2026-11-20T11:00:00Z' }),
      request({ id: 3, state: 1, decidedDate: null }),
      request({ id: 4, decidedDate: '2026-11-10T10:00:00Z' }),
      request({ id: 5 }),
      request({ id: 6, decidedDate: null }),
    ]

    expect(recentOutcomes(rows, now, new Set([5])).map((r) => r.id)).toEqual([2, 1])
    expect(outcomeWindowHours).toBe(48)
  })
})

describe('failureKey', () => {
  it('only passes on codes the product has a sentence for', () => {
    expect(failureKey('start_failed')).toBe('start_failed')
    expect(failureKey('decision_stale')).toBe('decision_stale')
    expect(failureKey('StepRefused')).toBe('other')
    expect(failureKey(null)).toBe('other')
  })
})

describe('approverState', () => {
  it('reads who can approve from the detail', () => {
    expect(approverState(detail({}))).toBe('unknown')
    expect(
      approverState(detail({ approversKnown: true, viewerCanApprove: true, approverCount: 1 })),
    ).toBe('viewer')
    expect(
      approverState(
        detail({ approversKnown: true, requesterIsOnlyApprover: true, approverCount: 0 }),
      ),
    ).toBe('onlyRequester')
    expect(approverState(detail({ approversKnown: true, approverCount: 0 }))).toBe('nobody')
    expect(approverState(detail({ approversKnown: true, approverCount: 2 }))).toBe('named')
  })
})

describe('waitingKey', () => {
  it('picks the sentence for the kind of wait', () => {
    expect(waitingKey(detail({}))).toBe('waitingStart')
    expect(waitingKey(detail({ stepName: 's', waitingOnKind: 1, waitingOnName: 'r' }))).toBe(
      'waitingRole',
    )
    expect(waitingKey(detail({ stepName: 's', waitingOnKind: 2, waitingOnName: 'p' }))).toBe(
      'waitingPerson',
    )
    expect(waitingKey(detail({ stepName: 's', waitingOnKind: 3, waitingOnName: null }))).toBe(
      'waitingStep',
    )
  })
})

describe('dismissed outcomes', () => {
  it('remembers dismissals and survives unreadable storage', () => {
    expect(readDismissed().size).toBe(0)

    rememberDismissed(4)
    rememberDismissed(9)

    expect([...readDismissed()]).toEqual([4, 9])

    localStorage.setItem(dismissedStorageKey, '{not json')

    expect(readDismissed().size).toBe(0)
  })
})
