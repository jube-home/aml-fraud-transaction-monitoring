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

export interface ReprocessingRun {
  id: number
  entityAnalysisModelReprocessingRuleId: number
  statusId: number
  createdDate: string | null
  createdUser: string | null
  startedDate: string | null
  completedDate: string | null
  referenceDate: string | null
  availableCount: number
  sampledCount: number
  matchedCount: number
  processedCount: number
  errorCount: number
  windowFromDate: string | null
  windowToDate: string | null
  snapshotDate: string | null
  ruleScriptTypeId: number | null
  ruleScript: string | null
  reprocessingSample: number | null
  rewrittenCount: number
  unchangedCount: number
  noGatewayMatchCount: number
  partialHistoryCount: number
  failureCategoryId: number | null
  failureReason: string | null
}
