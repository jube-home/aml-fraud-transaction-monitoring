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
import type { GridTone } from '../components/dataGridTypes'

export interface SanctionSource {
  id: number
  name: string | null
}

export interface SanctionImport {
  guid: string
  sanctionEntrySourceId: number
  statusId: number
  fileName: string | null
  startDate: string | null
  endDate: string | null
  totalRows: number | null
  insertedCount: number | null
  revivedCount: number | null
  unchangedCount: number | null
  removedCount: number | null
  rejectedCount: number | null
  error: string | null
  createdUser: string | null
  createdDate: string | null
}

export type SanctionImportCountField =
  | 'totalRows'
  | 'insertedCount'
  | 'revivedCount'
  | 'unchangedCount'
  | 'removedCount'
  | 'rejectedCount'

export interface SanctionImportCount {
  field: SanctionImportCountField
  labelKey: string
  value: number
}

export const sanctionImportStatus = { pending: 1, running: 2, succeeded: 3, failed: 4 } as const
export const sanctionImportInterval = 2000

export const sanctionImportCountFields: { field: SanctionImportCountField; labelKey: string }[] = [
  { field: 'totalRows', labelKey: 'sanctionsLoader.counts.rows' },
  { field: 'insertedCount', labelKey: 'sanctionsLoader.counts.inserted' },
  { field: 'revivedCount', labelKey: 'sanctionsLoader.counts.revived' },
  { field: 'unchangedCount', labelKey: 'sanctionsLoader.counts.unchanged' },
  { field: 'removedCount', labelKey: 'sanctionsLoader.counts.removed' },
  { field: 'rejectedCount', labelKey: 'sanctionsLoader.counts.rejected' },
]

const importBase = '/api/SanctionEntryImport'

export const sanctionsApi = {
  sources: () => useApi<SanctionSource[]>('/api/SanctionEntrySource'),
  importFile: async (sourceId: number, file: File): Promise<SanctionImport | undefined> => {
    const formData = new FormData()

    formData.append('files', file)

    const queued = await useApi<SanctionImport | undefined>(
      `/api/SanctionEntrySource/${sourceId}/Import`,
      { method: 'POST', formData },
    )

    return isSanctionImport(queued) ? queued : undefined
  },
  importByGuid: (guid: string) => useApi<SanctionImport>(`${importBase}/ByGuid/${guid}`),
  imports: (sourceId: number) =>
    useApi<SanctionImport[]>(importBase, { query: { sanctionEntrySourceId: sourceId } }),
}

export function isSanctionImport(value: unknown): value is SanctionImport {
  return (
    typeof value === 'object' &&
    value !== null &&
    typeof (value as SanctionImport).guid === 'string' &&
    typeof (value as SanctionImport).statusId === 'number'
  )
}

export function isImportActive(statusId: number | undefined): boolean {
  return statusId === sanctionImportStatus.pending || statusId === sanctionImportStatus.running
}

export function anyImportActive(imports: SanctionImport[] | undefined): boolean {
  return (imports ?? []).some((entry) => isImportActive(entry.statusId))
}

export function importRefetchInterval(statusId: number | undefined): number | false {
  return isImportActive(statusId) ? sanctionImportInterval : false
}

export function importsRefetchInterval(imports: SanctionImport[] | undefined): number | false {
  return anyImportActive(imports) ? sanctionImportInterval : false
}

export function importStatusLabelKey(statusId: number): string {
  return statusId === sanctionImportStatus.succeeded
    ? 'sanctionsLoader.states.succeeded'
    : statusId === sanctionImportStatus.failed
      ? 'sanctionsLoader.states.failed'
      : statusId === sanctionImportStatus.running
        ? 'sanctionsLoader.states.running'
        : 'sanctionsLoader.states.pending'
}

export function importStatusTone(statusId: number): GridTone {
  return statusId === sanctionImportStatus.succeeded
    ? 'success'
    : statusId === sanctionImportStatus.failed
      ? 'error'
      : statusId === sanctionImportStatus.running
        ? 'info'
        : 'neutral'
}

export function importCounts(entry: SanctionImport): SanctionImportCount[] {
  return sanctionImportCountFields.map(({ field, labelKey }) => ({
    field,
    labelKey,
    value: entry[field] ?? 0,
  }))
}
