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

const record = ['detail', 'summary', 'history']
const lists = ['page', 'counts', 'search', 'nextProbe', 'supervision', 'stuck']

const caseKindsByArea: Record<string, string[]> = {
  Case: [...record, ...lists, 'holds', 'dispatches', 'display', 'analytics', 'qaSample'],
  CaseSupervision: [...record, ...lists],
  CaseDiary: [...record, ...lists],
  CaseChecklist: record,
  CaseNote: ['notes', 'summary', 'history'],
  CaseResearch: ['research', 'summary', 'history'],
  CaseFile: ['notes', 'research', 'history'],
  CaseSuppression: ['history'],
  CaseWorkflowFormEntry: ['formEntries', 'history'],
  CaseTag: ['history'],
  CaseLink: ['history'],
  CaseQaReview: ['history', 'qaSample'],
  CaseAnalystAssessment: ['summary', 'history'],
  CaseReport: ['history'],
}

const caseIdPosition: Record<string, number> = {
  detail: 3,
  summary: 3,
  holds: 3,
  dispatches: 3,
  display: 3,
  formEntries: 3,
  nextProbe: 3,
}

export function isCaseScopedArea(area: string): boolean {
  return area in caseKindsByArea
}

export function affectedByCaseChange(area: string, caseId: number) {
  const kinds = new Set(caseKindsByArea[area] ?? [])

  return ({ queryKey }: { queryKey: readonly unknown[] }): boolean => {
    if (queryKey[0] !== 'service') return false

    const owner = String(queryKey[1])
    const kind = String(queryKey[2])

    if (owner === 'Case') {
      if (!kinds.has(kind)) return false

      const position = caseIdPosition[kind]

      return position === undefined || queryKey[position] === caseId
    }

    if (owner !== area) return false
    if (kind === 'byCase') return queryKey[3] === caseId

    return true
  }
}
