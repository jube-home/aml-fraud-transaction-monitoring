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
import { bodyReasons } from '../api/problems'

export interface ApprovalKind {
  kind: number
  historyRoute: string
}

export const returnKind = { retracted: 1, resubmitted: 2 } as const

export interface ApprovalStatus {
  kind: number
  entityId: number
  name: string
  currentVersion: number
  effectiveVersion: number | null
  deleted: boolean
  pending: boolean
  rejected: boolean
  makerUser: string | null
  approvalsRecorded: number
  approvalsRequired: number
  canApprove: boolean
  draft?: boolean
}

export interface ApprovalRecord {
  entityVersion: number
  state: string
  note: string | null
  createdUser: string | null
  createdDate: string | null
  returnedNote: string | null
  returnKindId: number | null
}

export type VersionRow = Record<string, unknown>

export type ChangeKind = 'created' | 'update' | 'deletion' | 'restore' | 'retracted' | 'resubmitted'

export interface HistoryRow {
  version: number
  change: ChangeKind
  decision: string
  by: string
  when: string
  note: string
  returnNote: string
  pending: boolean
  currentRejected: boolean
  rowId?: string
  awaiting?: boolean
  superseded?: boolean
}

export function field(row: VersionRow, name: string): unknown {
  const key = Object.keys(row).find((candidate) => candidate.toLowerCase() === name.toLowerCase())

  return key === undefined ? undefined : row[key]
}

export type ApprovalState =
  | 'approved'
  | 'awaiting'
  | 'rejected'
  | 'deleted'
  | 'deletionAwaiting'
  | 'deletionRejected'
  | 'draft'

export function stateOf(status: ApprovalStatus): ApprovalState {
  if (status.draft) return 'draft'
  if (status.rejected) return status.deleted ? 'deletionRejected' : 'rejected'
  if (status.pending) return status.deleted ? 'deletionAwaiting' : 'awaiting'

  return status.deleted ? 'deleted' : 'approved'
}

function changeKindOf(
  status: ApprovalStatus,
  records: ApprovalRecord[],
  versions: VersionRow[],
): (version: number, isCurrent: boolean) => ChangeKind {
  const deletedAt = new Set<number>()
  const retractedAt = new Set<number>()
  const resubmittedAt = new Set<number>()

  for (const row of versions) {
    if (field(row, 'deletedUser') || field(row, 'deleted'))
      deletedAt.add(Number(field(row, 'version')))
  }

  for (const record of records) {
    if (record.returnKindId === returnKind.retracted) retractedAt.add(record.entityVersion)
    if (record.returnKindId === returnKind.resubmitted) resubmittedAt.add(record.entityVersion)
  }

  return (version, isCurrent) => {
    if (resubmittedAt.has(version - 1)) return 'resubmitted'
    if (retractedAt.has(version - 1)) return 'retracted'
    if (isCurrent && status.deleted) return 'deletion'
    if (version === 1) return 'created'
    if (deletedAt.has(version)) return 'deletion'
    if (deletedAt.has(version - 1)) return 'restore'

    return 'update'
  }
}

export function buildHistoryRows(
  status: ApprovalStatus,
  records: ApprovalRecord[],
  versions: VersionRow[],
): HistoryRow[] {
  const changeOf = changeKindOf(status, records, versions)

  const pending: HistoryRow[] = status.canApprove
    ? [
        {
          version: status.currentVersion,
          change: changeOf(status.currentVersion, true),
          decision: '',
          by: status.makerUser ?? '',
          when: '',
          note: '',
          returnNote: '',
          pending: true,
          currentRejected: false,
        },
      ]
    : []

  return [
    ...pending,
    ...records.map((record) => ({
      version: record.entityVersion,
      change: changeOf(record.entityVersion, false),
      decision: record.state,
      by: record.createdUser ?? '',
      when: record.createdDate ?? '',
      note: record.note ?? '',
      returnNote: record.returnedNote ?? '',
      pending: false,
      currentRejected: status.rejected && record.entityVersion === status.currentVersion,
    })),
  ]
}

export function buildEntityHistoryRows(
  status: ApprovalStatus,
  records: ApprovalRecord[],
  versions: VersionRow[],
): HistoryRow[] {
  const changeOf = changeKindOf(status, records, versions)
  const recorded = buildHistoryRows({ ...status, canApprove: false }, records, versions)

  const awaiting: HistoryRow[] =
    status.pending && !status.draft
      ? [
          {
            version: status.currentVersion,
            change: changeOf(status.currentVersion, true),
            decision: '',
            by: status.makerUser ?? '',
            when: '',
            note: '',
            returnNote: '',
            pending: status.canApprove,
            currentRejected: false,
            awaiting: true,
          },
        ]
      : []

  const known = new Set([...awaiting, ...recorded].map((row) => row.version))

  const superseded: HistoryRow[] = summariseVersions(versions)
    .filter((summary) => !known.has(summary.version))
    .map((summary) => ({
      version: summary.version,
      change: changeOf(summary.version, false),
      decision: '',
      by: summary.by,
      when: summary.when,
      note: '',
      returnNote: '',
      pending: false,
      currentRejected: false,
      superseded: true,
    }))

  return [...awaiting, ...recorded, ...superseded]
    .sort((a, b) => b.version - a.version)
    .map((row, index) => ({ ...row, rowId: `${row.version}-${index}` }))
}

export interface VersionSummary {
  version: number
  by: string
  when: string
}

export function summariseVersions(rows: VersionRow[]): VersionSummary[] {
  return [...rows]
    .sort((a, b) => Number(field(a, 'version')) - Number(field(b, 'version')))
    .map((row) => ({
      version: Number(field(row, 'version')),
      by: String(field(row, 'createdUser') ?? ''),
      when: String(field(row, 'createdDate') ?? ''),
    }))
}

export type ChangeOutcome = 'Created' | 'Deleted' | 'Restored' | 'Changed'

export interface ChangeLine {
  kind: 'Same' | 'Added' | 'Removed' | 'Gap'
  text: string
}

export interface ApprovalChange {
  field: string
  before: string
  after: string
  status: string
  lines: ChangeLine[]
}

export interface ApprovalChangeSet {
  outcome: ChangeOutcome
  against: number | null
  changes: ApprovalChange[]
}

export function refusalReasons(body: unknown, fallback: string): string[] {
  return bodyReasons(body, fallback)
}
