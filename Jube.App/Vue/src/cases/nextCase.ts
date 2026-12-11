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

import { requestFor, type CasesPageState } from './pageState'
import type { CaseRow, CaseSearchRequest } from './types'

const openStatusIds = [0, 1]

export function probeRequest(state: CasesPageState, caseKeyValue: string): CaseSearchRequest {
  return requestFor(state, 0, caseKeyValue)
}

export function stillFirstCandidate(rows: CaseRow[], caseId: number, userName: string): boolean {
  return rows.some(
    (row) =>
      row.caseId === caseId &&
      openStatusIds.includes(row.closedStatusId) &&
      (!row.locked || row.lockedUser === userName),
  )
}
