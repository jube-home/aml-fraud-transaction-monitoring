<!-- Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 -->

<script setup vapor lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { hasPermission, meQueryOptions } from '../auth/me'
import {
  administerPermission,
  decisionAllKey,
  decisionApi,
  decisionKey,
  decisionWaitingKey,
} from '../cases/detail/decisionApi'
import { useFormat } from '../composables/useFormat'
import { usePagerLabels } from '../composables/usePagerLabels'
import { useToasts } from '../stores/toasts'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import {
  byAttention,
  decisionWaitingColumns,
  decisionWaitingItem,
  type DecisionWaitingItem,
} from './decisionWaitingGrid'
import PanelCard from '../components/PanelCard.vue'

const casePermission = 1

const { t } = useI18n()
const { number } = useFormat()
const pagerLabels = usePagerLabels()
const router = useRouter()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const allowed = computed(() => hasPermission(me.data.value, casePermission))
const administrator = computed(() => hasPermission(me.data.value, administerPermission))

const waiting = useQuery({
  queryKey: decisionWaitingKey,
  queryFn: () => decisionApi.waiting(),
  enabled: allowed,
  refetchInterval: 30_000,
  staleTime: 15_000,
  retry: false,
})

function caseRoute(caseId: number) {
  return { name: 'caseDetail', params: { caseId } }
}

const rows = computed<DecisionWaitingItem[]>(() => {
  const nowMs = Date.now()
  const userName = me.data.value?.userName ?? ''

  return (Array.isArray(waiting.data.value) ? waiting.data.value : [])
    .map((row) =>
      decisionWaitingItem(row, {
        t,
        nowMs,
        href: router.resolve(caseRoute(row.caseId)).href,
        userName,
        administrator: administrator.value,
      }),
    )
    .sort(byAttention)
})

const columns = computed(() =>
  decisionWaitingColumns({ t, number, nowMs: rows.value.length >= 0 ? Date.now() : 0 }, open),
)

function open(item: DecisionWaitingItem): void {
  void router.push(caseRoute(item.caseId))
}

const withdraw = useMutation({
  mutationFn: (item: DecisionWaitingItem) => decisionApi.withdraw(item.id, null),
  onSuccess: (_, item) => {
    toasts.success(t('caseDetail.decision.withdrawn'))
    void client.invalidateQueries({ queryKey: decisionWaitingKey })
    void client.invalidateQueries({ queryKey: decisionKey(item.caseId) })
    void client.invalidateQueries({ queryKey: decisionAllKey(item.caseId) })
  },
  onError: (error) => toasts.apiError(error),
})

function act(event: GridActionEvent): void {
  const item = event.row as DecisionWaitingItem

  if (event.id !== 'withdraw') open(item)
  else if (!withdraw.isPending.value || withdraw.variables.value?.id !== item.id)
    withdraw.mutate(item)
}
</script>

<template>
  <PanelCard
    v-if="allowed"
    :title="t('decisionWaiting.title')"
    :hint="t('decisionWaiting.hint')"
    compact
  >
    <template #actions>
      <span
        class="badge badge-primary badge-sm"
        data-testid="decision-waiting-count"
        :aria-label="t('decisionWaiting.count', { count: rows.length })"
        >{{ rows.length }}</span
      >
    </template>
    <p
      v-if="waiting.isError.value"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="decision-waiting-failed"
    >
      {{ t('decisionWaiting.loadFailed') }}
    </p>
    <div v-else data-testid="decision-waiting-grid">
      <DataGrid
        auto-height
        :columns="columns"
        :rows="rows"
        :empty-text="t('decisionWaiting.empty')"
        :label="t('decisionWaiting.title')"
        :page-size="10"
        :page-sizes="[10, 25, 50]"
        :pager-labels="pagerLabels"
        row-key="rowId"
        @action="act"
      />
    </div>
  </PanelCard>
</template>
