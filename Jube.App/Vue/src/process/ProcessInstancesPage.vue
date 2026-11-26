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
import { computed, reactive, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { useInfiniteQuery, useQuery } from '@tanstack/vue-query'
import {
  ArrowDownWideNarrow,
  ArrowUpNarrowWide,
  ChevronDown,
  GitBranch,
  Search,
  ShieldAlert,
  X,
} from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import DataGrid from '../components/DataGrid.vue'
import FieldHelp from '../components/FieldHelp.vue'
import GridExportButtons from '../components/GridExportButtons.vue'
import PanelCard from '../components/PanelCard.vue'
import type { GridActionEvent, GridColumn } from '../components/dataGridTypes'
import { usePagerLabels } from '../composables/usePagerLabels'
import { exportCap, saveText, toCsv } from '../cases/exportRows'
import { buildWorkbook, saveBuffer, type SheetColumn } from '../export/xlsx'
import { directionFor } from '../i18n'
import { gridLink, gridText } from './gridLink'
import { formatWhen } from './instanceApi'
import {
  instanceAge,
  instanceColumns,
  instanceRow,
  instanceWaiting,
  type InstanceGridRow,
} from './instanceGrid'
import {
  filtersFromQuery,
  queryFromFilters,
  requestOf,
  searchApi,
  searchKey,
  searchPermission,
  searchRowStateNames,
  waitingMode,
  waitingName,
  type SearchFilters,
  type SearchRow,
  type SearchSort,
  type SearchState,
} from './searchApi'

const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()
const pagerLabels = usePagerLabels()
const direction = computed(() => directionFor(locale.value))
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, searchPermission))

const filters = computed(() => filtersFromQuery(route.query))

const draft = reactive({
  businessKey: '',
  caseKeyValue: '',
  startedUser: '',
  waitMode: '',
  waitName: '',
})

watch(
  () =>
    JSON.stringify([
      filters.value.businessKey,
      filters.value.caseKeyValue,
      filters.value.startedUser,
      filters.value.waitingOn,
    ]),
  () => {
    const value = filters.value

    draft.businessKey = value.businessKey
    draft.caseKeyValue = value.caseKeyValue
    draft.startedUser = value.startedUser
    draft.waitMode = waitingMode(value.waitingOn)
    draft.waitName = waitingName(value.waitingOn)
  },
  { immediate: true },
)

const result = useInfiniteQuery({
  queryKey: computed(
    () => [...searchKey, 'list', queryFromFilters(filters.value), filters.value.state] as const,
  ),
  queryFn: ({ pageParam }) => searchApi.search(requestOf(filters.value, pageParam || undefined)),
  initialPageParam: '',
  getNextPageParam: (last) => last.nextCursor ?? undefined,
  enabled: allowed,
  staleTime: 0,
  retry: false,
})

const rows = computed<SearchRow[]>(() =>
  (result.data.value?.pages ?? []).flatMap((page) => page.rows),
)
const first = computed(() => result.data.value?.pages[0])
const total = computed(() => first.value?.total ?? 0)

const counts = computed(() => {
  const byState = new Map((first.value?.byState ?? []).map((facet) => [facet.name, facet.count]))
  const running = byState.get('RUNNING') ?? 0
  const completed = (byState.get('COMPLETED') ?? 0) + (byState.get('CANCELLED') ?? 0)

  return { running, completed, all: running + completed }
})

function options(facets: { name: string }[] | undefined, selected: string): string[] {
  const names = (facets ?? []).map((facet) => facet.name)

  return selected !== '' && !names.includes(selected) ? [selected, ...names] : names
}

const definitions = computed(() => options(first.value?.byDefinition, filters.value.definitionKey))
const steps = computed(() => options(first.value?.byStep, filters.value.stepKey))

const asOf = computed(() => {
  const dates = rows.value
    .map((row) => row.mirroredDate)
    .filter((date): date is string => date !== null)

  return dates.length === 0 ? null : dates.reduce((a, b) => (a < b ? a : b))
})

const waitNeedsName = computed(() => draft.waitMode === 'role' || draft.waitMode === 'user')

function apply(patch: Partial<SearchFilters>): void {
  void router.replace({ query: queryFromFilters({ ...filters.value, ...patch }) })
}

function waitingValue(): string {
  if (!waitNeedsName.value) return draft.waitMode

  return draft.waitName.trim() === '' ? '' : `${draft.waitMode}:${draft.waitName.trim()}`
}

