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
import { useRouter } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { ChevronLeft, ChevronRight, Filter, ListFilter, ListTree, X } from 'lucide-vue-next'
import { meQueryOptions } from '../auth/me'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import FieldHelp from '../components/FieldHelp.vue'
import GridRowSummary from '../components/GridRowSummary.vue'
import PanelCard from '../components/PanelCard.vue'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import {
  emptyFilter,
  filterableHealthFlags,
  healthFlagIds,
  pollInterval,
  runMonitorApi,
  runsKey,
  runStateIds,
  runStates,
  stopReasonIds,
  stopReasons,
  type RunFilter,
  type RunRow,
} from './askJoobyRunMonitorApi'
import { runColumns, runFacts, runStats, type RunGridContext, type RunsView } from './runGrid'

const view = defineModel<RunsView>('view', { required: true })

const emit = defineEmits<{
  open: [rootRunId: number]
  shown: [count: number]
}>()

const { t, locale } = useI18n()
const router = useRouter()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()
const me = useQuery(meQueryOptions)

const landlord = computed(() => me.data.value?.landlord === true)
const direction = computed(() => directionFor(locale.value))

const draft = ref<RunFilter>({ ...view.value.applied })
const applied = computed(() => view.value.applied)
const cursors = computed(() => view.value.cursors)
const cursor = computed(() => cursors.value[cursors.value.length - 1] ?? null)

const loaded = useQuery({
  queryKey: computed(() => runsKey(applied.value, cursor.value)),
  queryFn: () => runMonitorApi.list(applied.value, cursor.value),
  refetchInterval: (query) =>
    cursor.value === null ? pollInterval(query.state.data, applied.value) : false,
  retry: false,
})

const rows = computed<RunRow[]>(() => loaded.data.value?.rows ?? [])

watch(
  () => (loaded.data.value ? rows.value.length : undefined),
  (count) => {
    if (count !== undefined) emit('shown', count)
  },
  { immediate: true },
)

function apply(): void {
  view.value = { applied: { ...draft.value }, cursors: [null] }
}

function clear(): void {
  draft.value = { ...emptyFilter }
  apply()
}

function older(): void {
  const next = loaded.data.value?.nextAfterId

  if (next !== null && next !== undefined)
    view.value = { ...view.value, cursors: [...cursors.value, next] }
}

function newer(): void {
  if (cursors.value.length > 1) view.value = { ...view.value, cursors: cursors.value.slice(0, -1) }
}

function when(value: string | null): string {
  if (value === null) return ''

  const date = new Date(value.endsWith('Z') ? value : `${value}Z`)

  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat(locale.value, {
        month: 'short',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
      }).format(date)
}

const context = computed<RunGridContext>(() => ({
  t,
  landlord: landlord.value,
  when,
  runHref: (rootRunId) => router.resolve({ name: 'adminAskJoobyRun', params: { rootRunId } }).href,
  processHref: (id) => router.resolve({ name: 'adminProcessInstance', params: { id } }).href,
  open: (rootRunId) => emit('open', rootRunId),
  openProcess: (id) => void router.push({ name: 'adminProcessInstance', params: { id } }),
}))

