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
import { computed, toRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ClipboardList, Lightbulb, ListChecks, TriangleAlert } from 'lucide-vue-next'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import {
  filterResults,
  percent,
  recommendationFigures,
  recommendationTone,
  replayApi,
  replayResultsKey,
  replayState,
  replayVerdicts,
  stateTone,
  toneClass,
  type ReplayResult,
} from './replayApi'
import { resultColumns } from './replayGrid'
import { useCollapsedCards } from '../preferences/useCollapsedCards'
import { useBeatContext } from '../story/beatContext'

const props = defineProps<{ guid: string }>()

const emit = defineEmits<{ open: [id: number] }>()
const cards = useCollapsedCards()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const loaded = useQuery({
  queryKey: computed(() => replayResultsKey(props.guid)),
  queryFn: () => replayApi.results(props.guid),
  refetchInterval: (query) => {
    const status = query.state.data?.replay?.statusId

    return status === replayState.pending || status === replayState.running ? 10_000 : false
  },
  retry: false,
})

const replay = computed(() => loaded.data.value?.replay ?? null)
const filters = useBeatContext('replayResultFilters', () => ({ verdict: 0, waitingOnly: false }))
const verdict = toRef(filters, 'verdict')
const waitingOnly = toRef(filters, 'waitingOnly')

const rows = computed<ReplayResult[]>(() =>
  filterResults(loaded.data.value?.results ?? [], verdict.value, waitingOnly.value),
)

const columns = computed(() => resultColumns({ t, open: (id) => emit('open', id) }))

