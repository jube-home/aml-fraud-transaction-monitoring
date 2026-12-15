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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ClipboardCheck, ListChecks, TriangleAlert } from 'lucide-vue-next'
import { queryKeys } from '../api/queryKeys'
import DataGrid from '../components/DataGrid.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useDirtyScope } from '../composables/useDirtyScope'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { governanceApi, governanceKey, type InventoryRow } from './governanceApi'
import { signalColumns } from './governanceGrid'
import ModelGovernanceSubject from './ModelGovernanceSubject.vue'
import ModelSignalDetail from './ModelSignalDetail.vue'
import {
  activationRuleSource,
  defaultPeriod,
  latestDrift,
  periodOf,
  periods,
  scoreSources,
  signalRows,
  totalsOf,
  type SignalGridRow,
} from './monitoring'

const props = defineProps<{ modelGuid: string; focus?: string }>()

const emit = defineEmits<{ dirty: [dirty: boolean] }>()

const { t, locale } = useI18n()
const { number, percent, fixed } = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))
const days = ref<number>(defaultPeriod)

const inventory = useQuery({
  queryKey: governanceKey,
  queryFn: () => governanceApi.inventory(),
  staleTime: 15_000,
  retry: false,
})

const signals = useQuery({
  queryKey: computed(() => [
    ...queryKeys.service('ModelGovernance'),
    'signals',
    props.modelGuid,
    days.value,
  ]),
  queryFn: () => governanceApi.signals(props.modelGuid, days.value),
  enabled: computed(() => props.modelGuid !== ''),
  staleTime: 60_000,
  retry: false,
})

const observations = useQuery({
  queryKey: computed(() => [...queryKeys.service('ModelGovernance'), 'drift', props.modelGuid]),
  queryFn: () => governanceApi.observations(props.modelGuid),
  enabled: computed(() => props.modelGuid !== ''),
  retry: false,
})

const model = computed(() =>
  (inventory.data.value ?? []).find((row) => row.kindId === 1 && row.modelGuid === props.modelGuid),
)

const scoring = computed<InventoryRow[]>(() =>
  (inventory.data.value ?? []).filter(
    (row) => row.kindId !== 1 && row.parentModelGuid === props.modelGuid,
  ),
)

const drift = computed(() => latestDrift(observations.data.value ?? []))
const totals = computed(() => totalsOf(signals.data.value))
const tags = computed(() => signals.data.value?.tags ?? [])

const rules = computed(() =>
  signalRows(signals.data.value, [activationRuleSource], observations.data.value ?? [], []),
)
const scores = computed(() =>
  signalRows(signals.data.value, scoreSources, observations.data.value ?? [], scoring.value),
)

const format = { number, percent, fixed }

const ruleColumns = computed(() => signalColumns({ t, tags: tags.value, scores: false, ...format }))
const scoreColumns = computed(() => signalColumns({ t, tags: tags.value, scores: true, ...format }))

const focused = computed(() => {
  const found = scores.value.find((row) => row.modelGuid === props.focus)

  return found ? [found.key] : []
})

function subjectOf(row: SignalGridRow): InventoryRow | undefined {
  return scoring.value.find((candidate) => candidate.modelGuid === row.modelGuid)
}

const unsaved = useDirtyScope()