function submit(): void {
  const patch = {
    businessKey: draft.businessKey.trim(),
    caseKeyValue: draft.caseKeyValue.trim(),
    startedUser: draft.startedUser.trim(),
    waitingOn: waitingValue(),
  }

  const unchanged =
    JSON.stringify(queryFromFilters({ ...filters.value, ...patch })) ===
    JSON.stringify(queryFromFilters(filters.value))

  if (unchanged) void result.refetch()
  else apply(patch)
}

function pickWaiting(event: Event): void {
  draft.waitMode = (event.target as HTMLSelectElement).value

  if (!waitNeedsName.value) apply({ waitingOn: draft.waitMode })
}

function pick(
  field: 'definitionKey' | 'stepKey' | 'startedFrom' | 'startedTo' | 'endedFrom' | 'endedTo',
) {
  return (event: Event) =>
    apply({
      [field]: (event.target as HTMLInputElement | HTMLSelectElement).value,
    } as Partial<SearchFilters>)
}

function toggle(field: 'overdue' | 'hasIncident') {
  return (event: Event) =>
    apply({ [field]: (event.target as HTMLInputElement).checked } as Partial<SearchFilters>)
}

function pickSort(event: Event): void {
  apply({ sort: (event.target as HTMLSelectElement).value as SearchSort })
}

function clear(): void {
  void router.replace({ query: {} })
}

const states: SearchState[] = ['running', 'completed', 'all']

const pristine = computed(() => Object.keys(queryFromFilters(filters.value)).length === 0)

function openInstance(instanceId: number): void {
  void router.push({ name: 'adminProcessInstance', params: { id: instanceId } })
}

function processCell(row: InstanceGridRow): Element {
  return gridLink({
    text: row.process,
    href: router.resolve({ name: 'adminProcessInstance', params: { id: row.instanceId } }).href,
    className: 'link link-hover',
    testId: `instance-open-${row.instanceId}`,
    open: () => openInstance(row.instanceId),
  })
}

function caseCell(row: InstanceGridRow): Element {
  if (row.caseId === null) return gridText(row.businessKey)

  const to = { name: 'caseDetail', params: { caseId: row.caseId } }

  return gridLink({
    text: row.about,
    href: router.resolve(to).href,
    className: 'link',
    testId: `search-case-${row.instanceId}`,
    open: () => void router.push(to),
  })
}

const gridContext = computed(() => ({ t, locale: locale.value }))
const gridRows = computed(() => rows.value.map((row) => instanceRow(row, gridContext.value)))

const gridColumns = computed<GridColumn[]>(() =>
  instanceColumns(gridContext.value, { process: processCell, about: caseCell }),
)

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') openInstance((event.row as SearchRow).instanceId)
}

const columns = computed<SheetColumn[]>(() => [
  { title: t('processSearch.col.process'), field: 'process', type: 'text' },
  { title: t('processSearch.col.case'), field: 'case', type: 'text' },
  { title: t('processSearch.col.state'), field: 'state', type: 'text' },
  { title: t('processSearch.col.step'), field: 'step', type: 'text' },
  { title: t('processSearch.col.waiting'), field: 'waiting', type: 'text' },
  { title: t('processSearch.col.started'), field: 'started', type: 'date' },
  { title: t('processSearch.col.ended'), field: 'ended', type: 'date' },
  { title: t('processSearch.col.age'), field: 'age', type: 'text' },
  { title: t('processSearch.col.due'), field: 'due', type: 'date' },
  { title: t('processSearch.col.overdue'), field: 'overdue', type: 'text' },
  { title: t('processSearch.col.incident'), field: 'incident', type: 'text' },
  { title: t('processSearch.col.startedBy'), field: 'startedBy', type: 'text' },
  { title: t('processSearch.col.outcome'), field: 'outcome', type: 'text' },
])

function flat(row: SearchRow): Record<string, unknown> {
  return {
    process: row.definitionName ?? row.definitionKey,
    case: row.caseKeyValue ?? row.businessKey,
    state: t(`processSearch.rowStates.${searchRowStateNames[row.stateId]}`),
    step: row.stepName,
    waiting: instanceWaiting(row, t),
    started: row.createdDate,
    ended: row.endedDate,
    age: instanceAge(row, t),
    due: row.dueDate,
    overdue: row.overdue ? t('processSearch.yes') : t('processSearch.no'),
    incident: row.hasIncident ? t('processSearch.yes') : t('processSearch.no'),
    startedBy: row.startedUser,
    outcome: row.outcome,
  }
}

function fileName(extension: string): string {
  return `processes-${new Date().toISOString().slice(0, 10)}.${extension}`
}

