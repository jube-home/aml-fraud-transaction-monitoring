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
import {computed, reactive, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {RouterLink, useRoute, useRouter} from 'vue-router'
import {useInfiniteQuery, useQuery} from '@tanstack/vue-query'
import {GitBranch} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import GridExportButtons from '../components/GridExportButtons.vue'
import {exportCap, saveText, toCsv} from '../cases/exportRows'
import {buildWorkbook, saveBuffer, type SheetColumn} from '../export/xlsx'
import {formatWhen, stateClass} from './instanceApi'
import {duration} from './statusApi'
import {
  filtersFromQuery,
  queryFromFilters,
  requestOf,
  searchApi,
  searchKey,
  searchPermission,
  waitingMode,
  waitingName,
  type SearchFilters,
  type SearchRow,
  type SearchSort,
  type SearchState,
} from './searchApi'

const {t, locale} = useI18n()
const route = useRoute()
const router = useRouter()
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
  {immediate: true},
)

const result = useInfiniteQuery({
  queryKey: computed(() => [...searchKey, 'list', queryFromFilters(filters.value), filters.value.state] as const),
  queryFn: ({pageParam}) => searchApi.search(requestOf(filters.value, pageParam || undefined)),
  initialPageParam: '',
  getNextPageParam: (last) => last.nextCursor ?? undefined,
  enabled: allowed,
  staleTime: 0,
  retry: false,
})

const rows = computed<SearchRow[]>(() => (result.data.value?.pages ?? []).flatMap((page) => page.rows))
const first = computed(() => result.data.value?.pages[0])
const total = computed(() => first.value?.total ?? 0)

const counts = computed(() => {
  const byState = new Map((first.value?.byState ?? []).map((facet) => [facet.name, facet.count]))
  const running = byState.get('RUNNING') ?? 0
  const completed = (byState.get('COMPLETED') ?? 0) + (byState.get('CANCELLED') ?? 0)

  return {running, completed, all: running + completed}
})

function options(facets: {name: string}[] | undefined, selected: string): string[] {
  const names = (facets ?? []).map((facet) => facet.name)

  return selected !== '' && !names.includes(selected) ? [selected, ...names] : names
}

const definitions = computed(() => options(first.value?.byDefinition, filters.value.definitionKey))
const steps = computed(() => options(first.value?.byStep, filters.value.stepKey))

const asOf = computed(() => {
  const dates = rows.value.map((row) => row.mirroredDate).filter((date): date is string => date !== null)

  return dates.length === 0 ? null : dates.reduce((a, b) => (a < b ? a : b))
})

const waitNeedsName = computed(() => draft.waitMode === 'role' || draft.waitMode === 'user')

function apply(patch: Partial<SearchFilters>): void {
  void router.replace({query: queryFromFilters({...filters.value, ...patch})})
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
    JSON.stringify(queryFromFilters({...filters.value, ...patch})) ===
    JSON.stringify(queryFromFilters(filters.value))

  if (unchanged) void result.refetch()
  else apply(patch)
}

function pickWaiting(event: Event): void {
  draft.waitMode = (event.target as HTMLSelectElement).value

  if (!waitNeedsName.value) apply({waitingOn: draft.waitMode})
}

function pick(field: 'definitionKey' | 'stepKey' | 'startedFrom' | 'startedTo' | 'endedFrom' | 'endedTo') {
  return (event: Event) =>
    apply({[field]: (event.target as HTMLInputElement | HTMLSelectElement).value} as Partial<SearchFilters>)
}

function toggle(field: 'overdue' | 'hasIncident') {
  return (event: Event) => apply({[field]: (event.target as HTMLInputElement).checked} as Partial<SearchFilters>)
}

function pickSort(event: Event): void {
  apply({sort: (event.target as HTMLSelectElement).value as SearchSort})
}

function clear(): void {
  void router.replace({query: {}})
}

const engineState = {RUNNING: 'ACTIVE', COMPLETED: 'COMPLETED', CANCELLED: 'EXTERNALLY_TERMINATED'}

