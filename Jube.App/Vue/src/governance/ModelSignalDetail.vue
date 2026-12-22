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
import GridRowSummary from '../components/GridRowSummary.vue'
import ServerChart from '../components/ServerChart.vue'
import { useFormat } from '../composables/useFormat'
import { useUiStore } from '../stores/ui'
import {
  signalChartPath,
  type DriftObservation,
  type InventoryRow,
  type SignalAnalysis,
} from './governanceApi'
import ModelGovernanceSubject from './ModelGovernanceSubject.vue'
import {
  activationRuleSource,
  monthsOf,
  share,
  shareDigits,
  type SignalGridRow,
} from './monitoring'
import TablePort from '../components/TablePort.vue'

const props = defineProps<{
  row: SignalGridRow
  modelGuid: string
  days: number
  analysis: SignalAnalysis
  drift?: DriftObservation
  subject?: InventoryRow
}>()

const { t } = useI18n()
const { number, percent, fixed, dateTime } = useFormat()
const ui = useUiStore()

const scored = computed(() => props.row.sourceId !== activationRuleSource)
const months = computed(() => monthsOf(props.analysis, props.row.sourceId, props.row.name))

const facts = computed(() => {
  const drift = props.drift

  if (!drift) return [{ label: t('governance.drift'), value: t('governance.noObservations') }]

  const readings = [
    {
      label: t('governance.sliding'),
      value: `${fixed(drift.psi, 3)}, ${t(`governance.drifts.${drift.statusId}`)}`,
    },
  ]

  if (drift.fixedPsi !== null && drift.fixedStatusId !== null)
    readings.push({
      label: t('governance.fixed'),
      value: `${fixed(drift.fixedPsi, 3)}, ${t(`governance.drifts.${drift.fixedStatusId}`)}`,
    })

  readings.push({
    label: t('governance.driftChecked'),
    value: dateTime(new Date(drift.observedDate)),
  })

  return readings
})

function part(count: number, whole: number): string {
  const portion = share(count, whole)

  return portion === null || count === 0 ? '' : percent(portion, shareDigits(portion))
}

const chartBody = computed(() => ({
  modelGuid: props.modelGuid,
  days: props.days,
  sourceId: props.row.sourceId,
  name: props.row.name,
  dark: ui.resolvedTheme === 'jube-dark',
}))
</script>

<template>
  <GridRowSummary :facts="facts" :testid="`governance-signal-${row.key}`">
    <p class="text-base-content/70 text-xs">{{ t('governance.driftHint') }}</p>

    <h4 class="text-sm heading-title">{{ t('governance.byMonth') }}</h4>
    <p
      v-if="months.length === 0"
      key="none"
      class="text-base-content/70 text-sm"
      data-testid="governance-signal-no-months"
    >
      {{ t('governance.noActivity') }}
    </p>
    <TablePort v-else key="months">
      <table
        class="table table-sm table-zebra table-pin-rows jube-table"
        data-testid="governance-signal-months"
      >
        <thead>
          <tr>
            <th>{{ t('governance.month') }}</th>
            <th>{{ t('governance.transactions') }}</th>
            <th v-if="scored" key="scored">{{ t('governance.scored') }}</th>
            <th>{{ t(scored ? 'governance.breached' : 'governance.activated') }}</th>
            <th v-for="tag in analysis.tags" :key="tag">{{ tag }}</th>
            <th>{{ t('governance.untagged') }}</th>
            <th>{{ t('governance.held') }}</th>
            <th>{{ t('governance.declined') }}</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="month in months" :key="month.month">
            <td class="font-mono">{{ month.month }}</td>
            <td class="tabular-nums">{{ number(month.transactions) }}</td>
            <td v-if="scored" key="scored" class="tabular-nums">{{ number(month.observed) }}</td>
            <td class="tabular-nums">
              {{ number(month.fired) }}
              <span class="text-base-content/60 text-xs">{{
                part(month.fired, month.observed)
              }}</span>
            </td>
            <td v-for="(tag, index) in analysis.tags" :key="tag" class="tabular-nums">
              {{ number(month.tagCounts[index] ?? 0) }}
              <span class="text-base-content/60 text-xs">{{
                part(month.tagCounts[index] ?? 0, month.fired)
              }}</span>
            </td>
            <td class="tabular-nums">{{ number(month.untagged) }}</td>
            <td class="tabular-nums">{{ number(month.held) }}</td>
            <td class="tabular-nums">{{ number(month.declined) }}</td>
          </tr>
        </tbody>
      </table>
    </TablePort>

    <ServerChart
      v-if="months.length > 0"
      key="chart"
      :url="signalChartPath"
      :body="chartBody"
      :label="`${t('governance.byMonth')}: ${row.name}`"
      :stale-seconds="60"
      empty-on-refusal
    />

    <template v-if="subject">
      <h4 class="text-sm heading-title">{{ t('governance.statement') }}</h4>
      <ModelGovernanceSubject :key="subject.modelGuid" :row="subject" />
    </template>
  </GridRowSummary>
</template>
