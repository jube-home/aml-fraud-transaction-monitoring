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
import { directionFor } from '../i18n'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import {
  statisticsRows,
  type PayloadStatistics,
  type StatisticsLabels,
  type StatisticsRow,
} from './model'
import DataGrid from '../components/DataGrid.vue'
import StatisticsDetail from './StatisticsDetail.vue'
import type { GridColumn } from '../components/dataGridTypes'

const props = defineProps<{
  area: string
  statistics: PayloadStatistics | null | undefined
  labels?: StatisticsLabels | null
}>()

const { t, locale } = useI18n()
const { fixed, number } = useFormat()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))
const rows = computed(() => statisticsRows(props.statistics, props.labels))

type Figure =
  'min' | 'firstQuartile' | 'median' | 'thirdQuartile' | 'max' | 'mean' | 'standardDeviation'

function figure(field: Figure, title: string): GridColumn {
  return {
    field,
    title,
    align: 'end',
    mono: true,
    width: 110,
    format: (value) => fixed(value as number | null),
  }
}

const columns = computed<GridColumn[]>(() => [
  { field: 'label', title: t('statistics.col.column'), minWidth: 180 },
  {
    field: 'count',
    title: t('statistics.col.count'),
    align: 'end',
    mono: true,
    width: 100,
    format: (value) => number(value as number),
  },
  figure('min', t('statistics.col.min')),
  figure('firstQuartile', t('statistics.col.firstQuartile')),
  figure('median', t('statistics.col.median')),
  figure('thirdQuartile', t('statistics.col.thirdQuartile')),
  figure('max', t('statistics.col.max')),
  figure('mean', t('statistics.col.mean')),
  figure('standardDeviation', t('statistics.col.standardDeviation')),
])
</script>

<template>
  <section class="flex flex-col gap-2" data-testid="grid-statistics">
    <h3 class="text-sm heading-title">{{ t('statistics.title') }}</h3>
    <p v-if="rows.length === 0" class="text-sm" data-testid="statistics-empty">
      {{ t('statistics.empty') }}
    </p>
    <DataGrid
      v-else
      :columns="columns"
      :rows="rows"
      :direction="direction"
      :empty-text="t('statistics.empty')"
      :label="t('statistics.title')"
      :expand-labels="expandLabels"
      row-key="column"
    >
      <template #summary="{ row }">
        <StatisticsDetail v-if="row" :row="row as StatisticsRow" :area="area" />
      </template>
    </DataGrid>
  </section>
</template>
