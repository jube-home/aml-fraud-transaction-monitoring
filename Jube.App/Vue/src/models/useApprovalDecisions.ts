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

import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { describeApiError } from '../api/problems'
import { integrityApi } from '../integrity/api'
import type { PendingEntity } from '../integrity/model'

export type DecisionAction = 'approve' | 'reject' | 'values'

export function useApprovalDecisions() {
  const { t } = useI18n()
  const client = useQueryClient()
  const problems = ref<string[]>([])
  const note = ref('')

  async function refresh(): Promise<void> {
    await Promise.all([
      client.invalidateQueries({ queryKey: queryKeys.integrityPendingAll() }),
      client.invalidateQueries({ queryKey: queryKeys.approvalAll() }),
    ])
  }

  function failure(error: unknown, action: DecisionAction): void {
    note.value = ''
    problems.value = describeApiError(error, {
      failed:
        action === 'values'
          ? t('integrity.pending.valuesFailed')
          : t('integrity.pending.refusedAction', {
              action:
                action === 'approve'
                  ? t('integrity.pending.approve')
                  : t('integrity.pending.reject'),
            }),
      refused: t('integrity.pending.noPermission'),
    })
  }

  const decide = useMutation({
    mutationFn: (input: { action: 'approve' | 'reject'; entity: PendingEntity; note: string }) =>
      integrityApi.decide(input.action === 'approve' ? 'Approve' : 'Reject', {
        kind: input.entity.kind,
        entityId: input.entity.entityId,
        version: input.entity.version,
        note: input.note.trim() || null,
      }),
    onSuccess: async () => {
      problems.value = []
      note.value = ''
      await refresh()
    },
    onError: (error, input) => failure(error, input.action),
  })

  const approveValues = useMutation({
    mutationFn: (entity: PendingEntity) => integrityApi.approveValues(entity.kind, entity.entityId),
    onSuccess: async (result) => {
      problems.value = result.refusals
      note.value = t('integrity.pending.approvedValues', { count: result.approved })
      await refresh()
    },
    onError: (error) => failure(error, 'values'),
  })

  function act(action: DecisionAction, entity: PendingEntity, checkerNote: string): void {
    if (action === 'values') approveValues.mutate(entity)
    else decide.mutate({ action, entity, note: checkerNote })
  }

  const busyId = computed(() => {
    const entity = decide.isPending.value
      ? decide.variables.value?.entity
      : approveValues.isPending.value
        ? approveValues.variables.value
        : undefined

    return entity ? `${entity.kind}|${entity.entityId}` : undefined
  })

  return { problems, note, busyId, act, refresh }
}
