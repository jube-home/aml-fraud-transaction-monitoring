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

import { queryKeys } from '../api/queryKeys'
import type { GridAction } from '../components/dataGridTypes'
import { approvalApi, type ApprovalTarget } from './api'
import type {
  ApprovalChangeSet,
  ApprovalRecord,
  ApprovalStatus,
  HistoryRow,
  VersionRow,
} from './model'

export interface ApprovalSource {
  key: readonly unknown[]
  statusKey?: readonly unknown[]
  status: () => Promise<ApprovalStatus>
  history: () => Promise<ApprovalRecord[]>
  versions: () => Promise<VersionRow[]>
  changes?: (version: number, against: number | null) => Promise<ApprovalChangeSet>
  decide: (action: 'Approve' | 'Reject', version: number, note: string | null) => Promise<unknown>
  act: (action: 'Resubmit' | 'Retract', note: string | null) => Promise<unknown>
  rows?: (status: ApprovalStatus, records: ApprovalRecord[], versions: VersionRow[]) => HistoryRow[]
  actions?: (row: HistoryRow) => GridAction[]
  custom?: (id: string, row: HistoryRow) => boolean
  noteRequired?: readonly ('Approve' | 'Reject')[]
}

export function entityApprovalSource(target: ApprovalTarget): ApprovalSource {
  return {
    key: queryKeys.approval(target.endpoint, target.entityId),
    statusKey: queryKeys.approvalStatus(target.kind.kind, target.entityId),
    status: () => approvalApi.status(target),
    history: () => approvalApi.history(target),
    versions: () => approvalApi.versions(target),
    changes: (version, against) => approvalApi.changes(target, version, against),
    decide: (action, version, note) => approvalApi.decide(target, action, version, note),
    act: (action, note) => approvalApi.act(target, action, note),
  }
}
