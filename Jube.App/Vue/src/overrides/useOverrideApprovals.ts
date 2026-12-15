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

import { computed, ref, type ComputedRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { approvalApi } from '../approval/api'
import { stateOf, type ApprovalStatus } from '../approval/model'
import { queryKeys } from '../api/queryKeys'
import { ApiError } from '../api/useApi'
import { validationReasons } from '../api/problems'
import { useApprovalState } from '../composables/useApprovalState'
import { approvalKey, useRecordApprovals } from '../composables/useRecordApprovals'
import { useToasts } from '../stores/toasts'
import type { GridActionEvent, GridColumn, GridInputEvent } from '../components/dataGridTypes'
import { approvalBadgeCell } from './cells'
import { forceTargets, isGoverned, type ForceApprovalArea, type ForceRow } from './forceApproval'

export interface ApprovalCells {
  approvalLabel: string
  approvalTone: 'success' | 'warning' | 'error' | 'neutral'
  progress: string
  maker: string
  pending: boolean
  rejected: boolean
  canApprove: boolean
  hasBaseline: boolean
}

export type ApprovedRow<T> = T & ApprovalCells

export function useOverrideApprovals<T extends ForceRow>(
  area: ForceApprovalArea,
  source: ComputedRef<T[]>,
  disabled: () => boolean,
) {
  const { t } = useI18n()
  const toasts = useToasts()
  const queryClient = useQueryClient()
  const approvalState = useApprovalState()

  const statuses = useRecordApprovals(
    computed(() => (disabled() ? [] : forceTargets(source.value, area))),
  )

  const approvalNotes = ref<Record<number, string>>({})
  const returnNotes = ref<Record<number, string>>({})
  const reasons = ref<string[]>([])

  const rows = computed<ApprovedRow<T>[]>(() =>
    source.value.map((row) => {
      const status: ApprovalStatus | undefined = isGoverned(row)
        ? statuses.value.get(approvalKey(area.approval.kind, row.overrideId))
        : undefined
      const state = status ? stateOf(status) : undefined

      return {
        ...row,
        approvalLabel: state ? approvalState.label(state) : '',
        approvalTone: state ? approvalState.tone(state) : 'neutral',
        progress: status?.pending
          ? `${status.approvalsRecorded} of ${status.approvalsRequired}`
          : '',
        maker: status?.makerUser ?? '',
        pending: Boolean(status?.pending),
        rejected: Boolean(status?.rejected),
        canApprove: Boolean(status?.canApprove),
        hasBaseline: status?.effectiveVersion != null,
        currentVersion: status?.currentVersion ?? 0,
      }
    }),
  )

  const awaiting = computed(() => rows.value.filter((row) => row.pending).length)
  const deciding = computed(() => rows.value.some((row) => row.pending && row.canApprove))
  const rejecting = computed(() => rows.value.some((row) => row.rejected))
  const governed = computed(() => !disabled() && rows.value.some((row) => isGoverned(row)))

  const columns = computed<GridColumn[]>(() => {
    if (!governed.value) return []

    return [
      {
        field: 'approvalLabel',
        title: t('valueGrid.col.state'),
        width: 190,
        draw: (row) => {
          const cells = row as ApprovalCells

          return approvalBadgeCell(
            cells.approvalLabel,
            cells.approvalTone,
            t('override.approval.note'),
          )
        },
      },
      { field: 'progress', title: t('valueGrid.col.approvals'), width: 110, mono: true },
      { field: 'maker', title: t('valueGrid.col.madeBy'), width: 130 },
      ...(deciding.value
        ? ([
            {
              field: 'note',
              title: t('valueGrid.col.checkerNote'),
              minWidth: 180,
              input: (row) => {
                const value = row as ApprovedRow<T>

                return value.pending && value.canApprove
                  ? {
                      placeholder: t('valueGrid.notePlaceholder'),
                      label: t('valueGrid.col.checkerNote'),
                      value: approvalNotes.value[value.overrideId] ?? '',
                    }
                  : null
              },
            },
          ] satisfies GridColumn[])
        : []),
      ...(rejecting.value
        ? ([
            {
              field: 'returnNote',
              title: t('valueGrid.col.returnNote'),
              minWidth: 180,
              input: (row) => {
                const value = row as ApprovedRow<T>

                return value.rejected
                  ? {
                      placeholder: t('valueGrid.notePlaceholder'),
                      label: t('valueGrid.col.returnNote'),
                      value: returnNotes.value[value.overrideId] ?? '',
                    }
                  : null
              },
            },
          ] satisfies GridColumn[])
        : []),
      {
        field: 'approvalActions',
        title: '',
        hiddenTitle: t('valueGrid.col.actions'),
        width: rejecting.value ? 250 : 190,
        actions: (row) => {
          const value = row as ApprovedRow<T>

          if (value.pending && value.canApprove)
            return [
              { id: 'approve', label: t('valueGrid.approve') },
              { id: 'reject', label: t('valueGrid.reject') },
            ]

          if (value.rejected)
            return [
              { id: 'resubmit', label: t('valueGrid.resubmit') },
              ...(value.hasBaseline ? [{ id: 'retract', label: t('valueGrid.retract') }] : []),
            ]

          return []
        },
      },
    ]
  })

  async function refresh(): Promise<void> {
    await queryClient.invalidateQueries({ queryKey: ['override'] })
    await queryClient.invalidateQueries({ queryKey: queryKeys.approvalAll() })
    await queryClient.invalidateQueries({ queryKey: queryKeys.integrityPendingAll() })
  }

  function failure(error: unknown): void {
    if (error instanceof ApiError && error.kind === 'validation') {
      reasons.value = validationReasons(error, t('valueGrid.refused'))

      return
    }

    toasts.apiError(error)
  }

  const decide = useMutation({
    mutationFn: (variables: {
      row: ApprovedRow<T> & { currentVersion: number }
      action: 'Approve' | 'Reject'
    }) =>
      approvalApi.decide(
        { endpoint: area.endpoint, kind: area.approval, entityId: variables.row.overrideId },
        variables.action,
        variables.row.currentVersion,
        approvalNotes.value[variables.row.overrideId]?.trim() || null,
      ),
    onSuccess: async (_result, variables) => {
      reasons.value = []
      delete approvalNotes.value[variables.row.overrideId]
      toasts.success(
        variables.action === 'Approve' ? t('valueGrid.approved') : t('valueGrid.rejected'),
      )
      await refresh()
    },
    onError: failure,
  })

  const act = useMutation({
    mutationFn: (variables: { row: ApprovedRow<T>; action: 'Resubmit' | 'Retract' }) =>
      approvalApi.act(
        { endpoint: area.endpoint, kind: area.approval, entityId: variables.row.overrideId },
        variables.action,
        returnNotes.value[variables.row.overrideId]?.trim() || null,
      ),
    onSuccess: async (_result, variables) => {
      reasons.value = []
      delete returnNotes.value[variables.row.overrideId]
      toasts.success(
        variables.action === 'Resubmit' ? t('valueGrid.resubmitted') : t('valueGrid.retracted'),
      )
      await refresh()
    },
    onError: failure,
  })

  function onAction(event: GridActionEvent): boolean {
    const row = event.row as ApprovedRow<T> & { currentVersion: number }

    if (event.id === 'approve') decide.mutate({ row, action: 'Approve' })
    else if (event.id === 'reject') decide.mutate({ row, action: 'Reject' })
    else if (event.id === 'resubmit') act.mutate({ row, action: 'Resubmit' })
    else if (event.id === 'retract') act.mutate({ row, action: 'Retract' })
    else return false

    return true
  }

  function onInput(event: GridInputEvent): void {
    const row = event.row as ApprovedRow<T>

    if (event.field === 'note') approvalNotes.value[row.overrideId] = event.value
    else if (event.field === 'returnNote') returnNotes.value[row.overrideId] = event.value
  }

  return { rows, columns, awaiting, reasons, onAction, onInput, refresh }
}