const columns = computed(() => runColumns(context.value))

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as RunRow).rootRunId)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="runs-list">
    <PanelCard :title="t('payloadGrid.filters')" :level="2" compact>
      <template #icon>
        <ListFilter class="size-4" />
      </template>
      <form
        class="flex flex-wrap items-end gap-3"
        data-testid="runs-filters"
        @submit.prevent="apply"
      >
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.state') }}</span>
          <select
            v-model.number="draft.state"
            class="select select-sm w-36"
            data-testid="runs-filter-state"
          >
            <option value="">{{ t('askJoobyRuns.filters.any') }}</option>
            <option v-for="state in runStates" :key="state" :value="runStateIds[state]">
              {{ t(`askJoobyRuns.states.${state}`) }}
            </option>
          </select>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.stopReason') }}</span>
          <select
            v-model.number="draft.stopReason"
            class="select select-sm w-40"
            data-testid="runs-filter-stop"
          >
            <option value="">{{ t('askJoobyRuns.filters.any') }}</option>
            <option v-for="reason in stopReasons" :key="reason" :value="stopReasonIds[reason]">
              {{ t(`askJoobyRuns.stopReasons.${reason}`) }}
            </option>
          </select>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.health') }}</span>
          <select
            v-model.number="draft.health"
            class="select select-sm w-40"
            data-testid="runs-filter-health"
          >
            <option value="">{{ t('askJoobyRuns.filters.any') }}</option>
            <option v-for="flag in filterableHealthFlags" :key="flag" :value="healthFlagIds[flag]">
              {{ t(`askJoobyRuns.health.${flag}`) }}
            </option>
          </select>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.agent') }}</span>
          <input
            v-model="draft.agent"
            type="text"
            class="input input-sm w-44"
            data-testid="runs-filter-agent"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.user') }}</span>
          <input
            v-model="draft.user"
            type="text"
            class="input input-sm w-40"
            data-testid="runs-filter-user"
          />
        </label>
        <label v-if="landlord" class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.tenant') }}</span>
          <input
            v-model="draft.tenant"
            type="text"
            inputmode="numeric"
            class="input input-sm w-28"
            data-testid="runs-filter-tenant"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.from') }}</span>
          <input
            v-model="draft.from"
            type="datetime-local"
            class="input input-sm"
            data-testid="runs-filter-from"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.to') }}</span>
          <input
            v-model="draft.to"
            type="datetime-local"
            class="input input-sm"
            data-testid="runs-filter-to"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.minDuration') }}</span>
          <input
            v-model="draft.minDurationSeconds"
            type="text"
            inputmode="numeric"
            class="input input-sm w-24"
            data-testid="runs-filter-duration"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.minTokens') }}</span>
          <input
            v-model="draft.minTokens"
            type="text"
            inputmode="numeric"
            class="input input-sm w-28"
            data-testid="runs-filter-tokens"
          />
        </label>
        <button type="submit" class="btn btn-sm btn-primary" data-testid="runs-apply">
          <Filter class="size-4" aria-hidden="true" />
          {{ t('askJoobyRuns.filters.apply') }}
        </button>
        <button type="button" class="btn btn-sm btn-ghost" data-testid="runs-clear" @click="clear">
          <X class="size-4" aria-hidden="true" />
          {{ t('askJoobyRuns.filters.clear') }}
        </button>
      </form>
    </PanelCard>

    <p
      v-if="loaded.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="runs-failed"
    >
      {{ t('askJoobyRuns.failed') }}
    </p>

    <div
      v-else-if="loaded.isLoading.value"
      key="loading"
      class="skeleton h-64 w-full"
      role="status"
      :aria-label="t('crud.loading')"
      data-testid="runs-list-loading"
    ></div>

    <PanelCard
      v-else-if="loaded.data.value"
      key="list"
      :title="t('askJoobyRuns.title')"
      :level="2"
      flush
    >
      <template #icon>
        <ListTree class="size-4" />
      </template>
      <template #actions>
        <FieldHelp :label="t('askJoobyRuns.title')" :text="t('askJoobyRuns.hint')" />
        <span class="badge badge-sm font-mono tabular-nums">{{ rows.length }}</span>
        <span
          class="badge badge-sm ms-auto"
          :class="loaded.data.value.liveCount > 0 ? 'badge-info' : 'badge-ghost'"
          data-testid="runs-live-count"
        >
          {{ t('askJoobyRuns.liveCount', { count: loaded.data.value.liveCount }) }}
        </span>
      </template>

      <p
        v-if="rows.length === 0"
        key="empty"
        class="p-3 text-sm text-base-content/70"
        data-testid="runs-empty"
      >
        {{ t('askJoobyRuns.empty') }}
      </p>

      <div v-else key="table" class="max-w-full min-w-0" data-testid="runs-table">
        <DataGrid
          :columns="columns"
          :rows="rows"
          :direction="direction"
          :pager-labels="pagerLabels"
          :empty-text="t('askJoobyRuns.empty')"
          :label="t('askJoobyRuns.title')"
          :expand-labels="expandLabels"
          auto-height
          row-key="rootRunId"
          @action="onAction"
        >
          <template #summary="{ row }">
            <GridRowSummary
              v-if="row"
              :stats="runStats(row as RunRow, context)"
              :facts="runFacts(row as RunRow, context)"
              :testid="`runs-summary-${(row as RunRow).rootRunId}`"
            />
          </template>
        </DataGrid>
      </div>

      <div class="flex flex-wrap justify-end gap-2 border-t border-base-300 px-2 pt-2">
        <button
          type="button"
          class="btn btn-sm"
          :disabled="cursors.length < 2"
          data-testid="runs-newer"
          @click="newer"
        >
          <ChevronLeft class="size-4 rtl:rotate-180" aria-hidden="true" />
          {{ t('askJoobyRuns.newer') }}
        </button>
        <button
          type="button"
          class="btn btn-sm"
          :disabled="!loaded.data.value.hasMore"
          data-testid="runs-older"
          @click="older"
        >
          {{ t('askJoobyRuns.older') }}
          <ChevronRight class="size-4 rtl:rotate-180" aria-hidden="true" />
        </button>
      </div>
    </PanelCard>
  </div>
</template>
