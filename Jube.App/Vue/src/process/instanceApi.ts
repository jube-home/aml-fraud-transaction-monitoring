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

import { useApi } from '../api/useApi'
import type { FormSubmission } from '../cases/detail/operationsApi'
import { intlTag } from '../composables/useFormat'

export const startPermission = 82
export const incidentPermission = 84

export interface ProcessInstance {
  instanceId: number
  definitionKey: string
  definitionName?: string | null
  businessKey: string
  startedUser: string
  hookId: number | null
  createdDate: string
  state: string
  endTime: string | null
}

export interface ProcessActivity {
  activityId: string
  name: string | null
  type: string
  cancelled: boolean
  startTime: string | null
  endTime: string | null
}

export interface ProcessIncident {
  id: string
  type: string
  message: string | null
  activityId: string | null
  timestamp: string | null
  open: boolean
  canRetry: boolean
}

export interface ProcessStep {
  topic: string
  activityId: string | null
  status: number
  attempts: number
  errorCode: string | null
  startedDate: string
  finishedDate: string | null
  acknowledgedDate: string | null
  correlationId: string | null
}

export const variableTypeKeys: Record<number, string> = {
  1: 'processInstances.variableTypes.text',
  2: 'processInstances.variableTypes.integer',
  3: 'processInstances.variableTypes.decimal',
  4: 'processInstances.variableTypes.boolean',
  5: 'processInstances.variableTypes.json',
  6: 'processInstances.variableTypes.null',
}

export interface ProcessVariable {
  name: string
  typeId: number
  value: string | null
}

export interface ProcessInstanceDetail {
  instance: ProcessInstance
  diagramXml: string | null
  versionNumber: number
  activities: ProcessActivity[]
  incidents: ProcessIncident[]
  steps: ProcessStep[]
  variables: ProcessVariable[]
  engineReachable: boolean
}

export interface HistoryMarkers {
  completed: string[]
  active: string[]
  incident: string[]
}

const base = '/api/ProcessInstance'

export const instanceKey = ['service', 'ProcessInstance'] as const
export const instanceListKey = (businessKey: string, definitionKey: string) =>
  [...instanceKey, 'list', businessKey, definitionKey] as const
export const instanceDetailKey = (id: number) => [...instanceKey, 'detail', id] as const

export const instanceApi = {
  list: (businessKey: string, definitionKey: string) =>
    useApi<ProcessInstance[]>(`${base}/Search`, {
      method: 'POST',
      body: {
        businessKey: businessKey.trim() || undefined,
        definitionKey: definitionKey.trim() || undefined,
      },
    }),
  get: (id: number) => useApi<ProcessInstanceDetail>(`${base}/${id}`),
  start: (
    definitionKey: string,
    businessKey: string,
    requestId: string,
    entry: FormSubmission | null = null,
  ) =>
    useApi<{ instanceId: number; alreadyStarted: boolean }>(`${base}/Start`, {
      method: 'POST',
      body: { definitionKey, businessKey, requestId, variables: {}, entry },
    }),
  cancel: (id: number, reason: string) =>
    useApi<void>(`${base}/${id}/Cancel`, { method: 'POST', body: { reason } }),
  retry: (id: number, incidentId: string) =>
    useApi<void>(`${base}/${id}/Incident/${encodeURIComponent(incidentId)}/Retry`, {
      method: 'POST',
    }),
}

export function historyMarkers(detail: ProcessInstanceDetail): HistoryMarkers {
  const completed = new Set<string>()
  const active = new Set<string>()
  const incident = new Set<string>()

  for (const activity of detail.activities) {
    if (activity.cancelled) continue
    if (activity.endTime === null) active.add(activity.activityId)
    else completed.add(activity.activityId)
  }

  for (const item of detail.incidents) {
    if (item.open && item.activityId) incident.add(item.activityId)
  }

  for (const id of incident) {
    completed.delete(id)
    active.delete(id)
  }

  for (const id of active) completed.delete(id)

  return { completed: [...completed], active: [...active], incident: [...incident] }
}

export function stateClass(state: string): string {
  switch (state) {
    case 'ACTIVE':
      return 'badge-info'
    case 'COMPLETED':
      return 'badge-success'
    case 'EXTERNALLY_TERMINATED':
    case 'INTERNALLY_TERMINATED':
      return 'badge-warning'
    default:
      return 'badge-ghost'
  }
}

export function formatWhen(value: string | null, locale: string): string {
  if (value === null) return ''

  return new Intl.DateTimeFormat(intlTag(locale), {
    dateStyle: 'medium',
    timeStyle: 'short',
    hour12: false,
  }).format(new Date(value))
}
