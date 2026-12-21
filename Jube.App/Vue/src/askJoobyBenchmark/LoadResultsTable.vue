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
import { computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { Activity } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { loadColumns } from './modelBenchmarkGrid'
import {
  isActive,
  modelBenchmarkApi,
  recordRefetchInterval,
  runSummaryKey,
} from './modelBenchmarkApi'

const props = defineProps<{ guid: string; statusId: number }>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const levels = useQuery({
  queryKey: computed(() => runSummaryKey(props.guid)),
  queryFn: () => modelBenchmarkApi.summary(props.guid),
  refetchInterval: () => recordRefetchInterval(props.statusId),
  retry: false,
})

watch(
  () => props.statusId,
  () => void levels.refetch(),
)

const rows = computed(() => levels.data.value?.load ?? [])

const columns = computed(() =>
  loadColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
    percent: (value) => format.percent(value),
  }),
)
</script>

<template>
  <PanelCard
    :level="2"
    :title="t('askJoobyBenchmark.load.title')"
    :hint="t('askJoobyBenchmark.load.hint')"
    :flush="rows.length > 0"
  >
    <template #icon>
      <Activity class="size-4" />
    </template>
    <ApiAlert v-if="levels.isError.value" key="failed" data-testid="benchmark-load-failed">
      {{ t('askJoobyBenchmark.failed') }}
    </ApiAlert>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="benchmark-load-empty">
      {{
        isActive(statusId) ? t('askJoobyBenchmark.load.pending') : t('askJoobyBenchmark.load.none')
      }}
    </EmptyState>
    <div v-else key="table" class="min-w-0" data-testid="benchmark-load-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        :empty-text="t('askJoobyBenchmark.load.none')"
        :label="t('askJoobyBenchmark.load.title')"
        :expand-labels="expandLabels"
        row-key="concurrency"
      />
    </div>
  </PanelCard>
</template>
