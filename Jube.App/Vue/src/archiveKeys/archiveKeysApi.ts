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
import { apiLanguage } from '../api/language'
import type { GridTone } from '../components/dataGridTypes'

export interface ArchiveKeyReindex {
  guid: string
  entityAnalysisModelGuid: string
  entityAnalysisModelName: string | null
  tenantName: string | null
  sourceKindId: number
  sourceGuid: string
  key: string
  statusId: number
  statusPhrase: string | null
  requestKindId: number
  requestedDate: string | null
  requestedUser: string | null
  eligibleDate: string | null
  startedDate: string | null
  completedDate: string | null
  heartbeatDate: string | null
  continuing: boolean
  runCount: number
  errorCode: string | null
  errorMessage: string | null
  highWaterMarkId: number | null
  lastArchiveId: number | null
  percent: number
  scanned: number
  withValue: number
  inserted: number
  updated: number
  castFailed: number
  sampleCompared: number
  sampleMismatched: number
}

export interface ArchiveKeyFieldStatus {
  hasRecord: boolean
  statusId: number
  statusPhrase: string | null
  percent: number
  continuing: boolean
  completedDate: string | null
  withValue: number
  errorMessage: string | null
  guid: string | null
}

export interface ArchiveKeyModelSummary {
  entityAnalysisModelGuid: string
  entityAnalysisModelName: string | null
  total: number
  awaitingSynchronisation: number
  pending: number
  running: number
  indexed: number
  failed: number
  retired: number
  indexing: number
  fields: ArchiveKeyReindex[]
}

export interface ArchiveKeyTableStatistics {
  tableName: string
  estimatedRows: number
  tableSizeBytes: number
  totalSizeBytes: number
  deadTupleRatio: number | null
  lastVacuumDate: string | null
  lastAnalyseDate: string | null
}

export interface ArchiveKeyIndexStatistics {
  indexName: string
  indexSizeBytes: number
  indexScans: number
  isUnique: boolean
  isValid: boolean
  predicate: string | null
  definition: string
}

export interface ArchiveKeyFinding {
  code: string
  subject: string | null
  message: string
  severityId: number
  meaning: string
  action: string
}

export interface ArchiveKeyKeyEstimate {
  key: string
  frequency: number
  estimatedRows: number
}

export interface ArchiveKeyStatistics {
  readDate: string
  archiveKeyTable: ArchiveKeyTableStatistics
  archiveTable: ArchiveKeyTableStatistics
  keysPerArchivedTransaction: number | null
  indexes: ArchiveKeyIndexStatistics[]
  findings: ArchiveKeyFinding[]
  keyEstimates: ArchiveKeyKeyEstimate[]
}

export const archiveKeyStatus = {
  none: 0,
  awaitingSynchronisation: 1,
  pending: 2,
  running: 3,
  indexed: 4,
  failed: 5,
  retired: 6,
} as const

export const archiveKeyStatuses = [1, 2, 3, 4, 5, 6] as const

export const archiveKeyKinds = [6, 7, 8, 11, 12, 13, 14, 16] as const

export const archiveKeyAreaKinds: Record<string, number> = {
  EntityAnalysisModelRequestXPath: 6,
  EntityAnalysisModelInlineFunction: 8,
  EntityAnalysisModelAbstractionRule: 11,
  EntityAnalysisModelAbstractionCalculation: 12,
  EntityAnalysisModelTtlCounter: 13,
  EntityAnalysisModelHttpAdaptation: 14,
  EntityAnalysisModelActivationRule: 16,
}

export const archiveKeysKey = ['service', 'ArchiveKeyReindex'] as const
export const archiveKeysListKey = () => [...archiveKeysKey, 'list', apiLanguage.value] as const
export const archiveKeyRecordKey = (guid: string) =>
  [...archiveKeysKey, 'record', guid, apiLanguage.value] as const
export const archiveKeyFieldKey = (sourceKindId: number, sourceGuid: string) =>
  [...archiveKeysKey, 'field', sourceKindId, sourceGuid, apiLanguage.value] as const
export const archiveKeyModelKey = (modelGuid: string) =>
  [...archiveKeysKey, 'model', modelGuid, apiLanguage.value] as const
export const archiveKeyStatisticsKey = () =>
  ['service', 'ArchiveKeyStatistics', apiLanguage.value] as const

export const listInterval = 15_000
export const activeInterval = 3000
export const waitSeconds = 20
export const listLimit = 2000

