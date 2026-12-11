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

import type { ApprovalSource } from '../approval/source'
import type { ApprovalStatus, HistoryRow, VersionRow } from '../approval/model'
import type { Translate } from '../cases/duration'
import {
  availableActions,
  processApi,
  processKey,
  statusApproved,
  statusDraft,
  statusPending,
  statusRejected,
  statusRetired,
  type Caller,
  type ProcessDefinition,
  type ProcessVersion,
} from './processApi'

export interface ProcessApprovalOptions {
  definition: ProcessDefinition
  caller: () => Caller
  t: Translate
  submit: (version: ProcessVersion) => void
  open: (versionId: number) => void
}

function newest(versions: ProcessVersion[]): ProcessVersion | undefined {
  return versions.reduce<ProcessVersion | undefined>(
    (found, version) =>
      found === undefined || version.versionNumber > found.versionNumber ? version : found,
    undefined,
  )
}

export function processApprovalSource(options: ProcessApprovalOptions): ApprovalSource {
  const { definition, caller, t } = options
  let known: ProcessVersion[] = []

  async function load(): Promise<ProcessVersion[]> {
    known = await processApi.versions(definition.id)

    return known
  }

  function versionOf(number: number): ProcessVersion {
    const found = known.find((version) => version.versionNumber === number)

    if (found === undefined) throw new Error(`There is no version ${number}.`)

    return found
  }

  function decisionOf(version: ProcessVersion): string {
    switch (version.status) {
      case statusApproved:
        return t('approval.state.approved')
      case statusRejected:
        return t('approval.state.rejected')
      case statusPending:
        return ''
      default:
        return t(`process.statuses.${version.status}`)
    }
  }

  return {
    key: [...processKey, 'approval', definition.id],
    noteRequired: ['Reject'],
    status: async (): Promise<ApprovalStatus> => {
      const latest = newest(await load())

      if (latest === undefined) throw new Error('This process has no versions.')

      return {
        kind: 0,
        entityId: definition.id,
        name: definition.name,
        currentVersion: latest.versionNumber,
        effectiveVersion: definition.approvedVersionNumber,
        deleted: latest.status === statusRetired,
        pending: latest.status === statusPending,
        rejected: latest.status === statusRejected,
        draft: latest.status === statusDraft,
        makerUser: latest.submittedUser ?? latest.createdUser,
        approvalsRecorded: latest.status === statusApproved ? 1 : 0,
        approvalsRequired: 1,
        canApprove: availableActions(latest, caller()).includes('approve'),
      }
    },
    history: async () => [],
    versions: async (): Promise<VersionRow[]> =>
      (known.length > 0 ? known : await load()).map((version) => ({
        ...version,
        version: version.versionNumber,
      })),
    rows: (_status, _records, rows): HistoryRow[] =>
      (rows as unknown as ProcessVersion[])
        .map((version) => ({
          version: version.versionNumber,
          change: version.versionNumber === 1 ? ('created' as const) : ('update' as const),
          decision: decisionOf(version),
          by: version.decidedUser ?? version.submittedUser ?? version.createdUser ?? '',
          when: version.decidedDate ?? version.submittedDate ?? version.createdDate ?? '',
          note: version.decisionReason ?? '',
          returnNote: '',
          pending:
            version.status === statusPending &&
            availableActions(version, caller()).includes('approve'),
          currentRejected: false,
        }))
        .sort((a, b) => b.version - a.version),
    actions: (row) => {
      const version = versionOf(row.version)
      const allowed = availableActions(version, caller())

      return [
        ...(allowed.includes('submit') ? [{ id: 'submit', label: t('process.do.submit') }] : []),
        ...(allowed.includes('approve') ? [{ id: 'approve', label: t('approval.approve') }] : []),
        ...(allowed.includes('reject') ? [{ id: 'reject', label: t('approval.reject') }] : []),
        ...(allowed.includes('retract') ? [{ id: 'retract', label: t('approval.retract') }] : []),
        { id: 'open', label: t('process.view') },
      ]
    },
    custom: (id, row) => {
      if (id === 'open') {
        options.open(versionOf(row.version).id)

        return true
      }

      if (id !== 'submit') return false

      options.submit(versionOf(row.version))

      return true
    },
    decide: (action, number, note) =>
      action === 'Approve'
        ? processApi.approve(versionOf(number).id)
        : processApi.reject(versionOf(number).id, note ?? ''),
    act: async (action) => {
      if (action !== 'Retract') throw new Error('A process version is submitted, not resubmitted.')

      const pending = known.find((version) => version.status === statusPending)

      if (pending !== undefined) await processApi.retract(pending.id)
    },
  }
}
