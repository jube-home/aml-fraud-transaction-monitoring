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
import { MessagesSquare } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { askColumns } from './modelBenchmarkGrid'
import {
  modelBenchmarkApi,
  recordRefetchInterval,
  runAsksKey,
  type AskResult,
} from './modelBenchmarkApi'

const props = defineProps<{ guid: string; statusId: number }>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()

const direction = computed(() => directionFor(locale.value))

const asks = useQuery({
  queryKey: computed(() => runAsksKey(props.guid)),
  queryFn: () => modelBenchmarkApi.asks(props.guid),
  refetchInterval: () => recordRefetchInterval(props.statusId),
  retry: false,
})

const rows = computed(() =>
  (asks.data.value ?? []).map((ask: AskResult) => ({
    ...ask,
    toolRecallText:
      ask.expectedTools.length > 0
        ? `${format.number(ask.expectedToolsCalled)} / ${format.number(ask.expectedTools.length)}`
        : '',
    errorText: [ask.errorKind, ...ask.failures].filter((part) => part && part !== '').join(' · '),
  })),
)

const columns = computed(() =>
  askColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
    percent: (value) => format.percent(value),
  }),
)
</script>

<template>
  <PanelCard :level="2" :title="t('askJoobyBenchmark.asks.title')" :flush="rows.length > 0">
    <template #icon>
      <MessagesSquare class="size-4" />
    </template>
    <ApiAlert v-if="asks.isError.value" key="failed" data-testid="benchmark-asks-failed">
      {{ t('askJoobyBenchmark.failed') }}
    </ApiAlert>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="benchmark-asks-empty">
      {{ t('askJoobyBenchmark.asks.none') }}
    </EmptyState>
    <div v-else key="table" class="min-w-0" data-testid="benchmark-asks-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        :empty-text="t('askJoobyBenchmark.asks.none')"
        :label="t('askJoobyBenchmark.asks.title')"
        row-key="askId"
      >
      </DataGrid>
    </div>
  </PanelCard>
</template>
