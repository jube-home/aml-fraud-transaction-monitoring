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

import type { QueryClient } from '@tanstack/vue-query'
import { ApiError, useApi } from '../../api/useApi'
import type { HistoryMarkers, ProcessActivity } from '../../process/instanceApi'

export const administerPermission = 84
export const pendingState = 1

export interface DecisionRequest {
  id: number
  caseId: number
  kind: number
  state: number
  requester: string
  processInstanceId?: number | null
  createdDate: string
  decisionReason: string | null
  expiresDate?: string | null
  decidedUser?: string | null
  decidedDate?: string | null
  errorCode?: string | null
}

export interface DecisionReviewer {
  user: string
  date: string | null
}

export interface DecisionDetail {
  request: DecisionRequest & {
    decidedUser: string | null
    decidedDate: string | null
    errorCode: string | null
  }
  definitionKey: string | null
  definitionName?: string | null
  versionNumber: number
  diagramXml: string | null
  activities: ProcessActivity[]
  engineReachable: boolean
  reviewers: DecisionReviewer[]
  stepName?: string | null
  waitingOnKind?: number | null
  waitingOnName?: string | null
  waitingSince?: string | null
  approversKnown?: boolean
  approverCount?: number
  approvers?: string[]
  requesterIsOnlyApprover?: boolean
  viewerCanApprove?: boolean
}

export interface DecisionWaiting {
  id: number
  caseId: number
  caseKeyValue: string | null
  kind: number
  requester: string
  createdDate: string
  expiresDate: string | null
  definitionKey: string | null
  definitionName: string | null
  stepName: string | null
  waitingOnKind: number | null
  waitingOnName: string | null
  waitingSince: string | null
  approversKnown: boolean
  approverCount: number
  requesterIsOnlyApprover: boolean
  hasIncident: boolean
}

export const waitingOnRole = 1
export const waitingOnPerson = 2
export const decisionWaitingKey = ['service', 'CaseDecisionRequest', 'waiting'] as const

export const decisionAllKey = (caseId: number) =>
  ['service', 'CaseDecisionRequest', 'all', caseId] as const
export const decisionDetailKey = (id: number) =>
  ['service', 'CaseDecisionRequest', 'detail', id] as const

export function progressMarkers(activities: ProcessActivity[]): HistoryMarkers {
  const completed = new Set<string>()
  const active = new Set<string>()

  for (const activity of activities) {
    if (activity.cancelled) continue
    if (activity.endTime === null) active.add(activity.activityId)
    else completed.add(activity.activityId)
  }

  for (const id of active) completed.delete(id)

  return { completed: [...completed], active: [...active], incident: [] }
}

export const decisionKey = (caseId: number) =>
  ['service', 'CaseDecisionRequest', 'pending', caseId] as const

function record(value: unknown): Record<string, unknown> | null {
  return typeof value === 'object' && value !== null ? (value as Record<string, unknown>) : null
}

export function decisionPending(result: unknown): boolean {
  return record(result)?.code === 'DecisionPending'
}

export function gateUnavailable(error: unknown): boolean {
  return (
    error instanceof ApiError &&
    error.status === 503 &&
    record(error.body)?.code === 'DecisionGateUnavailable'
  )
}

interface Notices {
  info: (text: string) => number
  error: (text: string) => number
}

export function sentNotice(
  result: unknown,
  t: (key: string, named?: Record<string, unknown>) => string,
): string {
  const kind = record(result)?.kind

  return typeof kind === 'number' && kind >= 1 && kind <= 8
    ? t('caseDetail.decision.sentFor', { kind: t(`caseDetail.decision.kinds.${kind}`) })
    : t('caseDetail.decision.sent')
}

export function noteDecision(
  result: unknown,
  notices: Notices,
  t: (key: string, named?: Record<string, unknown>) => string,
  client: QueryClient,
  caseId: number,
): boolean {
  if (!decisionPending(result)) return false

  notices.info(sentNotice(result, t))
  void client.invalidateQueries({ queryKey: decisionKey(caseId) })
  void client.invalidateQueries({ queryKey: decisionAllKey(caseId) })

  return true
}

export function stepGateUnavailable(error: unknown): boolean {
  return (
    error instanceof ApiError &&
    error.status === 503 &&
    record(error.body)?.code === 'ProcessStepGateUnavailable'
  )
}

export function noteGateRefusal(
  error: unknown,
  notices: Notices,
  t: (key: string) => string,
): boolean {
  if (stepGateUnavailable(error)) {
    notices.error(t('caseDetail.checklist.gate.stepsUnavailable'))

    return true
  }

  if (!gateUnavailable(error)) return false

  notices.error(t('caseDetail.decision.unavailable'))

  return true
}

export function blockedProcesses(error: unknown): { processes: string[]; action: string } | null {
  if (!(error instanceof ApiError) || error.status !== 409) return null

  const body = record(error.body)

  if (body?.code !== 'ProcessBlocksAction') return null

  return {
    processes: Array.isArray(body.processes) ? body.processes.map(String) : [],
    action: body.action === 'leave' ? 'leave' : 'close',
  }
}

export function noteBlocked(
  error: unknown,
  notices: Notices,
  t: (key: string, named?: Record<string, unknown>) => string,
): boolean {
  const blocked = blockedProcesses(error)

  if (blocked === null) return false

  notices.error(
    t(
      blocked.action === 'leave'
        ? 'caseDetail.policy.blockedLeave'
        : 'caseDetail.policy.blockedClose',
      {
        processes: blocked.processes.join(', '),
      },
    ),
  )

  return true
}

export const decisionApi = {
  all: (caseId: number) =>
    useApi<DecisionRequest[]>('/api/CaseDecisionRequest/Search', {
      method: 'POST',
      body: { caseId },
    }),
  detail: (id: number) => useApi<DecisionDetail>(`/api/CaseDecisionRequest/${id}/Detail`),
  waiting: () => useApi<DecisionWaiting[]>('/api/CaseDecisionRequest/Waiting'),
  pending: (caseId: number) =>
    useApi<DecisionRequest[]>('/api/CaseDecisionRequest/Search', {
      method: 'POST',
      body: { caseId, stateId: pendingState },
    }),
  withdraw: (id: number, reason: string | null) =>
    useApi<DecisionRequest>(`/api/CaseDecisionRequest/${id}/Withdraw`, {
      method: 'POST',
      body: { reason },
    }),
}
