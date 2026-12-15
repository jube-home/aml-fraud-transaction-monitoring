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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { History } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import EmptyState from '../components/EmptyState.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { runColumns } from './modelBenchmarkGrid'
import {
  isActive,
  listRefetchInterval,
  modelBenchmarkApi,
  runsKey,
  type BenchmarkInstance,
} from './modelBenchmarkApi'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import { useToasts } from '../stores/toasts'

const props = defineProps<{ profileGuid?: string }>()

const emit = defineEmits<{ open: [guid: string] }>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()
const toasts = useToasts()
const client = useQueryClient()
const stopping = ref<string | null>(null)

const stop = useMutation({
  mutationFn: (guid: string) => modelBenchmarkApi.cancel(guid),
  onSuccess: () => {
    stopping.value = null
    toasts.success(t('askJoobyBenchmark.run.cancelled'))
    void client.invalidateQueries({ queryKey: runsKey })
  },
  onError: (error) => {
    stopping.value = null
    toasts.apiError(error)
  },
})

const direction = computed(() => directionFor(locale.value))

const runs = useQuery({
  queryKey: computed(() => [...runsKey, 'list', props.profileGuid ?? ''] as const),
  queryFn: () => modelBenchmarkApi.runs(props.profileGuid),
  refetchInterval: (query) => listRefetchInterval(query.state.data),
  retry: false,
})

const rows = computed(() =>
  (runs.data.value ?? []).map((run) => ({
    ...run,
    probesSummary:
      run.probesTotal > 0
        ? `${format.number(run.probesPassed)} / ${format.number(run.probesTotal)}`
        : '',
  })),
)

const columns = computed(() =>
  runColumns(
    {
      t,
      dateTime: (value) => format.dateTime(value),
      number: (value) => format.number(value),
      percent: (value) => format.percent(value),
    },
    (row) => isActive((row as BenchmarkInstance).statusId),
  ),
)

function onAction(event: GridActionEvent): void {
  const run = event.row as BenchmarkInstance

  if (event.id === 'open') emit('open', run.guid)
  if (event.id === 'stop') stopping.value = run.guid
}
</script>

<template>
  <PanelCard :level="2" :title="t('askJoobyBenchmark.run.many')" :flush="rows.length > 0">
    <template #icon>
      <History class="size-4" />
    </template>
    <template #actions>
      <slot name="actions" />
    </template>
    <ApiAlert v-if="runs.isError.value" key="failed" data-testid="benchmark-runs-failed">
      {{ t('askJoobyBenchmark.failed') }}
    </ApiAlert>
    <div v-else-if="runs.isPending.value" key="loading" class="skeleton h-24 w-full" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
    </div>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="benchmark-runs-empty">
      {{ t('askJoobyBenchmark.run.none') }}
    </EmptyState>
    <div v-else key="table" class="min-w-0" data-testid="benchmark-runs-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        :empty-text="t('askJoobyBenchmark.run.none')"
        :label="t('askJoobyBenchmark.run.many')"
        :expand-labels="expandLabels"
        row-key="guid"
        @action="onAction"
      />
    </div>
    <ConfirmDialog
      id="benchmark-run-stop"
      :open="stopping !== null"
      :title="t('askJoobyBenchmark.run.cancelTitle')"
      :body="t('askJoobyBenchmark.run.cancelBody')"
      :confirm-label="t('askJoobyBenchmark.stop')"
      :cancel-label="t('askJoobyBenchmark.run.keepRunning')"
      @confirm="stopping && stop.mutate(stopping)"
      @cancel="stopping = null"
    />
  </PanelCard>
</template>