const base = '/api/ArchiveKeyReindex'

export const archiveKeysApi = {
  list: () => useApi<ArchiveKeyReindex[]>(base, { query: { take: listLimit } }),
  get: (guid: string, wait = 0) =>
    useApi<ArchiveKeyReindex>(`${base}/ByGuid/${guid}`, {
      query: { waitSeconds: wait === 0 ? undefined : wait },
    }),
  byField: (sourceKindId: number, sourceGuid: string) =>
    useApi<ArchiveKeyFieldStatus>(`${base}/ByField/${sourceKindId}/${sourceGuid}`),
  byModel: (modelGuid: string) => useApi<ArchiveKeyModelSummary>(`${base}/ByModel/${modelGuid}`),
  request: (guid: string) =>
    useApi<ArchiveKeyReindex>(`${base}/${guid}/Request`, { method: 'POST' }),
  statistics: () => useApi<ArchiveKeyStatistics>('/api/ArchiveKeyStatistics'),
}

export function isActive(statusId: number | undefined): boolean {
  return (
    statusId === archiveKeyStatus.awaitingSynchronisation ||
    statusId === archiveKeyStatus.pending ||
    statusId === archiveKeyStatus.running
  )
}

export function anyActive(rows: { statusId: number }[] | undefined): boolean {
  return (rows ?? []).some((row) => isActive(row.statusId))
}

export function listRefetchInterval(rows: { statusId: number }[] | undefined): number {
  return anyActive(rows) ? activeInterval : listInterval
}

export function recordRefetchInterval(statusId: number | undefined): number | false {
  return isActive(statusId) ? activeInterval : false
}

export function fieldRefetchInterval(statusId: number | undefined): number | false {
  return isActive(statusId) ? activeInterval * 2 : false
}

export function canRequest(statusId: number | undefined): boolean {
  return statusId === archiveKeyStatus.indexed || statusId === archiveKeyStatus.failed
}

export function statusLabelKey(statusId: number): string {
  return `archiveKeys.states.${statusId}`
}

export function kindLabelKey(sourceKindId: number): string {
  return `archiveKeys.kinds.${sourceKindId}`
}

export function requestKindLabelKey(requestKindId: number): string {
  return `archiveKeys.requestKinds.${requestKindId}`
}

export function statusTone(statusId: number): GridTone {
  return statusId === archiveKeyStatus.indexed
    ? 'success'
    : statusId === archiveKeyStatus.failed
      ? 'error'
      : statusId === archiveKeyStatus.running
        ? 'info'
        : statusId === archiveKeyStatus.retired
          ? 'neutral'
          : 'warning'
}

export function summaryPill(summary: ArchiveKeyModelSummary): {
  key: 'failed' | 'indexing' | 'indexed'
  count: number
} {
  if (summary.failed > 0) return { key: 'failed', count: summary.failed }
  if (summary.indexing > 0) return { key: 'indexing', count: summary.indexing }

  return { key: 'indexed', count: summary.indexed }
}

export function liveFields(rows: ArchiveKeyReindex[]): ArchiveKeyReindex[] {
  return rows.filter((row) => row.statusId !== archiveKeyStatus.retired)
}

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export function isGuid(text: unknown): text is string {
  return typeof text === 'string' && guid.test(text)
}

export function filterFields(
  rows: ArchiveKeyReindex[],
  statusId: number,
  modelGuid: string,
): ArchiveKeyReindex[] {
  return rows.filter(
    (row) =>
      (statusId === 0 || row.statusId === statusId) &&
      (modelGuid === '' || row.entityAnalysisModelGuid === modelGuid),
  )
}

export function modelsOf(rows: ArchiveKeyReindex[]): { guid: string; name: string }[] {
  const seen = new Map<string, string>()

  for (const row of rows)
    if (!seen.has(row.entityAnalysisModelGuid))
      seen.set(
        row.entityAnalysisModelGuid,
        row.entityAnalysisModelName ?? row.entityAnalysisModelGuid,
      )

  return [...seen.entries()]
    .map(([guid, name]) => ({ guid, name }))
    .sort((a, b) => a.name.localeCompare(b.name))
}

export function findingSeverityLabelKey(severityId: number): string {
  return `archiveKeys.findings.severities.${severityId}`
}

export function findingSeverityTone(severityId: number): 'error' | 'warning' | 'info' {
  if (severityId === 3) {
    return 'error'
  }

  return severityId === 2 ? 'warning' : 'info'
}
