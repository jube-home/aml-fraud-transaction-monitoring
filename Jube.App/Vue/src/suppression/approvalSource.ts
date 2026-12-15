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

import type { ApprovalRecord, ApprovalStatus, ChangeKind, HistoryRow } from '../approval/model'
import type { ApprovalSource } from '../approval/source'
import type { GridAction } from '../components/dataGridTypes'
import { ApiError } from '../api/useApi'
import { suppressionApi } from './api'
import { decision, state } from './state'
import type { CaseSuppression, SuppressionDecision } from './types'

export interface SuppressionApprovalText {
  decision: (decisionId: number) => string
  approve: string
  reject: string
  retract: string
  resubmit: string
  expiryInvalid: string
  failed: string
}

export interface SuppressionExpiry {
  value: string | null
  valid: boolean
}

export function suppressionStatus(item: CaseSuppression): ApprovalStatus {
  return {
    kind: 0,
    entityId: item.id,
    name: item.overrideKey,
    currentVersion: item.version,
    effectiveVersion: item.stateId === state.approved ? item.version : null,
    deleted: false,
    pending: item.stateId === state.pending,
    rejected: item.stateId === state.rejected,
    draft: item.stateId === state.retracted,
    makerUser: item.createdUser,
    approvalsRecorded: item.approvalsRecorded,
    approvalsRequired: item.approvalsRequired,
    canApprove: item.canDecide,
  }
}

export function suppressionRecords(
  item: CaseSuppression,
  label: (decisionId: number) => string,
): ApprovalRecord[] {
  return item.approvals.map((approval) => ({
    entityVersion: approval.suppressionVersion,
    state: label(approval.decisionId),
    note: approval.note,
    createdUser: approval.createdUser,
    createdDate: approval.createdDate,
    returnedNote: null,
    returnKindId: null,
  }))
}

function changeOf(decisionId: number, version: number): ChangeKind {
  if (decisionId === decision.retracted) return 'retracted'
  if (decisionId === decision.resubmitted) return 'resubmitted'

  return version === 1 ? 'created' : 'resubmitted'
}

export function suppressionRows(
  item: CaseSuppression,
  label: (decisionId: number) => string,
): HistoryRow[] {
  const returned = item.canRetract || item.canResubmit

  const current: HistoryRow[] =
    item.canDecide || returned
      ? [
          {
            version: item.version,
            change: item.version === 1 ? 'created' : 'resubmitted',
            decision: '',
            by: item.createdUser ?? '',
            when: '',
            note: '',
            returnNote: '',
            pending: false,
            currentRejected: returned,
          },
        ]
      : []

  return [
    ...current,
    ...item.approvals.map((approval) => ({
      version: approval.suppressionVersion,
      change: changeOf(approval.decisionId, approval.suppressionVersion),
      decision: label(approval.decisionId),
      by: approval.createdUser ?? '',
      when: approval.createdDate ?? '',
      note: approval.note ?? '',
      returnNote: '',
      pending: false,
      currentRejected: false,
    })),
  ]
}

export function suppressionApprovalSource(
  item: CaseSuppression,
  text: SuppressionApprovalText,
  expiry: () => SuppressionExpiry,
): ApprovalSource {
  async function send(
    call: (body: SuppressionDecision) => Promise<CaseSuppression>,
    note: string | null,
    expiryDate: string | null,
  ): Promise<CaseSuppression> {
    try {
      return await call({ id: item.id, note, expiryDate })
    } catch (error) {
      if (error instanceof ApiError && error.kind === 'conflict') {
        throw new ApiError(400, error.body ?? { message: text.failed })
      }

      throw error
    }
  }

  return {
    key: [
      'service',
      'CaseSuppression',
      'approval',
      item.id,
      item.stateId,
      item.version,
      item.approvalsRecorded,
      item.approvals.length,
    ],
    status: () => Promise.resolve(suppressionStatus(item)),
    history: () => Promise.resolve(suppressionRecords(item, text.decision)),
    versions: () => Promise.resolve([]),
    decide: (action, _version, note) =>
      send(
        action === 'Approve' ? suppressionApi.approve : suppressionApi.reject,
        note,
        expiry().value,
      ),
    act: (action, note) => {
      if (action === 'Resubmit' && !expiry().valid) {
        return Promise.reject(new ApiError(400, { message: text.expiryInvalid }))
      }

      return send(
        action === 'Resubmit' ? suppressionApi.resubmit : suppressionApi.retract,
        note,
        expiry().value,
      )
    },
    rows: () => suppressionRows(item, text.decision),
    actions: (row) => {
      const actions: GridAction[] = []

      if (row.currentRejected && item.canRetract) {
        actions.push({ id: 'retract', label: text.retract })
      }

      if (row.currentRejected && item.canResubmit) {
        actions.push({ id: 'resubmit', label: text.resubmit })
      }

      return actions
    },
  }
}
