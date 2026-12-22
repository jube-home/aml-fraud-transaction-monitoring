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

export interface CaseRiskSetting {
  settingId: number
  value: string
  environmentDefault: boolean
}

export interface CaseRiskSummary {
  caseWorkflowGuid: string
  learningGapId: number
  settings: CaseRiskSetting[]
}

const gapKeys: Record<number, string> = {
  1: 'caseRisk.outcome.noOutcome',
  2: 'caseRisk.outcome.noConfirmed',
  3: 'caseRisk.outcome.noNotConfirmed',
}

export function learningGapKey(gapId: number | undefined): string | undefined {
  return gapId === undefined ? undefined : gapKeys[gapId]
}

export const caseRiskSummaryKey = (guid: string) =>
  ['service', 'CaseWorkflow', 'riskSummary', guid] as const

export const caseRiskApi = {
  summary: (guid: string) =>
    useApi<CaseRiskSummary>(
      `/api/CaseWorkflowRiskSummary/ByCaseWorkflowGuid/${encodeURIComponent(guid)}`,
    ),
}
