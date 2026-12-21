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
import { ChartColumn, Gauge, ShieldCheck } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { useToasts } from '../stores/toasts'
import AskResultsTable from './AskResultsTable.vue'
import LoadResultsTable from './LoadResultsTable.vue'
import ProbeResultsTable from './ProbeResultsTable.vue'
import ViabilityTile from './ViabilityTile.vue'
import { summaryColumns } from './modelBenchmarkGrid'
import {
  isActive,
  kinds,
  kindLabelKey,
  modelBenchmarkApi,
  recordRefetchInterval,
  runKey,
  runsKey,
  runSummaryKey,
  status,
} from './modelBenchmarkApi'

const props = defineProps<{ guid: string }>()

const emit = defineEmits<{ deleted: [] }>()

const { t, locale } = useI18n()
const format = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))
const cancelling = ref(false)
const deleting = ref(false)

const loaded = useQuery({
  queryKey: computed(() => runKey(props.guid)),
  queryFn: () => modelBenchmarkApi.run(props.guid),
  refetchInterval: (query) => recordRefetchInterval(query.state.data?.statusId),
  retry: false,
})

const run = computed(() => loaded.data.value ?? null)
const active = computed(() => isActive(run.value?.statusId))
const benchmark = computed(() => run.value?.kindId === kinds.benchmark)

const summary = useQuery({
  queryKey: computed(() => runSummaryKey(props.guid)),
  queryFn: () => modelBenchmarkApi.summary(props.guid),
  enabled: computed(() => benchmark.value),
  refetchInterval: () => recordRefetchInterval(run.value?.statusId),
  retry: false,
})

const summaryRows = computed(() => {
  const data = summary.data.value

  if (!data) return []

  return [...(data.overall ? [data.overall] : []), ...data.areas]
})

const overall = computed(() => summary.data.value?.overall ?? null)

function ratio(value: number | null | undefined): string {
  return value === null || value === undefined ? '–' : format.percent(value)
}

function count(value: number | null | undefined): string {
  return value === null || value === undefined ? '–' : format.number(value)
}

const columns = computed(() =>
  summaryColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
    percent: (value) => format.percent(value),
  }),
)

const cancel = useMutation({
  mutationFn: () => modelBenchmarkApi.cancel(props.guid),
  onSuccess: () => {
    cancelling.value = false
    toasts.success(t('askJoobyBenchmark.run.cancelled'))
    void client.invalidateQueries({ queryKey: runsKey })
  },
  onError: (error) => {
    cancelling.value = false
    toasts.apiError(error)
  },
})

