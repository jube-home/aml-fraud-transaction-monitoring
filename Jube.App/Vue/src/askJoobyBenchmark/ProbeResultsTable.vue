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
import { useQuery } from '@tanstack/vue-query'
import { ListChecks } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import PresentationSample from './PresentationSample.vue'
import { probeColumns } from './modelBenchmarkGrid'
import {
  isActive,
  modelBenchmarkApi,
  outcome,
  probeRows,
  recordRefetchInterval,
  runProbesKey,
} from './modelBenchmarkApi'

const props = defineProps<{ guid: string; statusId: number }>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const probes = useQuery({
  queryKey: computed(() => runProbesKey(props.guid)),
  queryFn: () => modelBenchmarkApi.probes(props.guid),
  refetchInterval: () => recordRefetchInterval(props.statusId),
  retry: false,
})

const rows = computed(() => probeRows(probes.data.value ?? []))
const noted = computed(() =>
  (probes.data.value ?? []).filter(
    (probe) =>
      (probe.outcomeId === outcome.warning ||
        probe.outcomeId === outcome.failed ||
        probe.outcomeId === outcome.errored) &&
      probe.hint,
  ),
)
const sample = computed(
  () => (probes.data.value ?? []).find((probe) => probe.sample)?.sample ?? null,
)

const columns = computed(() =>
  probeColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
    percent: (value) => format.percent(value),
  }),
)
</script>

<template>
  <PanelCard :level="2" :title="t('askJoobyBenchmark.probes.title')" :flush="rows.length > 0">
    <template #icon>
      <ListChecks class="size-4" />
    </template>
    <ApiAlert v-if="probes.isError.value" key="failed" data-testid="benchmark-probes-failed">
      {{ t('askJoobyBenchmark.failed') }}
    </ApiAlert>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="benchmark-probes-empty">
      {{
        isActive(statusId)
          ? t('askJoobyBenchmark.probes.pending')
          : t('askJoobyBenchmark.probes.none')
      }}
    </EmptyState>
    <template v-else>
      <div key="table" class="min-w-0" data-testid="benchmark-probes-table">
        <DataGrid
          :columns="columns"
          :rows="rows"
          :direction="direction"
          :pager-labels="pagerLabels"
          :page-size="25"
          :empty-text="t('askJoobyBenchmark.probes.none')"
          :label="t('askJoobyBenchmark.probes.title')"
          :expand-labels="expandLabels"
          row-key="probeId"
        />
      </div>
      <ul
        v-if="noted.length > 0"
        key="hints"
        class="flex flex-col gap-2 p-2"
        data-testid="benchmark-probe-hints"
      >
        <li v-for="probe in noted" :key="probe.probeId" class="text-sm">
          <strong dir="auto">{{ probe.title }}</strong>
          <span class="block" dir="auto">{{ probe.hint }}</span>
        </li>
      </ul>
      <div v-if="sample" key="sample" class="flex flex-col gap-1 p-2">
        <span class="text-sm font-semibold">{{ t('askJoobyBenchmark.probes.sample') }}</span>
        <PresentationSample :sample="sample" />
      </div>
    </template>
  </PanelCard>
</template>
