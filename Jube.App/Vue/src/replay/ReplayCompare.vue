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
import { Info, TriangleAlert } from 'lucide-vue-next'
import DataGrid from '../components/DataGrid.vue'
import FieldHelp from '../components/FieldHelp.vue'
import GridSection from '../components/GridSection.vue'
import type { GridColumn } from '../components/dataGridTypes'
import { buttonCell, wrappedCell } from '../components/gridCells'
import { directionFor } from '../i18n'
import { useFormat } from '../composables/useFormat'
import { outcomeKey, percent, replayApi, replayCompareKey, type Replay } from './replayApi'

const props = defineProps<{ first: string; second: string }>()

const emit = defineEmits<{ open: [guid: string, id: number] }>()

const { t, locale } = useI18n()
const format = useFormat()

const loaded = useQuery({
  queryKey: computed(() => replayCompareKey(props.first, props.second)),
  queryFn: () => replayApi.compare(props.first, props.second),
  retry: false,
})

const comparison = computed(() => loaded.data.value ?? null)

const sides = computed(() => {
  const now = comparison.value

  return now
    ? [
        { name: t('replay.first'), replay: now.first, agreed: now.firstAgreed },
        { name: t('replay.second'), replay: now.second, agreed: now.secondAgreed },
      ]
    : []
})

const verdict = computed(() => {
  const now = comparison.value

  if (!now || now.commonCases === 0) return 'none'
  if (now.firstAgreed === now.secondAgreed) return 'same'

  return now.firstAgreed > now.secondAgreed ? 'first' : 'second'
})

function prompt(replay: Replay | null): string {
  return replay ? (replay.builtInPrompt ? t('replay.builtIn') : t('replay.custom')) : '–'
}

const direction = computed(() => directionFor(locale.value))

const sideRows = computed(() =>
  sides.value.map((side) => ({
    name: side.name,
    requested: side.replay ? format.dateTime(side.replay.createdDate) : '–',
    prompt: prompt(side.replay),
    hash: side.replay?.agentDefinitionHash.slice(0, 10) ?? '',
    model: side.replay?.modelName ?? '–',
    scored: side.replay?.scored ?? 0,
    missed: side.replay?.missedRisk ?? 0,
    over: side.replay?.overEscalation ?? 0,
    rate: percent(side.replay?.agreementRate ?? null),
    agreed: side.agreed,
  })),
)

const sideColumns = computed<GridColumn[]>(() => [
  { field: 'name', title: '', hiddenTitle: t('replay.comparing') },
  { field: 'requested', title: t('replay.requested'), minWidth: 160 },
  {
    field: 'prompt',
    title: t('replay.prompt'),
    draw: (data) => {
      const row = data as { prompt: string; hash: string }

      return wrappedCell(row.prompt, row.hash)
    },
  },
  { field: 'model', title: t('replay.model') },
  { field: 'scored', title: t('replay.scored'), mono: true },
  { field: 'missed', title: t('replay.missed'), mono: true },
  { field: 'over', title: t('replay.over'), mono: true },
  { field: 'rate', title: t('replay.rate'), mono: true },
  { field: 'agreed', title: t('replay.agreedCommon'), mono: true },
])

type Difference = NonNullable<typeof comparison.value>['differences'][number]

function outcomeColumn(field: 'first' | 'second'): GridColumn {
  return {
    field,
    title: t(`replay.${field}`),
    draw: (data) => {
      const row = data as Difference
      const result = field === 'first' ? row.firstResultId : row.secondResultId
      const outcome = field === 'first' ? row.firstOutcomeId : row.secondOutcomeId

      return buttonCell(
        t(`replay.outcomes.${outcomeKey(outcome)}`),
        'link',
        `replay-difference-${field}-${row.caseId}`,
        () => emit('open', field === 'first' ? props.first : props.second, result),
      )
    },
  }
}

const differenceColumns = computed<GridColumn[]>(() => [
  {
    field: 'caseKeyValue',
    title: t('replay.result.case'),
    draw: (data) => {
      const row = data as Difference

      return wrappedCell(String(row.caseKeyValue ?? row.caseId))
    },
  },
  {
    field: 'humanOutcomeId',
    title: t('replay.result.human'),
    format: (value) => t(`replay.outcomes.${outcomeKey(value as Difference['humanOutcomeId'])}`),
  },
  outcomeColumn('first'),
  outcomeColumn('second'),
])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="replay-compare-view">
    <p
      v-if="loaded.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="replay-compare-failed"
    >
      <TriangleAlert class="size-5" aria-hidden="true" />
      <span>{{ t('replay.compareFailed') }}</span>
    </p>

    <div
      v-else-if="loaded.isPending.value"
      key="loading"
      class="skeleton h-48 w-full"
      role="status"
      :aria-label="t('crud.loading')"
    ></div>

    <template v-else-if="comparison">
      <GridSection key="summary">
        <template #actions>
          <FieldHelp :label="t('replay.comparing')" :text="t('replay.compareHint')" />
        </template>
        <div
          role="note"
          class="alert alert-soft alert-info text-sm"
          data-testid="replay-comparison"
        >
          <Info class="size-5" aria-hidden="true" />
          <div class="flex flex-col gap-1">
            <span>{{
              t('replay.comparison', {
                common: comparison.commonCases,
                same: comparison.sameRecommendation,
                first: comparison.firstAgreed,
                second: comparison.secondAgreed,
              })
            }}</span>
            <span class="font-semibold" data-testid="replay-comparison-verdict">{{
              t(`replay.better.${verdict}`)
            }}</span>
          </div>
        </div>

        <div class="min-w-0" data-testid="replay-compare-sides">
          <DataGrid
            auto-height
            :columns="sideColumns"
            :rows="sideRows"
            :direction="direction"
            :empty-text="t('replay.differencesNone')"
            :label="t('replay.comparing')"
            row-key="name"
          />
        </div>
      </GridSection>

      <GridSection
        key="differences"
        :title="t('replay.differences')"
        :hint="t('replay.differencesHint')"
      >
        <template #actions>
          <span class="badge badge-sm font-mono tabular-nums">{{
            comparison.differences.length
          }}</span>
        </template>

        <p
          v-if="comparison.differences.length === 0"
          key="none"
          class="text-sm text-base-content/70"
          data-testid="replay-differences-empty"
        >
          {{ t('replay.differencesNone') }}
        </p>
        <div v-else key="table" class="min-w-0" data-testid="replay-differences">
          <DataGrid
            auto-height
            :columns="differenceColumns"
            :rows="comparison.differences"
            :direction="direction"
            :empty-text="t('replay.differencesNone')"
            :label="t('replay.differences')"
            row-key="caseId"
          />
        </div>
      </GridSection>
    </template>
  </div>
</template>