watch(unsaved, (value) => emit('dirty', value))
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4 [--grid-port:24rem]" data-testid="model-governance-panel">
    <div v-if="inventory.isError.value" key="error" role="alert" class="alert alert-error">
      <TriangleAlert class="size-5" aria-hidden="true" />
      <span>{{ t('governance.failed') }}</span>
    </div>
    <div
      v-else-if="inventory.isPending.value"
      key="pending"
      class="skeleton h-32 w-full"
      role="status"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
    </div>
    <template v-else>
      <PanelCard v-if="model" key="model" :title="t('governance.panel')" :level="2">
        <template #icon>
          <ClipboardCheck class="size-4" />
        </template>
        <ModelGovernanceSubject :row="model" />
      </PanelCard>

      <PanelCard :title="t('governance.signals')" :level="2" :hint="t('governance.signalsHint')">
        <template #icon>
          <ListChecks class="size-4" />
        </template>
        <template #actions>
          <label class="flex items-center gap-2">
            <span class="label text-xs">{{ t('governance.period') }}</span>
            <select
              class="select select-sm"
              :value="days"
              data-testid="governance-period"
              @change="days = periodOf(($event.target as HTMLSelectElement).value)"
            >
              <option v-for="period in periods" :key="period" :value="period">
                {{ t('governance.days', { n: period }) }}
              </option>
            </select>
          </label>
        </template>

        <div v-if="signals.isError.value" key="failed" role="alert" class="alert alert-error">
          <TriangleAlert class="size-5" aria-hidden="true" />
          <span>{{ t('governance.signalsFailed') }}</span>
        </div>
        <div
          v-else-if="signals.isPending.value"
          key="loading"
          class="skeleton h-40 w-full"
          role="status"
        >
          <span class="sr-only">{{ t('crud.loading') }}</span>
        </div>
        <div v-else key="signals" class="flex min-w-0 flex-col gap-4">
          <div
            v-if="totals"
            key="totals"
            class="stats stats-vertical border-base-300 w-full border lg:stats-horizontal"
            data-testid="governance-totals"
          >
            <div class="stat px-4 py-2">
              <div class="stat-title">{{ t('governance.transactions') }}</div>
              <div class="stat-value font-mono text-xl tabular-nums">
                {{ number(totals.transactions) }}
              </div>
            </div>
            <div class="stat px-4 py-2">
              <div class="stat-title">{{ t('governance.held') }}</div>
              <div class="stat-value font-mono text-xl tabular-nums">
                {{ number(totals.held) }}
              </div>
            </div>
            <div class="stat px-4 py-2">
              <div class="stat-title">{{ t('governance.declined') }}</div>
              <div class="stat-value font-mono text-xl tabular-nums">
                {{ number(totals.declined) }}
              </div>
            </div>
            <div v-for="(tag, index) in tags" :key="tag" class="stat px-4 py-2">
              <div class="stat-title">{{ tag }}</div>
              <div class="stat-value font-mono text-xl tabular-nums">
                {{ number(totals.tagCounts[index] ?? 0) }}
              </div>
            </div>
          </div>

          <section class="flex min-w-0 flex-col gap-2" data-testid="governance-rules">
            <div class="flex items-center gap-2">
              <h4 class="text-sm heading-title">{{ t('governance.rules') }}</h4>
              <span class="badge badge-ghost badge-sm">{{ t('governance.activated') }}</span>
              <FieldHelp :label="t('governance.rules')" :text="t('governance.rulesHint')" />
            </div>
            <DataGrid
              :columns="ruleColumns"
              :rows="rules"
              :direction="direction"
              :pager-labels="pagerLabels"
              :page-size="25"
              :empty-text="t('governance.noRules')"
              :label="t('governance.rules')"
              :expand-labels="expandLabels"
              row-key="key"
            >
              <template #summary="{ row }">
                <ModelSignalDetail
                  v-if="signals.data.value"
                  :row="row as SignalGridRow"
                  :model-guid="modelGuid"
                  :days="days"
                  :analysis="signals.data.value"
                  :drift="drift.get((row as SignalGridRow).key)"
                />
              </template>
            </DataGrid>
          </section>

          <section class="flex min-w-0 flex-col gap-2" data-testid="governance-scores">
            <div class="flex items-center gap-2">
              <h4 class="text-sm heading-title">{{ t('governance.scores') }}</h4>
              <span class="badge badge-ghost badge-sm">{{
                t('governance.breachedNotActivated')
              }}</span>
              <FieldHelp :label="t('governance.scores')" :text="t('governance.scoresHint')" />
            </div>
            <DataGrid
              :columns="scoreColumns"
              :rows="scores"
              :direction="direction"
              :pager-labels="pagerLabels"
              :page-size="25"
              :empty-text="t('governance.noScores')"
              :label="t('governance.scores')"
              :expand-labels="expandLabels"
              :expanded-keys="focused"
              row-key="key"
            >
              <template #summary="{ row }">
                <ModelSignalDetail
                  v-if="signals.data.value"
                  :row="row as SignalGridRow"
                  :model-guid="modelGuid"
                  :days="days"
                  :analysis="signals.data.value"
                  :drift="drift.get((row as SignalGridRow).key)"
                  :subject="subjectOf(row as SignalGridRow)"
                />
              </template>
            </DataGrid>
          </section>
        </div>
      </PanelCard>
    </template>
  </div>
</template>
