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

import { computed, type ComputedRef } from 'vue'
import type { ElementDetail } from './diagramExplain'
import type { ProcessInstanceDetail } from './instanceApi'
import { waitKinds, type SearchRow } from './searchApi'
import type { ProcessTask } from './taskApi'

const waitingKinds = {
  [waitKinds.role]: 'role',
  [waitKinds.person]: 'person',
  [waitKinds.timer]: 'timer',
  [waitKinds.message]: 'message',
} as const

function inferredKind(type: string): ElementDetail['waitingKind'] {
  if (/timer/i.test(type)) return 'timer'
  if (/message|receive/i.test(type)) return 'message'

  return null
}

function applyTask(detail: ElementDetail, task: ProcessTask): void {
  detail.waitingKind = task.assignee ? 'person' : detail.waitingKind
  detail.waitingName = task.assignee ?? detail.waitingName
  detail.since = task.created ?? detail.since
  detail.due = task.dueDate ?? detail.due
  detail.overdue = task.overdue
  detail.instruction = task.description ? task.description : detail.instruction
}

function applyRow(detail: ElementDetail, row: SearchRow): void {
  const kind =
    row.waitingOnKindId === null
      ? undefined
      : waitingKinds[row.waitingOnKindId as keyof typeof waitingKinds]

  if (kind) {
    detail.waitingKind = kind
    detail.waitingName = row.waitingOnName
  }

  detail.since = row.waitingSince ?? detail.since
  detail.due = row.dueDate ?? detail.due
  detail.overdue = row.overdue || detail.overdue
}

export function taskDetails(task: ProcessTask, activityId: string): Record<string, ElementDetail> {
  const detail: ElementDetail = { state: 'waiting' }

  applyTask(detail, task)

  return { [activityId]: detail }
}

export function buildInstanceDetails(
  instance: ProcessInstanceDetail,
  tasks: ProcessTask[] = [],
  row: SearchRow | null = null,
): Record<string, ElementDetail> {
  const details: Record<string, ElementDetail> = {}

  for (const activity of instance.activities) {
    const current = details[activity.activityId]

    if (activity.cancelled) {
      if (current === undefined) details[activity.activityId] = { state: 'skipped' }

      continue
    }

    if (activity.endTime === null) {
      details[activity.activityId] = { state: 'waiting', waitingKind: inferredKind(activity.type) }
    } else if (current === undefined || current.state !== 'waiting') {
      details[activity.activityId] = { state: 'done', endedAt: activity.endTime }
    }
  }

  for (const step of [...instance.steps].sort((a, b) =>
    a.startedDate.localeCompare(b.startedDate),
  )) {
    if (step.activityId === null) continue

    const detail = (details[step.activityId] ??= { state: 'pending' })

    detail.attempts = step.attempts
    detail.stepStatus = step.status
    detail.errorCode = step.errorCode

    if (detail.state === 'pending' && step.status === 2) {
      detail.state = 'done'
      detail.endedAt = step.finishedDate
    }
  }

  for (const incident of instance.incidents) {
    if (!incident.open || incident.activityId === null) continue

    const detail = (details[incident.activityId] ??= { state: 'pending' })

    detail.state = 'failed'
    detail.failure = incident.message
  }

  const waiting = instance.activities.filter(
    (activity) => !activity.cancelled && activity.endTime === null,
  )
  const users = waiting.filter((activity) => /userTask/i.test(activity.type))

  for (const task of tasks.filter(
    (candidate) => candidate.instanceId === instance.instance.instanceId,
  )) {
    const match =
      users.find((activity) => activity.name === task.name) ??
      (users.length === 1 ? users[0] : undefined)

    const target = match ? details[match.activityId] : undefined

    if (target?.state === 'waiting') applyTask(target, task)
  }

  if (row !== null && row.instanceId === instance.instance.instanceId) {
    const match =
      waiting.find((activity) => activity.name !== null && activity.name === row.stepName) ??
      (waiting.length === 1 ? waiting[0] : undefined)

    const target = match ? details[match.activityId] : undefined

    if (target?.state === 'waiting') applyRow(target, row)
  }

  return details
}

export function useDiagramDetails(
  instance: () => ProcessInstanceDetail | undefined,
  tasks: () => ProcessTask[] | undefined = () => undefined,
  row: () => SearchRow | null | undefined = () => null,
): ComputedRef<Record<string, ElementDetail> | undefined> {
  return computed(() => {
    const detail = instance()

    return detail === undefined
      ? undefined
      : buildInstanceDetails(detail, tasks() ?? [], row() ?? null)
  })
}