const states: SearchState[] = ['running', 'completed', 'all']

const pristine = computed(() => Object.keys(queryFromFilters(filters.value)).length === 0)

function age(row: SearchRow): string {
  const end = row.endedDate === null ? Date.now() : new Date(row.endedDate).getTime()
  const {unit, value} = duration(Math.max((end - new Date(row.createdDate).getTime()) / 1000, 0))

  return t(`processStatus.durations.${unit}`, {n: value})
}

function waiting(row: SearchRow): string {
  if (row.waitingOnKind === null || row.state !== 'RUNNING') return ''

  const kind = t(`processSearch.waiting.${row.waitingOnKind}`)

  return row.waitingOnName ? `${kind}: ${row.waitingOnName}` : kind
}

const columns = computed<SheetColumn[]>(() => [
  {title: t('processSearch.col.process'), field: 'process', type: 'text'},
  {title: t('processSearch.col.case'), field: 'case', type: 'text'},
  {title: t('processSearch.col.state'), field: 'state', type: 'text'},
  {title: t('processSearch.col.step'), field: 'step', type: 'text'},
  {title: t('processSearch.col.waiting'), field: 'waiting', type: 'text'},
  {title: t('processSearch.col.started'), field: 'started', type: 'date'},
  {title: t('processSearch.col.ended'), field: 'ended', type: 'date'},
  {title: t('processSearch.col.age'), field: 'age', type: 'text'},
  {title: t('processSearch.col.due'), field: 'due', type: 'date'},
  {title: t('processSearch.col.overdue'), field: 'overdue', type: 'text'},
  {title: t('processSearch.col.incident'), field: 'incident', type: 'text'},
  {title: t('processSearch.col.startedBy'), field: 'startedBy', type: 'text'},
  {title: t('processSearch.col.outcome'), field: 'outcome', type: 'text'},
])

