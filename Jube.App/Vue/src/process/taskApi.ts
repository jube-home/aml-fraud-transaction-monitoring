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

export const completePermission = 83
export const reassignPermission = 84

export interface TaskOutcome {
  key: string
  label: string
  needsReason: boolean
}

export interface ProcessTask {
  taskId: string
  name: string
  created: string | null
  instanceId: number
  definitionKey: string
  definitionName?: string | null
  businessKey: string
  caseId: number | null
  caseKey: string | null
  caseKeyValue: string | null
  caseWorkflowFormId: number | null
  formName: string | null
  assignee: string | null
  claimedByMe: boolean
  decisionRequestId: number | null
  decisionKind: number | null
  dueDate: string | null
  overdue: boolean
  offersOutcome: boolean
  outcomes?: TaskOutcome[] | null
  subject: string | null
  description?: string | null
}

export interface TaskDiagram {
  diagramXml: string
  versionNumber: number
  activityId: string
}

export interface CompleteResult {
  alreadyCompleted: boolean
  formEntryId: number | null
}

const base = '/api/ProcessTask'

export const taskKey = ['service', 'ProcessTask'] as const
export const taskListKey = [...taskKey, 'list'] as const

export const taskApi = {
  list: () => useApi<ProcessTask[]>(base),
  diagram: (taskId: string) => useApi<TaskDiagram>(`${base}/${encodeURIComponent(taskId)}/Diagram`),
  claim: (taskId: string) =>
    useApi<ProcessTask>(`${base}/${encodeURIComponent(taskId)}/Claim`, {
      method: 'POST',
      body: {},
    }),
  release: (taskId: string) =>
    useApi<ProcessTask>(`${base}/${encodeURIComponent(taskId)}/Release`, {
      method: 'POST',
      body: {},
    }),
  reassign: (taskId: string, user: string, reason: string) =>
    useApi<ProcessTask>(`${base}/${encodeURIComponent(taskId)}/Reassign`, {
      method: 'POST',
      body: { user, reason },
    }),
  complete: (
    taskId: string,
    submission: FormSubmission | null,
    outcome?: string,
    reason?: string,
  ) =>
    useApi<CompleteResult>(`${base}/${encodeURIComponent(taskId)}/Complete`, {
      method: 'POST',
      body: {
        entry: submission,
        outcome: outcome ?? null,
        reason: reason && reason.trim() !== '' ? reason.trim() : null,
      },
    }),
}

function time(value: string | null): number {
  return value === null ? Number.POSITIVE_INFINITY : new Date(value).getTime()
}

export function byUrgency(a: ProcessTask, b: ProcessTask): number {
  return (
    Number(b.overdue) - Number(a.overdue) ||
    time(a.dueDate) - time(b.dueDate) ||
    (time(a.created) === time(b.created) ? 0 : time(a.created) < time(b.created) ? -1 : 1)
  )
}

export function heldByOther(task: ProcessTask): boolean {
  return task.assignee !== null && !task.claimedByMe
}

export function needsForm(task: ProcessTask): boolean {
  return task.caseWorkflowFormId !== null && task.caseId !== null
}

export function submissionFor(
  task: ProcessTask,
  payload: Record<string, string>,
): FormSubmission | null {
  if (!needsForm(task)) return null

  return {
    caseWorkflowFormId: task.caseWorkflowFormId as number,
    caseId: task.caseId as number,
    caseKey: task.caseKey ?? '',
    caseKeyValue: task.caseKeyValue ?? '',
    payload,
  }
}

export function waitingFor(tasks: ProcessTask[], caseId: number): ProcessTask[] {
  return tasks.filter((task) => task.caseId === caseId && !heldByOther(task))
}
