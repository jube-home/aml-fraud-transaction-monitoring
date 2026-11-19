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

import {useApi} from '../api/useApi'

export interface DecisionLogInput {
  name: string
  type: string | null
  value: string | null
}

export interface DecisionLogOutput {
  ruleId: string
  name: string
  type: string | null
  value: string | null
}

export interface DecisionLogRow {
  id: number
  caseId: number | null
  processInstanceId: number | null
  stepKey: string | null
  decisionKey: string
  definitionVersion: number
  inputs: DecisionLogInput[]
  outputs: DecisionLogOutput[]
  matchedRuleIds: string[]
  evaluatedUser: string | null
  evaluatedDate: string
  engineHistoryOutstanding: boolean
}

export interface DecisionLogFilters {
  decisionKey: string
  stepKey: string
}

const base = '/api/ProcessDecisionLog'

export const decisionLogKey = ['service', 'ProcessDecisionLog'] as const
export const decisionLogListKey = (caseId: number, processInstanceId: number | null) =>
  [...decisionLogKey, 'list', caseId, processInstanceId] as const

export const decisionLogApi = {
  list: (caseId: number, processInstanceId: number | null = null) => {
    const query = new URLSearchParams({caseId: String(caseId)})

    if (processInstanceId !== null) query.set('processInstanceId', String(processInstanceId))

    return useApi<DecisionLogRow[]>(`${base}?${query.toString()}`)
  },
}

export function filterDecisionLog(rows: DecisionLogRow[], filters: DecisionLogFilters): DecisionLogRow[] {
  return rows.filter(
    (row) =>
      (filters.decisionKey === '' || row.decisionKey === filters.decisionKey) &&
      (filters.stepKey === '' || row.stepKey === filters.stepKey),
  )
}

export function distinctValues(rows: DecisionLogRow[], pick: (row: DecisionLogRow) => string | null): string[] {
  return [...new Set(rows.map(pick).filter((value): value is string => value !== null && value !== ''))].sort()
}
