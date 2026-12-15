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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { Inbox, TriangleAlert } from 'lucide-vue-next'
import DataGrid from '../components/DataGrid.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { useConfirmStore } from '../stores/confirm'
import { useToasts } from '../stores/toasts'
import { queueApi, queueKey } from './queueApi'
import { deadColumns } from './queueGrid'

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const toasts = useToasts()
const confirm = useConfirmStore()
const client = useQueryClient()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const depth = useQuery({
  queryKey: [...queueKey, 'depth'],
  queryFn: () => queueApi.depth(),
  refetchInterval: 10_000,
  retry: false,
})

const dead = useQuery({
  queryKey: [...queueKey, 'dead'],
  queryFn: () => queueApi.dead(),
  refetchInterval: 10_000,
  retry: false,
})

const act = useMutation({
  mutationFn: (work: () => Promise<unknown>) => work(),
  onSuccess: () => {
    toasts.success(t('queue.done'))
    void client.invalidateQueries({ queryKey: queueKey })
  },
  onError: (error) => toasts.apiError(error),
})

function requeue(id: number): void {
  act.mutate(() => queueApi.requeue(id))
}

async function askRemove(id: number): Promise<void> {
  const confirmed = await confirm.ask({
    title: t('queue.deleteTitle'),
    body: t('queue.deleteBody'),
    confirmLabel: t('queue.delete'),
    cancelLabel: t('queue.cancel'),
  })

  if (confirmed) act.mutate(() => queueApi.remove(id))
}

function remove(id: number): void {
  void askRemove(id)
}

const columns = computed(() => deadColumns({ t, dateTime, requeue, remove }))
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminQueue-page">
    <h1 class="sr-only">{{ t('queue.title') }}</h1>

    <div v-if="depth.isError.value" role="alert" class="alert alert-error">
      <TriangleAlert class="size-5" aria-hidden="true" />
      <span>{{ t('queue.failed') }}</span>
    </div>
    <div v-else-if="depth.isPending.value" class="skeleton h-24 w-full" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
    </div>
    <div
      v-else-if="depth.data.value"
      class="grid grid-cols-1 gap-3 sm:grid-cols-3"
      data-testid="queue-depth"
    >
      <StatCard :title="t('queue.pending')" value-testid="queue-pending"
        >{{ depth.data.value.pending }}
      </StatCard>
      <StatCard :title="t('queue.processing')">{{ depth.data.value.processing }}</StatCard>
      <StatCard :title="t('queue.dead')" value-testid="queue-dead-count">
        <span :class="depth.data.value.dead > 0 ? 'text-error' : ''">{{
          depth.data.value.dead
        }}</span>
      </StatCard>
    </div>

    <PanelCard
      :title="t('queue.dead')"
      :hint="t('queue.hint')"
      :level="2"
      :flush="(dead.data.value ?? []).length > 0"
    >
      <template #icon>
        <Inbox class="size-4" />
      </template>
      <template #actions>
        <span
          class="badge badge-sm font-mono tabular-nums"
          :class="(dead.data.value ?? []).length > 0 ? 'badge-error' : 'badge-ghost'"
        >
          {{ (dead.data.value ?? []).length }}
        </span>
      </template>

      <div v-if="dead.isError.value" role="alert" class="alert alert-error">
        <TriangleAlert class="size-5" aria-hidden="true" />
        <span>{{ t('queue.failed') }}</span>
      </div>
      <p
        v-else-if="(dead.data.value ?? []).length === 0"
        class="text-base-content/70 py-6 text-center text-sm"
        data-testid="queue-empty"
      >
        {{ t('queue.none') }}
      </p>
      <div v-else class="min-w-0" data-testid="queue-table">
        <DataGrid
          :columns="columns"
          :rows="dead.data.value ?? []"
          :direction="direction"
          :pager-labels="pagerLabels"
          :page-size="25"
          :empty-text="t('queue.none')"
          :label="t('queue.dead')"
          :expand-labels="expandLabels"
          row-key="id"
        />
      </div>
    </PanelCard>
  </section>
</template>
