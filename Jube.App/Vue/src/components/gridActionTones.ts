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

import type { GridActionTone } from './dataGridTypes'

export const actionToneById: Record<string, GridActionTone> = {
  submit: 'primary',
  resubmit: 'primary',
  save: 'primary',
  approve: 'success',
  accept: 'success',
  activate: 'success',
  resume: 'success',
  release: 'success',
  reject: 'error',
  revoke: 'error',
  delete: 'error',
  remove: 'error',
  stop: 'error',
  requeue: 'primary',
  break: 'error',
}

const toneClass: Record<GridActionTone, string> = {
  neutral: 'btn btn-xs',
  primary: 'btn btn-xs btn-primary',
  success: 'btn btn-xs btn-success',
  error: 'btn btn-xs btn-error',
}

export function actionTone(id: string): GridActionTone {
  return actionToneById[id] ?? 'neutral'
}

export function actionButtonClass(id: string): string {
  return toneClass[actionTone(id)]
}

const rankByTone: Record<GridActionTone, number> = { neutral: 0, primary: 1, success: 1, error: 2 }

export function actionRank(id: string): number {
  return rankByTone[actionTone(id)]
}
