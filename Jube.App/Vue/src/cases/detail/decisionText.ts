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

import type { DecisionDetail, DecisionRequest } from './decisionApi'
import { pendingState, waitingOnPerson, waitingOnRole } from './decisionApi'

export const outcomeWindowHours = 48
export const dismissedStorageKey = 'jube.decision.dismissed'
const dismissedLimit = 200

export type ApproverState = 'viewer' | 'onlyRequester' | 'nobody' | 'named' | 'unknown'

export function recentOutcomes(
  rows: DecisionRequest[],
  nowMs: number,
  dismissed: ReadonlySet<number>,
): DecisionRequest[] {
  const earliest = nowMs - outcomeWindowHours * 3_600_000

  return rows
    .filter(
      (row) =>
        row.state !== pendingState &&
        !dismissed.has(row.id) &&
        typeof row.decidedDate === 'string' &&
        new Date(row.decidedDate).getTime() >= earliest,
    )
    .sort((a, b) => String(b.decidedDate).localeCompare(String(a.decidedDate)))
}

export function failureKey(errorCode: string | null | undefined): string {
  return errorCode === 'start_failed' || errorCode === 'decision_stale' ? errorCode : 'other'
}

export function approverState(detail: DecisionDetail): ApproverState {
  if (detail.approversKnown !== true) return 'unknown'
  if (detail.viewerCanApprove === true) return 'viewer'
  if (detail.requesterIsOnlyApprover === true) return 'onlyRequester'
  if ((detail.approverCount ?? 0) === 0) return 'nobody'

  return 'named'
}

export function waitingKey(
  detail: DecisionDetail,
): 'waitingRole' | 'waitingPerson' | 'waitingStep' | 'waitingStart' {
  if (!detail.stepName) return 'waitingStart'
  if (detail.waitingOnKind === waitingOnRole && detail.waitingOnName) return 'waitingRole'
  if (detail.waitingOnKind === waitingOnPerson && detail.waitingOnName) return 'waitingPerson'

  return 'waitingStep'
}

export function readDismissed(): Set<number> {
  try {
    const parsed: unknown = JSON.parse(
      globalThis.localStorage?.getItem(dismissedStorageKey) ?? '[]',
    )

    return new Set(
      Array.isArray(parsed) ? parsed.filter((id): id is number => typeof id === 'number') : [],
    )
  } catch {
    return new Set()
  }
}

export function rememberDismissed(id: number): void {
  try {
    const next = [...readDismissed(), id].slice(-dismissedLimit)

    globalThis.localStorage?.setItem(dismissedStorageKey, JSON.stringify(next))
  } catch {
    return
  }
}
