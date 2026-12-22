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
import type { StatisticsRow } from './model'
import { useUiStore } from '../stores/ui'
import { useFormat } from '../composables/useFormat'
import { cssColourHex } from '../composables/themeColour'
import GridRowSummary from '../components/GridRowSummary.vue'
import ServerChart from '../components/ServerChart.vue'

const props = defineProps<{ row: StatisticsRow; area: string }>()

const { t } = useI18n()
const { fixed, number } = useFormat()
const ui = useUiStore()

const request = computed(() => ({
  title: props.row.label,
  unit: null,
  dark: ui.resolvedTheme === 'jube-dark',
  colour: ui.resolvedTheme ? cssColourHex('--color-primary') : null,
  statistics: {
    min: props.row.min ?? 0,
    max: props.row.max ?? 0,
    mean: props.row.mean ?? 0,
    median: props.row.median ?? 0,
    standardDeviation: props.row.standardDeviation ?? 0,
    histogram: props.row.histogram,
    count: props.row.count,
    firstQuartile: props.row.firstQuartile ?? 0,
    thirdQuartile: props.row.thirdQuartile ?? 0,
    lowerWhisker: props.row.lowerWhisker ?? 0,
    upperWhisker: props.row.upperWhisker ?? 0,
    outlierCount: props.row.outlierCount,
    outliers: props.row.outliers,
  },
  area: props.area,
}))

const stats = computed(() => [
  { label: t('statistics.range'), value: fixed((props.row.max ?? 0) - (props.row.min ?? 0)) },
  {
    label: t('statistics.interquartileRange'),
    value: fixed((props.row.thirdQuartile ?? 0) - (props.row.firstQuartile ?? 0)),
  },
  {
    label: t('statistics.whiskers'),
    value: t('statistics.whiskersValue', {
      lower: fixed(props.row.lowerWhisker),
      upper: fixed(props.row.upperWhisker),
    }),
  },
  {
    label: t('statistics.outliers'),
    value: number(props.row.outlierCount),
    hint: t('statistics.outliersHint'),
  },
])
</script>

<template>
  <div class="@container flex min-w-0 flex-col gap-4" data-testid="statistics-detail">
    <p v-if="!row.hasData" key="none" class="text-sm" role="status">
      {{ t('statistics.noValues') }}
    </p>
    <template v-else>
      <GridRowSummary :stats="stats" testid="statistics-summary" />
      <div class="grid min-w-0 gap-4 @3xl:grid-cols-[2fr_1fr]">
        <ServerChart
          url="/api/Chart/PayloadStatistics/Histogram"
          :body="request"
          :label="t('statistics.histogramOf', { column: row.label })"
          :stale-seconds="3600"
        />
        <ServerChart
          url="/api/Chart/PayloadStatistics/BoxPlot"
          :body="request"
          :label="t('statistics.boxPlotOf', { column: row.label })"
          :stale-seconds="3600"
        />
      </div>
    </template>
  </div>
</template>