const remove = useMutation({
  mutationFn: () => modelBenchmarkApi.removeRun(props.guid),
  onSuccess: () => {
    deleting.value = false
    toasts.success(t('crud.deleted'))
    void client.invalidateQueries({ queryKey: runsKey })
    emit('deleted')
  },
  onError: (error) => {
    deleting.value = false
    toasts.apiError(error)
  },
})
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="benchmark-run-record">
    <ApiAlert v-if="loaded.isError.value" key="failed" data-testid="benchmark-run-failed">
      {{ t('askJoobyBenchmark.failed') }}
    </ApiAlert>

    <template v-else-if="run">
      <PanelCard :level="2" :title="t(kindLabelKey(run.kindId))">
        <template #icon>
          <Gauge class="size-4" />
        </template>
        <template #actions>
          <button
            v-if="active"
            key="cancel"
            type="button"
            class="btn btn-sm btn-error btn-outline ms-auto"
            :disabled="run.cancelRequested"
            data-testid="benchmark-run-cancel"
            @click="cancelling = true"
          >
            {{
              run.cancelRequested
                ? t('askJoobyBenchmark.run.cancelRequested')
                : t('askJoobyBenchmark.stop')
            }}
          </button>
          <button
            v-else
            key="delete"
            type="button"
            class="btn btn-sm btn-error btn-outline ms-auto"
            data-testid="benchmark-run-delete"
            @click="deleting = true"
          >
            {{ t('crud.delete') }}
          </button>
        </template>

        <ApiAlert v-if="run.statusId === status.failed" key="error" class="text-sm">
          <span dir="auto">{{
            run.error ?? run.stopCause ?? t('askJoobyBenchmark.run.failedUnknown')
          }}</span>
        </ApiAlert>
        <progress
          v-if="active"
          key="progress"
          class="progress progress-primary w-full"
          :value="run.progress"
          max="1"
          :aria-label="t('askJoobyBenchmark.columns.progress')"
        ></progress>

        <div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-5">
          <StatCard
            v-if="run.probesTotal > 0"
            key="probes"
            :title="t('askJoobyBenchmark.columns.probesPassed')"
            small
          >
            {{ format.number(run.probesPassed) }} / {{ format.number(run.probesTotal) }}
          </StatCard>
          <template v-if="benchmark">
            <StatCard
              :title="t('askJoobyBenchmark.columns.toolRecall')"
              value-testid="benchmark-run-tool-recall"
              small
            >
              {{ ratio(overall?.toolRecall) }}
            </StatCard>
            <StatCard :title="t('askJoobyBenchmark.columns.tokensPerAsk')" small>
              {{ count(overall?.meanTokensPerAsk) }}
            </StatCard>
            <StatCard :title="t('askJoobyBenchmark.columns.p50')" small>
              {{ count(overall?.durationP50Ms) }}
            </StatCard>
          </template>
          <StatCard :title="t('askJoobyBenchmark.columns.tokensIn')" small>
            {{ format.number(run.inputTokens) }}
          </StatCard>
          <StatCard :title="t('askJoobyBenchmark.columns.tokensOut')" small>
            {{ format.number(run.outputTokens) }}
          </StatCard>
        </div>
      </PanelCard>

      <ProbeResultsTable
        v-if="run.kindId === kinds.compatibility || run.probesTotal > 0"
        :guid="guid"
        :status-id="run.statusId"
      />

      <LoadResultsTable
        v-if="run.kindId === kinds.load"
        key="load"
        :guid="guid"
        :status-id="run.statusId"
      />

      <template v-if="benchmark">
        <PanelCard
          v-if="summary.data.value?.viability"
          :level="2"
          :title="t('askJoobyBenchmark.viability.title')"
          :hint="t('askJoobyBenchmark.viability.hint')"
        >
          <template #icon>
            <ShieldCheck class="size-4" />
          </template>
          <ViabilityTile :viability="summary.data.value.viability" />
        </PanelCard>

        <PanelCard
          :level="2"
          :title="t('askJoobyBenchmark.summary.title')"
          :flush="summaryRows.length > 0"
        >
          <template #icon>
            <ChartColumn class="size-4" />
          </template>
          <ApiAlert
            v-if="summary.isError.value"
            key="failed"
            data-testid="benchmark-summary-failed"
          >
            {{ t('askJoobyBenchmark.failed') }}
          </ApiAlert>
          <div
            v-else-if="summaryRows.length > 0"
            key="table"
            class="min-w-0"
            data-testid="benchmark-summary-table"
          >
            <DataGrid
              :columns="columns"
              :rows="summaryRows"
              :direction="direction"
              :pager-labels="pagerLabels"
              :page-size="25"
              :empty-text="t('askJoobyBenchmark.asks.none')"
              :label="t('askJoobyBenchmark.summary.title')"
              :expand-labels="expandLabels"
              row-key="areaId"
            />
          </div>
          <EmptyState v-else key="none" data-testid="benchmark-summary-empty">
            {{ t('askJoobyBenchmark.asks.none') }}
          </EmptyState>
        </PanelCard>

        <AskResultsTable :guid="guid" :status-id="run.statusId" />
      </template>
    </template>

    <ConfirmDialog
      id="benchmark-run-cancel"
      :open="cancelling"
      :title="t('askJoobyBenchmark.run.cancelTitle')"
      :body="t('askJoobyBenchmark.run.cancelBody')"
      :confirm-label="t('askJoobyBenchmark.stop')"
      :cancel-label="t('askJoobyBenchmark.run.keepRunning')"
      @confirm="cancel.mutate()"
      @cancel="cancelling = false"
    />
    <ConfirmDialog
      id="benchmark-run-delete"
      :open="deleting"
      :title="t('crud.confirmTitle')"
      :body="t('askJoobyBenchmark.run.deleteBody')"
      :confirm-label="t('crud.delete')"
      :cancel-label="t('crud.close')"
      @confirm="remove.mutate()"
      @cancel="deleting = false"
    />
  </div>
</template>