const facts = computed(() => {
  const now = replay.value

  if (!now) return []

  return [
    {
      label: t('replay.requested'),
      value: `${format.dateTime(now.createdDate)} · ${now.createdUser}`,
    },
    { label: t('replay.model'), value: now.modelName ?? t('replay.modelUnknown') },
    {
      label: t('replay.window'),
      value: `${format.date(now.fromDate)} – ${format.date(now.toDate)}`,
    },
    { label: t('replay.asOf'), value: String(now.asOfMinutes) },
    { label: t('replay.maximum'), value: String(now.maximumCases) },
    {
      label: t('replay.ran'),
      value:
        now.startedDate && now.completedDate
          ? `${format.dateTime(now.startedDate)} – ${format.dateTime(now.completedDate)}`
          : now.startedDate
            ? format.dateTime(now.startedDate)
            : '–',
    },
  ]
})

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as ReplayResult).id)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="replay-record">
    <p
      v-if="loaded.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="replay-record-failed"
    >
      <TriangleAlert class="size-5" aria-hidden="true" />
      <span>{{ t('replay.recordFailed') }}</span>
    </p>

    <div v-else-if="loaded.isPending.value" key="loading" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-32 w-full"></div>
      <div class="skeleton h-64 w-full"></div>
    </div>

    <template v-else-if="replay">
      <PanelCard key="what" :title="t('replay.what')" :level="2" :hint="t('replay.whatHint')">
        <template #icon>
          <ClipboardList class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-sm ms-auto"
            :class="toneClass('badge', stateTone(replay.statusId))"
            data-testid="replay-record-state"
            >{{ t(`replay.states.${replay.statusId}`) }}</span
          >
        </template>

        <div
          v-if="replay.error"
          key="error"
          role="alert"
          class="alert alert-error text-sm"
          data-testid="replay-record-error"
        >
          <TriangleAlert class="size-5" aria-hidden="true" />
          <span>{{ replay.error }}</span>
        </div>

        <dl
          class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm"
          data-testid="replay-record-facts"
        >
          <template v-for="fact in facts" :key="fact.label">
            <dt class="text-secondary">{{ fact.label }}</dt>
            <dd dir="auto">{{ fact.value }}</dd>
          </template>
        </dl>

        <details
          class="collapse collapse-arrow border border-base-300 bg-base-100"
          data-testid="replay-record-prompt"
          :open="cards.isOpen('replayRecord:prompt')"
          @toggle="cards.toggled('replayRecord:prompt', $event)"
        >
          <summary class="collapse-title min-h-0 py-2 text-sm heading-title">
            {{ replay.builtInPrompt ? t('replay.promptBuiltIn') : t('replay.promptCustom') }}
            <span class="ms-2 font-mono text-xs font-normal text-base-content/70">{{
              replay.agentDefinitionHash.slice(0, 10)
            }}</span>
          </summary>
          <div class="collapse-content">
            <p dir="auto" class="text-sm whitespace-pre-wrap">{{ replay.prompt }}</p>
          </div>
        </details>
      </PanelCard>

      <div
        key="figures"
        class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4"
        data-testid="replay-record-figures"
      >
        <StatCard
          :title="t('replay.rate')"
          :help="t('replay.help.rate')"
          small
          value-testid="replay-figure-rate"
        >
          {{ percent(replay.agreementRate) }}
          <template #more>
            <div class="stat-desc">
              {{ t('replay.of', { count: replay.agreed, total: replay.scored }) }}
            </div>
          </template>
        </StatCard>
        <StatCard
          :title="t('replay.missed')"
          :help="t('replay.help.missed')"
          small
          value-testid="replay-figure-missed"
        >
          <span :class="replay.missedRisk > 0 ? 'text-error' : ''">{{ replay.missedRisk }}</span>
        </StatCard>
        <StatCard
          :title="t('replay.over')"
          :help="t('replay.help.over')"
          small
          value-testid="replay-figure-over"
        >
          {{ replay.overEscalation }}
        </StatCard>
        <StatCard
          :title="t('replay.inconclusive')"
          :help="t('replay.help.inconclusive')"
          small
          value-testid="replay-figure-inconclusive"
        >
          {{ replay.inconclusive }}
        </StatCard>
        <StatCard
          :title="t('replay.selected')"
          :help="t('replay.help.selected')"
          small
          value-testid="replay-figure-selected"
        >
          {{ replay.casesSelected }}
        </StatCard>
        <StatCard
          :title="t('replay.scored')"
          :help="t('replay.help.scored')"
          small
          value-testid="replay-figure-scored"
        >
          {{ replay.scored }}
        </StatCard>
        <StatCard
          :title="t('replay.unusable')"
          :help="t('replay.help.unusable')"
          small
          value-testid="replay-figure-unusable"
        >
          {{ replay.unusable }}
        </StatCard>
        <StatCard
          :title="t('replay.audit.column')"
          :help="t('replay.help.audited')"
          small
          value-testid="replay-figure-audited"
        >
          {{ replay.audited }}
          <template #more>
            <div class="stat-desc">
              {{ t('replay.audit.waiting', { count: replay.awaitingAudit }) }}
            </div>
          </template>
        </StatCard>
      </div>

      <PanelCard
        v-if="replay.recommendations.length > 0"
        key="advice"
        :title="t('replay.advice.title')"
        :level="2"
        :hint="t('replay.advice.hint')"
      >
        <template #icon>
          <Lightbulb class="size-4" />
        </template>

        <ul class="flex flex-col gap-2" data-testid="replay-recommendations">
          <li
            v-for="item in replay.recommendations"
            :key="item.recommendationId"
            class="alert alert-soft items-start text-sm"
            :class="toneClass('alert', recommendationTone(item.recommendationId))"
            :data-testid="`replay-recommendation-${item.recommendationId}`"
          >
            <div class="flex flex-col gap-1">
              <span class="font-semibold">{{
                t(`replay.advice.finding.${item.recommendationId}`, recommendationFigures(item))
              }}</span>
              <span>{{ t(`replay.advice.action.${item.recommendationId}`) }}</span>
            </div>
          </li>
        </ul>
      </PanelCard>

      <PanelCard key="cases" :title="t('replay.cases')" :level="2" flush>
        <template #icon>
          <ListChecks class="size-4" />
        </template>
        <template #actions>
          <FieldHelp :label="t('replay.cases')" :text="t('replay.casesHint')" />
          <span class="badge badge-sm font-mono tabular-nums" data-testid="replay-results-count">{{
            rows.length
          }}</span>
          <label class="ms-auto flex items-center gap-2 text-sm">
            <span>{{ t('replay.result.verdict') }}</span>
            <select
              v-model.number="verdict"
              class="select select-sm w-44"
              data-testid="replay-results-verdict"
            >
              <option :value="0">{{ t('replay.all') }}</option>
              <option v-for="id in replayVerdicts" :key="id" :value="id">
                {{ t(`replay.verdicts.${id}`) }}
              </option>
            </select>
          </label>
          <label class="flex items-center gap-2 text-sm">
            <input
              v-model="waitingOnly"
              type="checkbox"
              class="checkbox checkbox-xs"
              data-testid="replay-results-waiting"
            />
            <span>{{ t('replay.audit.onlyWaiting') }}</span>
          </label>
        </template>

        <p
          v-if="loaded.data.value && loaded.data.value.withheld > 0"
          key="withheld"
          class="px-3 pt-2 text-sm text-base-content/70"
          data-testid="replay-results-withheld"
        >
          {{ t('replay.withheld', { count: loaded.data.value.withheld }) }}
        </p>

        <p
          v-if="rows.length === 0"
          key="empty"
          class="p-3 text-sm text-base-content/70"
          data-testid="replay-results-empty"
        >
          {{ t('replay.casesNone') }}
        </p>

        <div v-else key="table" class="max-w-full min-w-0" data-testid="replay-results-table">
          <DataGrid
            :columns="columns"
            :rows="rows"
            :direction="direction"
            :pager-labels="pagerLabels"
            :page-size="25"
            :empty-text="t('replay.casesNone')"
            :label="t('replay.cases')"
            :expand-labels="expandLabels"
            row-key="id"
            @action="onAction"
          />
        </div>
      </PanelCard>
    </template>
  </div>
</template>
