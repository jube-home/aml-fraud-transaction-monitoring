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

import type { PendingRow } from '../integrity/types'

export function awaitingOverrides(
  rows: PendingRow[],
  key?: string,
  value?: string,
  modelId?: number,
): number {
  if (!key) return rows.length

  return rows.filter(
    (row) =>
      row.scopeKey === key &&
      (!value || row.scopeValue === value) &&
      (modelId === undefined || row.modelId === modelId),
  ).length
}

export function isOverrideKind(kind: number): boolean {
  return kind === 22 || kind === 23
}
