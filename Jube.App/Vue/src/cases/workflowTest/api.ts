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
import { useApi } from '../../api/useApi'

export interface SqlTestResult {
  passed: boolean
  code: string | null
  message: string | null
  milliseconds: number
  caseId?: number
}

export const workflowTestApi = {
  validator: (id: number, caseKey: string, caseKeyValue: string, values: Record<string, string>) =>
    useApi<SqlTestResult>('/api/CaseWorkflowFormValidator/Test', {
      method: 'POST',
      body: { id, caseKey, caseKeyValue, values },
    }),
  checklistItem: (id: number, conditionId: number, caseKey: string, caseKeyValue: string) =>
    useApi<SqlTestResult>('/api/CaseWorkflowChecklistItem/Test', {
      method: 'POST',
      body: { id, conditionId, caseKey, caseKeyValue },
    }),
}

export function valuesOf(rows: { name: string; value: string }[]): Record<string, string> {
  const values: Record<string, string> = {}

  for (const row of rows) {
    const name = row.name.trim()

    if (name !== '') values[name] = row.value
  }

  return values
}
