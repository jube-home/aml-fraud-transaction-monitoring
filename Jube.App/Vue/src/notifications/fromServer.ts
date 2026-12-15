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

import type { AppNotification } from './notifications'
import type { ServerNotification } from './api'
import { caseLabel } from '../cases/labels'
import { governancePath } from '../governance/governanceApi'

type Translate = (key: string, named?: Record<string, unknown>) => string

const caseServiceLevelBreached = 1
const sanctionRescreenHits = 2
const caseDigest = 3
const modelDrift = 4
const entityRiskReviewDue = 5
const reportAwaitingApproval = 6
const reportDecided = 7
const reportFeedback = 8
const processTaskWaiting = 9
const decisionSettled = 10
const processTaskOverdue = 11
const caseTakenOver = 12
const sanctionExemptionAwaitingApproval = 13
const modelReviewDue = 14

function numberArgument(argumentsJson: string | null, name: string): number {
  if (!argumentsJson) return 0

  try {
    const parsed = JSON.parse(argumentsJson) as Record<string, unknown>
    const value = parsed[name]

    return typeof value === 'number' ? value : 0
  } catch {
    return 0
  }
}

function stringArgument(argumentsJson: string | null, name: string): string {
  if (!argumentsJson) return ''

  try {
    const parsed = JSON.parse(argumentsJson) as Record<string, unknown>
    const value = parsed[name]

    return typeof value === 'string' ? value : ''
  } catch {
    return ''
  }
}

const storedDecisionNames: Record<string, number> = { Approved: 1, Rejected: 2 }
const storedFeedbackNames: Record<string, number> = {
  Acknowledged: 1,
  Rejected: 2,
  InformationRequested: 3,
}

function reportDetail(kindId: number, argumentsJson: string | null, t: Translate): string {
  const stored = stringArgument(argumentsJson, 'detail')
  const names = kindId === reportDecided ? storedDecisionNames : storedFeedbackNames
  const id = numberArgument(argumentsJson, 'detailId') || (names[stored] ?? 0)

  if (kindId === reportDecided && id === 1) return t('caseDetail.reports.approved')
  if (kindId === reportDecided && id === 2) return t('caseDetail.reports.rejected')
  if (kindId === reportFeedback && id >= 1 && id <= 3) return t(`caseDetail.reports.kinds.${id}`)

  return stored
}

function taskTarget(
  argumentsJson: string | null,
  itemCaseId: number | null,
): { caseId: number; caseAction?: string; caseRef?: string } | { route: string } {
  const caseId = itemCaseId ?? numberArgument(argumentsJson, 'caseId')
  const taskId = stringArgument(argumentsJson, 'taskId')

  if (caseId <= 0) return { route: '/tasks' }

  return taskId === '' ? { caseId } : { caseId, caseAction: 'step', caseRef: taskId }
}

function dimensionOf(argumentsJson: string | null): number {
  return numberArgument(argumentsJson, 'dimension')
}

