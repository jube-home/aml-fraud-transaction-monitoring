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

import { useApi } from '../../api/useApi'
import type { HoldDecision, HoldLeg } from '../../cases/detail/operationsApi'

export const holdReadPermissions = [92, 44, 45] as const

export const requestStatus = {
  awaiting: 1,
  rejected: 2,
  notApplied: 3,
  applied: 4,
  overtaken: 5,
} as const

export const holdAction = { release: 1, refuse: 2 } as const

export interface HoldRequestView {
  id: number
  version: number
  actionId: number
  reason: string | null
  maker: string | null
  createdDate: string | null
  statusId: number
  approvers: string[]
  approvalsRequired: number
  note: string | null
  canApprove: boolean
  canApply: boolean
  canRetract: boolean
  canResubmit: boolean
}

export interface ModelHold {
  id: number
  entityAnalysisModelInstanceEntryGuid: string
  entryKeyValue: string | null
  referenceDate: string | null
  stateId: number
  rangeName: string | null
  elevation: number
  stampedDate: string
  decision: (HoldDecision & { approvers?: string[] | null }) | null
  legs: HoldLeg[]
  releaseHookName: string | null
  refuseCallsHook: boolean
  request: HoldRequestView | null
  dueDate?: string | null
}

export interface ModelHoldPage {
  rows: ModelHold[]
  nextCursor: number | null
  canRequest: boolean
  ranges?: { id: number; name: string | null }[] | null
}

export const holdLimits = [50, 100, 250] as const

export interface HoldFilters {
  stateId: number
  requestFilterId: number
  rangeId: number
  dueId: number
  entryKeyValue: string
  from: string
  to: string
  limit: number
}

export function defaultHoldFilters(): HoldFilters {
  return {
    stateId: 1,
    requestFilterId: 0,
    rangeId: 0,
    dueId: 0,
    entryKeyValue: '',
    from: '',
    to: '',
    limit: 100,
  }
}

export type RequestStep = 'Approve' | 'Reject' | 'Apply' | 'Retract' | 'Resubmit'

export function holdQuery(filters: HoldFilters, cursor: number | null): string {
  const query = new URLSearchParams()

  for (const name of ['stateId', 'requestFilterId', 'rangeId', 'dueId'] as const) {
    if (filters[name] > 0) query.set(name, String(filters[name]))
  }

  if (filters.entryKeyValue.trim() !== '') query.set('entryKeyValue', filters.entryKeyValue.trim())
  if (filters.from !== '') query.set('from', new Date(filters.from).toISOString())
  if (filters.to !== '') query.set('to', new Date(filters.to).toISOString())

  query.set('limit', String(filters.limit))

  if (cursor !== null) query.set('cursor', String(cursor))

  return `?${query.toString()}`
}

const statusKeys = [
  'models.holds.status.awaiting',
  'models.holds.status.rejected',
  'models.holds.status.notApplied',
  'models.holds.status.applied',
  'models.holds.status.overtaken',
]

export function requestStatusKey(statusId: number): string {
  return statusKeys[statusId - 1] ?? 'models.holds.status.awaiting'
}

export const holdsApi = {
  list: (modelId: number, filters: HoldFilters, cursor: number | null) =>
    useApi<ModelHoldPage>(
      `/api/PaymentHold/ByEntityAnalysisModelId/${modelId}${holdQuery(filters, cursor)}`,
    ),
  request: (
    entityAnalysisModelId: number,
    entityAnalysisModelInstanceEntryGuid: string,
    actionId: number,
    reason: string,
  ) =>
    useApi<unknown>('/api/PaymentHold/Request', {
      method: 'POST',
      body: { entityAnalysisModelId, entityAnalysisModelInstanceEntryGuid, actionId, reason },
    }),
  step: (step: RequestStep, id: number, version: number, note: string) =>
    useApi<{ statusId: number }>(`/api/PaymentHold/${step}`, {
      method: 'POST',
      body: { id, version, note: note === '' ? null : note },
    }),
}
