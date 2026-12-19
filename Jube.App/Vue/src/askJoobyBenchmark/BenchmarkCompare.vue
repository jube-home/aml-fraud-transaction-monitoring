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
import { useMutation, useQuery } from '@tanstack/vue-query'
import { Scale } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import PanelCard from '../components/PanelCard.vue'
import ServerChart from '../components/ServerChart.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import RecommendationTable from './RecommendationTable.vue'
import { comparisonColumns } from './modelBenchmarkGrid'
import {
  latestPerProfile,
  maxCompare,
  modelBenchmarkApi,
  runsKey,
  viabilityChartPath,
  type BenchmarkInstance,
} from './modelBenchmarkApi'

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))
const picked = ref<string[]>([])
const touched = ref(false)

const runs = useQuery({
  queryKey: [...runsKey, 'list', ''] as const,
  queryFn: () => modelBenchmarkApi.runs(),
  retry: false,
})

const finished = computed(() =>
  (runs.data.value ?? []).filter((run) => run.kindId === 2 && run.statusId === 3),
)

const selection = computed(() =>
  touched.value ? picked.value : latestPerProfile(runs.data.value ?? []),
)

const comparison = useMutation({
  mutationFn: (guids: string[]) => modelBenchmarkApi.compare(guids),
})

function label(run: BenchmarkInstance): string {
  return `${run.profileName ?? ''} ${run.createdDate ? format.dateTime(run.createdDate) : ''}`.trim()
}

function toggle(run: BenchmarkInstance, on: boolean): void {
  const next = new Set(selection.value)

  if (on) next.add(run.guid)
  else next.delete(run.guid)

  touched.value = true
  picked.value = [...next].slice(0, maxCompare)
}

const rows = computed(() => comparison.data.value?.rows ?? [])

const columns = computed(() =>
  comparisonColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
    percent: (value) => format.percent(value),
  }),
)
</script>

<template>
  <PanelCard :level="2" :title="t('askJoobyBenchmark.compare.title')">
    <template #icon>
      <Scale class="size-4" />
    </template>

    <ApiAlert v-if="runs.isError.value" key="failed" data-testid="benchmark-compare-failed">
      {{ t('askJoobyBenchmark.failed') }}
    </ApiAlert>
    <EmptyState
      v-else-if="!runs.isPending.value && finished.length === 0"
      key="empty"
      data-testid="benchmark-compare-empty"
    >
      {{ t('askJoobyBenchmark.compare.none') }}
    </EmptyState>
    <template v-else>
      <p class="text-sm text-secondary">
        {{ t('askJoobyBenchmark.compare.hint', { max: maxCompare }) }}
      </p>
      <ul class="grid gap-x-6 gap-y-1 sm:grid-cols-2" data-testid="benchmark-compare-runs">
        <li v-for="run in finished" :key="run.guid">
          <label class="flex min-h-8 cursor-pointer items-center gap-3 text-sm text-base-content">
            <input
              type="checkbox"
              class="toggle toggle-sm toggle-primary shrink-0"
              :checked="selection.includes(run.guid)"
              @change="toggle(run, ($event.target as HTMLInputElement).checked)"
            />
            <span dir="auto">{{ label(run) }}</span>
          </label>
        </li>
      </ul>
      <div class="flex justify-end">
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="selection.length === 0 || comparison.isPending.value"
          data-testid="benchmark-compare-run"
          @click="comparison.mutate(selection)"
        >
          {{ t('askJoobyBenchmark.compare.run') }}
        </button>
      </div>
      <ApiAlert v-if="comparison.isError.value" key="cfailed" data-testid="benchmark-compare-error">
        {{ t('askJoobyBenchmark.failed') }}
      </ApiAlert>
      <template v-if="comparison.data.value">
        <div class="min-w-0" data-testid="benchmark-compare-table">
          <DataGrid
            :columns="columns"
            :rows="rows"
            :direction="direction"
            :pager-labels="pagerLabels"
            :page-size="25"
            :empty-text="t('askJoobyBenchmark.compare.none')"
            :label="t('askJoobyBenchmark.compare.title')"
            :expand-labels="expandLabels"
            row-key="instanceGuid"
          />
        </div>
        <ServerChart
          :url="viabilityChartPath"
          :body="{ guids: rows.map((row) => row.instanceGuid) }"
          :label="t('askJoobyBenchmark.compare.viabilityChart')"
        />
        <RecommendationTable :comparison="comparison.data.value" />
      </template>
    </template>
  </PanelCard>
</template>