export function fromServer(item: ServerNotification, t: Translate): AppNotification {
  const dimension = dimensionOf(item.argumentsJson)

  const known = item.kindId === caseServiceLevelBreached && item.caseId !== null

  if (
    item.kindId === reportAwaitingApproval ||
    item.kindId === reportDecided ||
    item.kindId === reportFeedback
  ) {
    const reported = numberArgument(item.argumentsJson, 'caseId')

    return {
      id: item.guid,
      title: t(`notifications.kinds.${item.kindId}`, {
        id: reported,
        detail: reportDetail(item.kindId, item.argumentsJson, t),
      }),
      severity: 'info',
      at: item.createdDate,
      read: item.read,
      caseId: item.caseId ?? (reported > 0 ? reported : undefined),
    }
  }

  if (item.kindId === decisionSettled) {
    const state = numberArgument(item.argumentsJson, 'state')

    return {
      id: item.guid,
      title: t('notifications.kinds.10', {
        action: t(`caseDetail.decision.kinds.${numberArgument(item.argumentsJson, 'kind')}`),
        id: caseLabel(numberArgument(item.argumentsJson, 'caseId')),
        outcome: t(`caseDetail.decision.states.${state}`),
        detail: stringArgument(item.argumentsJson, 'detail'),
      }),
      severity: state === 5 ? 'warning' : 'info',
      at: item.createdDate,
      read: item.read,
      caseId: item.caseId ?? undefined,
    }
  }

  if (item.kindId === sanctionExemptionAwaitingApproval) {
    return {
      id: item.guid,
      title: t('notifications.kinds.13', {
        user: stringArgument(item.argumentsJson, 'user'),
        name: stringArgument(item.argumentsJson, 'name'),
      }),
      severity: 'info',
      at: item.createdDate,
      read: item.read,
    }
  }

  if (item.kindId === caseTakenOver) {
    return {
      id: item.guid,
      title: t('notifications.kinds.12', {
        user: stringArgument(item.argumentsJson, 'user'),
        id: caseLabel(numberArgument(item.argumentsJson, 'caseId')),
        reason: stringArgument(item.argumentsJson, 'reason'),
      }),
      severity: 'warning',
      at: item.createdDate,
      read: item.read,
      caseId: item.caseId ?? undefined,
    }
  }

  if (item.kindId === processTaskOverdue) {
    return {
      id: item.guid,
      title: t('notifications.kinds.11', { task: stringArgument(item.argumentsJson, 'task') }),
      severity: 'warning',
      at: item.createdDate,
      read: item.read,
      ...taskTarget(item.argumentsJson, item.caseId),
    }
  }

  if (item.kindId === processTaskWaiting) {
    return {
      id: item.guid,
      title: t('notifications.kinds.9', { task: stringArgument(item.argumentsJson, 'task') }),
      severity: 'info',
      at: item.createdDate,
      read: item.read,
      ...taskTarget(item.argumentsJson, item.caseId),
    }
  }

  if (item.kindId === entityRiskReviewDue) {
    return {
      id: item.guid,
      title: t('notifications.kinds.5', { count: numberArgument(item.argumentsJson, 'count') }),
      severity: 'info',
      at: item.createdDate,
      read: item.read,
    }
  }

  if (item.kindId === modelReviewDue) {
    return {
      id: item.guid,
      title: t('notifications.kinds.14', { count: numberArgument(item.argumentsJson, 'count') }),
      route: '/models',
      severity: 'info',
      at: item.createdDate,
      read: item.read,
    }
  }

  if (item.kindId === modelDrift) {
    return {
      id: item.guid,
      title: t('notifications.kinds.4', {
        model: stringArgument(item.argumentsJson, 'model'),
        score: stringArgument(item.argumentsJson, 'score'),
        psi: numberArgument(item.argumentsJson, 'psi'),
        action: t(
          numberArgument(item.argumentsJson, 'source') === 4
            ? 'notifications.driftAction.backtest'
            : 'notifications.driftAction.retrain',
        ),
      }),
      route:
        numberArgument(item.argumentsJson, 'modelId') > 0
          ? `/models?path=${governancePath(numberArgument(item.argumentsJson, 'modelId'))}`
          : '/models',
      severity: 'warning',
      at: item.createdDate,
      read: item.read,
    }
  }

  if (item.kindId === caseDigest) {
    return {
      id: item.guid,
      title: t('notifications.kinds.3', {
        workflow: stringArgument(item.argumentsJson, 'workflow'),
        open: numberArgument(item.argumentsJson, 'open'),
        unassigned: numberArgument(item.argumentsJson, 'unassigned'),
        overdue: numberArgument(item.argumentsJson, 'overdue'),
        closed: numberArgument(item.argumentsJson, 'closed'),
      }),
      severity: item.priorityId >= 3 ? 'warning' : 'info',
      at: item.createdDate,
      read: item.read,
    }
  }

  if (item.kindId === sanctionRescreenHits) {
    return {
      id: item.guid,
      title: t('notifications.kinds.2', { count: numberArgument(item.argumentsJson, 'count') }),
      severity: item.priorityId >= 3 ? 'warning' : 'info',
      at: item.createdDate,
      read: item.read,
    }
  }

  return {
    id: item.guid,
    title: known
      ? t('notifications.kinds.1', {
          id: caseLabel(item.caseId as number),
          dimension: t(`notifications.dimensions.${dimension}`),
        })
      : t('notifications.kinds.unknown'),
    severity: item.priorityId >= 3 ? 'warning' : 'info',
    at: item.createdDate,
    read: item.read,
    caseId: item.caseId ?? undefined,
  }
}