function flat(row: SearchRow): Record<string, unknown> {
  return {
    process: row.definitionName ?? row.definitionKey,
    case: row.caseKeyValue ?? row.businessKey,
    state: t(`processSearch.rowStates.${row.state}`),
    step: row.stepName,
    waiting: waiting(row),
    started: row.createdDate,
    ended: row.endedDate,
    age: age(row),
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
    await buildWorkbook(columns.value, rows.value.slice(0, exportCap).map(flat), t('processSearch.sheet')),
    fileName('xlsx'),
  )
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcessInstances-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <GitBranch class="size-4" aria-hidden="true"/>
      {{ t('processSearch.title') }}
      <FieldHelp :label="t('processSearch.title')" :text="t('processSearch.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="search-denied">
      {{ t('processSearch.denied') }}
    </p>

    <template v-else-if="allowed">
      <div class="flex flex-wrap items-center gap-3">
        <div class="join" role="group" :aria-label="t('processSearch.stateGroup')" data-testid="search-states">
          <button v-for="state in states" :key="state" type="button" class="btn btn-sm join-item"
                  :class="{'btn-active btn-primary': filters.state === state}"
                  :aria-pressed="filters.state === state" :data-testid="`search-state-${state}`"
                  @click="apply({state})">
            {{ t(`processSearch.state.${state}`) }}
            <span class="badge badge-sm" :data-testid="`search-count-${state}`">{{ counts[state] }}</span>
          </button>
        </div>

        <label class="flex items-center gap-2">
          <span class="text-xs">{{ t('processSearch.sort') }}</span>
          <select class="select select-sm" :value="filters.sort" data-testid="search-sort" @change="pickSort">
            <option value="started">{{ t('processSearch.sortStarted') }}</option>
            <option value="age">{{ t('processSearch.sortAge') }}</option>
            <option value="due">{{ t('processSearch.sortDue') }}</option>
            <option value="lastChange">{{ t('processSearch.sortLastChange') }}</option>
          </select>
        </label>
        <button type="button" class="btn btn-sm" data-testid="search-direction"
                @click="apply({desc: !filters.desc})">
          {{ filters.desc ? t('processSearch.descending') : t('processSearch.ascending') }}
        </button>

        <GridExportButtons :disabled="rows.length === 0" @csv="exportCsv" @excel="exportExcel"/>
      </div>

      <form class="flex flex-wrap items-end gap-3" data-testid="search-filter" @submit.prevent="submit">
        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.process') }}</span>
          <select class="select select-sm" :value="filters.definitionKey" data-testid="search-definition"
                  @change="pick('definitionKey')($event)">
            <option value="">{{ t('processSearch.processAny') }}</option>
            <option v-for="name in definitions" :key="name" :value="name">{{ name }}</option>
          </select>
        </label>

        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.step') }}</span>
          <select class="select select-sm" :value="filters.stepKey" data-testid="search-step"
                  @change="pick('stepKey')($event)">
            <option value="">{{ t('processSearch.stepAny') }}</option>
            <option v-for="name in steps" :key="name" :value="name">{{ name }}</option>
          </select>
        </label>

        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.waitingOn') }}</span>
          <select class="select select-sm" :value="draft.waitMode" data-testid="search-waiting"
                  @change="pickWaiting">
            <option value="">{{ t('processSearch.waitingAny') }}</option>
            <option value="any">{{ t('processSearch.waitingAnyone') }}</option>
            <option value="me">{{ t('processSearch.waitingMe') }}</option>
            <option value="none">{{ t('processSearch.waitingNobody') }}</option>
            <option value="role">{{ t('processSearch.waitingRole') }}</option>
            <option value="user">{{ t('processSearch.waitingPerson') }}</option>
          </select>
        </label>
        <input v-if="waitNeedsName" v-model="draft.waitName" type="text" class="input input-sm" maxlength="100"
               :aria-label="t('processSearch.waitingName')" :placeholder="t('processSearch.waitingName')"
               data-testid="search-waiting-name"/>

        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.businessKey') }}</span>
          <input v-model="draft.businessKey" type="text" class="input input-sm" maxlength="100"
                 data-testid="search-business-key"/>
        </label>
        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.caseKey') }}</span>
          <input v-model="draft.caseKeyValue" type="text" class="input input-sm" maxlength="100"
                 data-testid="search-case-key"/>
        </label>
        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.startedBy') }}</span>
          <input v-model="draft.startedUser" type="text" class="input input-sm" maxlength="100"
                 data-testid="search-started-by"/>
        </label>

        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.startedFrom') }}</span>
          <input type="date" class="input input-sm" :value="filters.startedFrom" data-testid="search-started-from"
                 @change="pick('startedFrom')($event)"/>
        </label>
        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.startedTo') }}</span>
          <input type="date" class="input input-sm" :value="filters.startedTo" data-testid="search-started-to"
                 @change="pick('startedTo')($event)"/>
        </label>
        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.endedFrom') }}</span>
          <input type="date" class="input input-sm" :value="filters.endedFrom" data-testid="search-ended-from"
                 @change="pick('endedFrom')($event)"/>
        </label>
        <label class="flex flex-col gap-1">
          <span class="text-xs">{{ t('processSearch.endedTo') }}</span>
          <input type="date" class="input input-sm" :value="filters.endedTo" data-testid="search-ended-to"
                 @change="pick('endedTo')($event)"/>
        </label>

        <label class="flex items-center gap-2">
          <input type="checkbox" class="toggle toggle-sm" :checked="filters.overdue" data-testid="search-overdue"
                 @change="toggle('overdue')($event)"/>
          <span class="text-xs">{{ t('processSearch.overdueOnly') }}</span>
        </label>
        <label class="flex items-center gap-2">
          <input type="checkbox" class="toggle toggle-sm" :checked="filters.hasIncident"
                 data-testid="search-incident" @change="toggle('hasIncident')($event)"/>
          <span class="text-xs">{{ t('processSearch.incidentOnly') }}</span>
        </label>

        <button type="submit" class="btn btn-sm btn-primary" data-testid="search-submit">
          {{ t('processSearch.search') }}
        </button>
        <button type="button" class="btn btn-sm" :disabled="pristine" data-testid="search-clear" @click="clear">
          {{ t('processSearch.clear') }}
        </button>
      </form>

      <p v-if="result.isError.value" role="alert" class="alert alert-error text-sm" data-testid="search-failed">
        {{ t('processSearch.failed') }}
      </p>

      <p v-else-if="rows.length === 0 && !result.isPending.value" class="text-base-content/70 text-sm"
         data-testid="search-empty">
        {{ t('processSearch.none') }}
      </p>

      <template v-if="rows.length > 0">
        <p class="text-base-content/70 text-xs" data-testid="search-shown">
          {{ t('processSearch.shown', {shown: rows.length, total}) }}
          <span v-if="asOf !== null" data-testid="search-as-of">
            {{ t('processSearch.asOf', {when: formatWhen(asOf, locale)}) }}
          </span>
        </p>

        <div class="min-w-0 overflow-auto">
          <table class="table table-sm" data-testid="search-table">
            <thead class="text-base-content">
            <tr>
              <th>{{ t('processSearch.col.process') }}</th>
              <th>{{ t('processSearch.col.case') }}</th>
              <th>{{ t('processSearch.col.state') }}</th>
              <th>{{ t('processSearch.col.step') }}</th>
              <th>{{ t('processSearch.col.waiting') }}</th>
              <th>{{ t('processSearch.col.age') }}</th>
              <th>{{ t('processSearch.col.due') }}</th>
              <th>{{ t('processSearch.col.startedBy') }}</th>
              <th>{{ t('processSearch.col.outcome') }}</th>
              <th><span class="sr-only">{{ t('processSearch.open') }}</span></th>
            </tr>
            </thead>
            <tbody>
            <tr v-for="row in rows" :key="row.instanceId">
              <td>{{ row.definitionName ?? row.definitionKey }}</td>
              <td>
                <RouterLink v-if="row.caseId !== null" class="link" :to="{name: 'caseDetail', params: {caseId: row.caseId}}"
                            :data-testid="`search-case-${row.instanceId}`">
                  {{ row.caseKeyValue ?? row.businessKey }}
                </RouterLink>
                <span v-else>{{ row.businessKey }}</span>
              </td>
              <td>
                <span class="badge badge-sm" :class="stateClass(engineState[row.state])">
                  {{ t(`processSearch.rowStates.${row.state}`) }}
                </span>
                <span v-if="row.hasIncident" class="badge badge-sm badge-error ms-1"
                      :data-testid="`search-incident-${row.instanceId}`">{{ t('processSearch.incident') }}</span>
              </td>
              <td>{{ row.state === 'RUNNING' ? row.stepName : '' }}</td>
              <td>{{ waiting(row) }}</td>
              <td>{{ age(row) }}</td>
              <td>
                {{ row.state === 'RUNNING' ? formatWhen(row.dueDate, locale) : '' }}
                <span v-if="row.overdue && row.state === 'RUNNING'" class="badge badge-sm badge-error"
                      :data-testid="`search-overdue-${row.instanceId}`">{{ t('processSearch.overdue') }}</span>
              </td>
              <td>{{ row.startedUser }}</td>
              <td>{{ row.state === 'RUNNING' ? '' : row.outcome }}</td>
              <td>
                <RouterLink class="btn btn-xs" :to="{name: 'adminProcessInstance', params: {id: row.instanceId}}"
                            :data-testid="`instance-open-${row.instanceId}`">
                  {{ t('processSearch.open') }}
                </RouterLink>
              </td>
            </tr>
            </tbody>
          </table>
        </div>

        <button v-if="result.hasNextPage.value" type="button" class="btn btn-sm self-start"
                :disabled="result.isFetchingNextPage.value" data-testid="search-more"
                @click="result.fetchNextPage()">
          {{ t('processSearch.loadMore') }}
        </button>
      </template>
    </template>
  </section>
</template>