function exportCsv(): void {
  saveText(toCsv(columns.value, rows.value.slice(0, exportCap).map(flat)), fileName('csv'))
}

async function exportExcel(): Promise<void> {
  saveBuffer(
    await buildWorkbook(
      columns.value,
      rows.value.slice(0, exportCap).map(flat),
      t('processSearch.sheet'),
    ),
    fileName('xlsx'),
  )
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcessInstances-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <GitBranch class="size-4" aria-hidden="true" />
      {{ t('processSearch.title') }}
      <FieldHelp :label="t('processSearch.title')" :text="t('processSearch.hint')" />
    </h1>

    <div
      v-if="me.isSuccess.value && !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="search-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('processSearch.denied') }}</span>
    </div>

    <div v-else-if="me.isPending.value" key="checking" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-48 w-full"></div>
    </div>

    <PanelCard v-else-if="allowed" key="search" :title="t('processSearch.sheet')" :level="2">
      <template #icon>
        <GitBranch class="size-4" />
      </template>
      <template #actions>
        <span class="badge badge-primary badge-sm font-mono tabular-nums">{{ total }}</span>
        <div
          class="join"
          role="group"
          :aria-label="t('processSearch.stateGroup')"
          data-testid="search-states"
        >
          <button
            v-for="state in states"
            :key="state"
            type="button"
            class="btn btn-sm join-item"
            :class="{ 'btn-active btn-primary': filters.state === state }"
            :aria-pressed="filters.state === state"
            :data-testid="`search-state-${state}`"
            @click="apply({ state })"
          >
            {{ t(`processSearch.state.${state}`) }}
            <span
              class="badge badge-sm font-mono tabular-nums"
              :data-testid="`search-count-${state}`"
              >{{ counts[state] }}</span
            >
          </button>
        </div>
        <div class="ms-auto flex flex-wrap items-center gap-2">
          <GridExportButtons :disabled="rows.length === 0" @csv="exportCsv" @excel="exportExcel" />
        </div>
      </template>

      <form
        class="flex flex-wrap items-end gap-3"
        data-testid="search-filter"
        @submit.prevent="submit"
      >
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.process') }}</span>
          <select
            class="select select-sm"
            :value="filters.definitionKey"
            data-testid="search-definition"
            @change="pick('definitionKey')($event)"
          >
            <option value="">{{ t('processSearch.processAny') }}</option>
            <option v-for="name in definitions" :key="name" :value="name">{{ name }}</option>
          </select>
        </label>

        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.step') }}</span>
          <select
            class="select select-sm"
            :value="filters.stepKey"
            data-testid="search-step"
            @change="pick('stepKey')($event)"
          >
            <option value="">{{ t('processSearch.stepAny') }}</option>
            <option v-for="name in steps" :key="name" :value="name">{{ name }}</option>
          </select>
        </label>

        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.waitingOn') }}</span>
          <select
            class="select select-sm"
            :value="draft.waitMode"
            data-testid="search-waiting"
            @change="pickWaiting"
          >
            <option value="">{{ t('processSearch.waitingAny') }}</option>
            <option value="any">{{ t('processSearch.waitingAnyone') }}</option>
            <option value="me">{{ t('processSearch.waitingMe') }}</option>
            <option value="none">{{ t('processSearch.waitingNobody') }}</option>
            <option value="role">{{ t('processSearch.waitingRole') }}</option>
            <option value="user">{{ t('processSearch.waitingPerson') }}</option>
          </select>
        </label>
        <label v-if="waitNeedsName" class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.waitingName') }}</span>
          <input
            v-model="draft.waitName"
            type="text"
            class="input input-sm"
            maxlength="100"
            data-testid="search-waiting-name"
          />
        </label>

        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.businessKey') }}</span>
          <input
            v-model="draft.businessKey"
            type="text"
            class="input input-sm"
            maxlength="100"
            data-testid="search-business-key"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.caseKey') }}</span>
          <input
            v-model="draft.caseKeyValue"
            type="text"
            class="input input-sm"
            maxlength="100"
            data-testid="search-case-key"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.startedBy') }}</span>
          <input
            v-model="draft.startedUser"
            type="text"
            class="input input-sm"
            maxlength="100"
            data-testid="search-started-by"
          />
        </label>

        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.startedFrom') }}</span>
          <input
            type="date"
            class="input input-sm"
            :value="filters.startedFrom"
            data-testid="search-started-from"
            @change="pick('startedFrom')($event)"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.startedTo') }}</span>
          <input
            type="date"
            class="input input-sm"
            :value="filters.startedTo"
            data-testid="search-started-to"
            @change="pick('startedTo')($event)"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.endedFrom') }}</span>
          <input
            type="date"
            class="input input-sm"
            :value="filters.endedFrom"
            data-testid="search-ended-from"
            @change="pick('endedFrom')($event)"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.endedTo') }}</span>
          <input
            type="date"
            class="input input-sm"
            :value="filters.endedTo"
            data-testid="search-ended-to"
            @change="pick('endedTo')($event)"
          />
        </label>

        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('processSearch.sort') }}</span>
          <select
            class="select select-sm"
            :value="filters.sort"
            data-testid="search-sort"
            @change="pickSort"
          >
            <option value="started">{{ t('processSearch.sortStarted') }}</option>
            <option value="age">{{ t('processSearch.sortAge') }}</option>
            <option value="due">{{ t('processSearch.sortDue') }}</option>
            <option value="lastChange">{{ t('processSearch.sortLastChange') }}</option>
          </select>
        </label>
        <button
          type="button"
          class="btn btn-sm"
          data-testid="search-direction"
          @click="apply({ desc: !filters.desc })"
        >
          <ArrowDownWideNarrow v-if="filters.desc" key="desc" class="size-4" aria-hidden="true" />
          <ArrowUpNarrowWide v-else key="asc" class="size-4" aria-hidden="true" />
          {{ filters.desc ? t('processSearch.descending') : t('processSearch.ascending') }}
        </button>

        <label class="flex h-8 items-center gap-2">
          <input
            type="checkbox"
            class="toggle toggle-sm"
            :checked="filters.overdue"
            data-testid="search-overdue"
            @change="toggle('overdue')($event)"
          />
          <span class="label text-xs">{{ t('processSearch.overdueOnly') }}</span>
        </label>
        <label class="flex h-8 items-center gap-2">
          <input
            type="checkbox"
            class="toggle toggle-sm"
            :checked="filters.hasIncident"
            data-testid="search-incident"
            @change="toggle('hasIncident')($event)"
          />
          <span class="label text-xs">{{ t('processSearch.incidentOnly') }}</span>
        </label>

        <div class="ms-auto flex flex-wrap items-center gap-2">
          <button type="submit" class="btn btn-sm btn-primary" data-testid="search-submit">
            <Search class="size-4" aria-hidden="true" />
            {{ t('processSearch.search') }}
          </button>
          <button
            type="button"
            class="btn btn-sm btn-ghost"
            :disabled="pristine"
            data-testid="search-clear"
            @click="clear"
          >
            <X class="size-4" aria-hidden="true" />
            {{ t('processSearch.clear') }}
          </button>
        </div>
      </form>

      <p
        v-if="result.isError.value"
        key="failed"
        role="alert"
        class="alert alert-error text-sm"
        data-testid="search-failed"
      >
        {{ t('processSearch.failed') }}
      </p>

      <div
        v-else-if="result.isPending.value"
        key="loading"
        class="skeleton h-48 w-full"
        role="status"
        :aria-label="t('crud.loading')"
      ></div>

      <p
        v-else-if="rows.length === 0"
        key="empty"
        class="text-sm text-secondary"
        data-testid="search-empty"
      >
        {{ t('processSearch.none') }}
      </p>

      <template v-if="rows.length > 0">
        <p class="text-xs text-secondary" data-testid="search-shown">
          {{ t('processSearch.shown', { shown: rows.length, total }) }}
          <span v-if="asOf !== null" data-testid="search-as-of">
            {{ t('processSearch.asOf', { when: formatWhen(asOf, locale) }) }}
          </span>
        </p>

        <div class="min-w-0" data-testid="search-table">
          <DataGrid
            auto-height
            :columns="gridColumns"
            :rows="gridRows"
            :direction="direction"
            :page-size="25"
            :pager-labels="pagerLabels"
            :empty-text="t('processSearch.none')"
            :label="t('nav.adminProcessInstances')"
            row-key="instanceId"
            @action="onAction"
          />
        </div>

        <button
          v-if="result.hasNextPage.value"
          type="button"
          class="btn btn-sm self-start"
          :disabled="result.isFetchingNextPage.value"
          data-testid="search-more"
          @click="result.fetchNextPage()"
        >
          <ChevronDown class="size-4" aria-hidden="true" />
          {{ t('processSearch.loadMore') }}
        </button>
      </template>
    </PanelCard>
  </section>
</template>
