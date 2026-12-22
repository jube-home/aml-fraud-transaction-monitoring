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

import type { GridTone } from '../components/dataGridTypes'
import type { ReprocessingRun } from './types'

export const completedStatusId = 4

export const failedStatusId = 5

export function unfinished(statusId: number): boolean {
  return statusId >= 0 && statusId < completedStatusId
}

export function anyUnfinished(rows: readonly ReprocessingRun[]): boolean {
  return rows.some((row) => unfinished(row.statusId))
}

export function statusTone(statusId: number): GridTone {
  switch (statusId) {
    case 1:
    case 2:
    case 3:
      return 'info'
    case completedStatusId:
      return 'success'
    case failedStatusId:
      return 'error'
    default:
      return 'neutral'
  }
}

export interface LaunchState {
  canTrigger: boolean
  active: boolean
  dirty: boolean
  unfinished: boolean
  pending: boolean
}

export function blockedReason(state: LaunchState): string | undefined {
  if (!state.canTrigger) return 'reprocessing.blocked.permission'
  if (!state.active) return 'reprocessing.blocked.inactive'
  if (state.dirty) return 'reprocessing.blocked.dirty'
  if (state.unfinished) return 'reprocessing.blocked.unfinished'
  if (state.pending) return 'reprocessing.blocked.pending'

  return undefined
}

export function intervalKey(interval: string): string {
  return `reprocessing.interval.${['n', 'h', 'd', 'm'].includes(interval) ? interval : 'd'}`
}
