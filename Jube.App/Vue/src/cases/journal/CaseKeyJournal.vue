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
import EntityRatingBadge from '../../entityRisk/EntityRatingBadge.vue'
import { computed, nextTick, onBeforeUnmount, onMounted, ref, useTemplateRef, watch } from 'vue'
import { sameLane, type LaneOperator } from './lanes'
import type { Lane } from './state'
import { useI18n } from 'vue-i18n'
import { Undo2 } from 'lucide-vue-next'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { useRoute, useRouter } from 'vue-router'
import DataGrid from '../../components/DataGrid.vue'
import type { GridActionEvent, GridExpandEvent, GridRowPaint } from '../../components/dataGridTypes'
import { useFormat } from '../../composables/useFormat'
import { useGridExpandLabels } from '../../composables/useGridExpandLabels'
import { usePagerLabels } from '../../composables/usePagerLabels'
import { useToasts } from '../../stores/toasts'
import { journalApi, type JournalQuery } from './api'
import CaseActionLauncher from '../detail/CaseActionLauncher.vue'
import { caseSubtitle } from '../detail/caseSubtitle'
import { refusalText } from '../detail/refusalText'
import { injectCaseActionsWhenProvided } from '../detail/useCaseActions'
import { journalHost, resetJournalHost } from './journalHost'
import { buildColumns, buildRows, type GridRow } from './columns'
import {
  apply,
  emptyLayout,
  movable,
  moved,
  parseLayout,
  resized,
  serialiseLayout,
  shown,
  visibleFields,
  withLens,
  type ColumnEntry,
  type JournalLayout,
} from './layout'
import JournalColumns from './JournalColumns.vue'
import { serialiseFilter } from './filter'
import ActivationCards from './ActivationCards.vue'
import JournalCharts from './JournalCharts.vue'
import JournalControls from './JournalControls.vue'
import JournalMap from './JournalMap.vue'
import JournalMapOptions from './JournalMapOptions.vue'
import JournalPeers from './JournalPeers.vue'
import JournalTagAllDialog from './JournalTagAllDialog.vue'
import JournalTagDialog from './JournalTagDialog.vue'
import JournalViewsDialog from './JournalViewsDialog.vue'
import JournalWindow from './JournalWindow.vue'
import JournalScope from './JournalScope.vue'
import JournalStrip from './JournalStrip.vue'
import JournalTagBar from './JournalTagBar.vue'
import JournalTagJob from './JournalTagJob.vue'
import {
  maximumLanes,
  mergeJournalState,
  parseJournalState,
  windowFrom,
  type JournalDrawer,
  type JournalState,
} from './state'
import { isActive, pollDelay } from './jobs'
import { guidOf, keepSelected, presentTags, toggled } from './tags'
import TransactionPeek from './TransactionPeek.vue'
import type { JournalRow, NotableRow, TagJob, TagSet } from './types'
import { queryKeys } from '../../api/queryKeys'

const props = defineProps<{
  workflow: string
  caseKey: string
  caseKeyValue: string
  caseId: number
  ownActivations?: string[]
}>()

const mapView = useTemplateRef<{ fit: () => void }>('mapView')
const mapFocus = ref<string | null>(null)
const mapSelected = ref<string | null>(null)

const { t } = useI18n()
const { number, dateTime, fixed } = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()
const toasts = useToasts()
const queryClient = useQueryClient()
const route = useRoute()
const router = useRouter()

const grid = ref<{
  downloadCsv: (name: string) => void
  downloadXlsx: (name: string, sheet?: string) => Promise<void>
} | null>(null)

const state = computed(() => parseJournalState(route.query))
const now = ref(new Date())

const key = computed(() => state.value.pivot?.key ?? props.caseKey)
const value = computed(() => state.value.pivot?.value ?? props.caseKeyValue)

const query = computed<JournalQuery>(() => ({
  caseWorkflowGuid: props.workflow,
  key: key.value,
  value: value.value,
  from: windowFrom(state.value.days, now.value),
  activationsOnly: state.value.activationsOnly,
}))

const filterText = computed(() => serialiseFilter(state.value.filter))

const activationRequest = computed<JournalQuery>(() => ({
  ...query.value,
  limit: 1000,
  caseId: props.caseId,
  merge: state.value.merge,
  pinnedOnly: state.value.pinnedOnly,
  filter: filterText.value,
}))

function notableOf(id: number): NotableRow | null {
  return analytics.data.value?.notable?.rows.find((row) => row.id === id) ?? null
}

const rows = useQuery({
  queryKey: computed(
    () =>
      [
        'service',
        'Case',
        'keyjournal',
        'rows',
        props.workflow,
        key.value,
        value.value,
        state.value.lens,
        state.value.days,
        state.value.activationsOnly,
        JSON.stringify(state.value.merge),
        state.value.pinnedOnly,
        filterText.value,
        props.caseId,
        state.value.archiveIds.join(','),
      ] as const,
  ),
  queryFn: () =>
    journalApi.rows({
      ...query.value,
      lens: state.value.lens,
      limit: 1000,
      caseId: props.caseId,
      merge: state.value.merge,
      pinnedOnly: state.value.pinnedOnly,
      filter: filterText.value,
      archiveIds: state.value.archiveIds.length > 0 ? state.value.archiveIds.join(',') : undefined,
    }),
  placeholderData: keepPreviousData,
  staleTime: 30_000,
  retry: false,
})

const analytics = useQuery({
  queryKey: computed(
    () =>
      [
        'service',
        'Case',
        'keyjournal',
        'analytics',
        props.workflow,
        key.value,
        value.value,
        state.value.days,
        state.value.activationsOnly,
      ] as const,
  ),
  queryFn: () =>
    journalApi.analytics({ ...query.value, sections: 'summary,notable,novelty,peers' }),
  placeholderData: keepPreviousData,
  staleTime: 60_000,
  retry: false,
})

const actions = injectCaseActionsWhenProvided()
const panel = computed(() => actions?.panel.value ?? null)
const tagsOpen = computed(() => panel.value === 'journalTags')
const tagAllOpen = computed(() => panel.value === 'journalTagAll')
const viewsOpen = computed(() => panel.value === 'journalViews')
const subtitle = computed(() => caseSubtitle(props.caseId, props.caseKey, props.caseKeyValue))
const tagProblem = ref('')

function closePanel(): void {
  if (actions !== undefined) actions.panel.value = null
}

watch(panel, () => {
  tagProblem.value = ''
})

const selected = ref<Set<string>>(new Set())
const bulk = ref(0)
const undo = ref<{ text: string; sets: TagSet[] } | null>(null)

const tagOptions = useQuery({
  queryKey: computed(() => ['service', 'Case', 'keyjournal', 'tags', props.workflow] as const),
  queryFn: () => journalApi.tagOptions(props.workflow),
  staleTime: 60_000,
  retry: false,
})

const records = computed(() => rows.data.value?.rows ?? [])
const pinCount = computed(() => records.value.filter((row) => row.Pinned === true).length)
const primary = computed(() => ({ key: key.value, value: value.value }))
const lanes = computed(() => [primary.value, ...state.value.merge])
const present = computed(() => presentTags(records.value, selected.value))

watch(records, (next) => {
  selected.value = keepSelected(selected.value, next)
})

function toggle(guid: string, on: boolean): void {
  selected.value = toggled(selected.value, guid, on)
}

function selectAll(): void {
  selected.value = new Set(everyRow.value.map(guidOf))
  bulk.value += 1
}

function clearSelection(): void {
  selected.value = new Set()
  bulk.value += 1
}

function refresh(): void {
  void queryClient.invalidateQueries({
    queryKey: [...queryKeys.service('Case'), 'keyjournal', 'rows'],
  })
}

const tagging = useMutation({
  mutationFn: (change: { add: string[]; remove: string[] }) =>
    journalApi.tag(props.workflow, [...selected.value], change.add, change.remove),
  onSuccess: (result) => {
    const done = t('journal.tags.done', { n: number(result.current.length) })

    const notes = [
      result.skipped > 0 ? t('journal.tags.skipped', { n: number(result.skipped) }) : '',
      result.locked > 0 ? t('journal.tags.locked', { n: number(result.locked) }) : '',
    ].filter((note) => note !== '')

    undo.value = { text: [done, ...notes].join(' '), sets: result.previous }
    closePanel()
    refresh()
  },
  onError: (error) => {
    tagProblem.value = refusalText(error, t('caseDetail.decide.refused'))
  },
})

const pinning = useMutation({
  mutationFn: (change: { guid: string; pinned: boolean }) =>
    journalApi.setPins(props.caseId, [change.guid], change.pinned),
  onSuccess: refresh,
  onError: (error) => toasts.apiError(error),
})

const allOpen = tagAllOpen
const jobGuid = ref<string | null>(null)

function tagJobView(): JournalQuery {
  return {
    ...query.value,
    merge: state.value.merge,
    filter: filterText.value,
  }
}

const preview = useQuery({
  queryKey: computed(
    () =>
      [
        'service',
        'Case',
        'keyjournal',
        'tagjobpreview',
        props.workflow,
        key.value,
        value.value,
        state.value.days,
        state.value.activationsOnly,
        JSON.stringify(state.value.merge),
        filterText.value,
      ] as const,
  ),
  queryFn: () => journalApi.tagJobPreview(tagJobView()),
  enabled: allOpen,
  staleTime: 0,
  gcTime: 0,
  retry: false,
})

const jobs = useQuery({
  queryKey: computed(() => ['service', 'Case', 'keyjournal', 'tagjobs', props.workflow] as const),
  queryFn: () => journalApi.tagJobs(props.workflow),
  staleTime: 30_000,
  retry: false,
})

watch(
  () => jobs.data.value,
  (list) => {
    if (jobGuid.value !== null) return

    const running = list?.find((item) => isActive(item))

    if (running) jobGuid.value = running.guid
  },
)

const job = useQuery({
  queryKey: computed(() => ['service', 'Case', 'keyjournal', 'tagjob', jobGuid.value] as const),
  queryFn: () => journalApi.tagJob(jobGuid.value!),
  enabled: computed(() => jobGuid.value !== null),
  refetchInterval: (query) => pollDelay(query.state.data),
  retry: false,
})

watch(
  () => job.data.value?.stateId,
  (now, before) => {
    if (before && now && isActive({ stateId: before }) && !isActive({ stateId: now })) refresh()
  },
)

function follow(next: TagJob): void {
  queryClient.setQueryData(['service', 'Case', 'keyjournal', 'tagjob', next.guid], next)
  jobGuid.value = next.guid
  void queryClient.invalidateQueries({
    queryKey: [...queryKeys.service('Case'), 'keyjournal', 'tagjobs'],
  })
}

const submitting = useMutation({
  mutationFn: (change: { add: string[]; remove: string[] }) =>
    journalApi.tagJobSubmit(tagJobView(), change.add, change.remove),
  onSuccess: (next) => {
    follow(next)
    closePanel()
  },
  onError: (error) => {
    tagProblem.value = refusalText(error, t('caseDetail.decide.refused'))
  },
})

const stopping = useMutation({
  mutationFn: (guid: string) => journalApi.tagJobCancel(guid),
  onSuccess: () => void job.refetch(),
  onError: (error) => toasts.apiError(error),
})

const reversing = useMutation({
  mutationFn: (guid: string) => journalApi.tagJobUndo(guid),
  onSuccess: follow,
  onError: (error) => toasts.apiError(error),
})

const jobBusy = computed(
  () => submitting.isPending.value || stopping.isPending.value || reversing.isPending.value,
)

const taggable = computed(
  () =>
    records.value.length > 0 &&
    !state.value.pinnedOnly &&
    !jobBusy.value &&
    !(job.data.value ? isActive(job.data.value) : false),
)

watch(
  () => selected.value.size,
  (size) => {
    journalHost.selected = size
  },
  { immediate: true },
)

watch(
  [() => !rows.isPending.value, taggable],
  ([loaded, ready]) => {
    journalHost.taggable = ready
    journalHost.loaded = loaded
  },
  { immediate: true },
)

const restoring = useMutation({
  mutationFn: (sets: TagSet[]) => journalApi.restore(props.workflow, sets),
  onSuccess: () => {
    undo.value = null
    toasts.success(t('journal.tags.undone'))
    refresh()
  },
  onError: (error) => toasts.apiError(error),
})

const defaultColumns = computed(() =>
  buildColumns(
    rows.data.value?.columns ?? [],
    {
      t: (name, values) => t(name, values ?? {}),
      number,
      dateTime,
      fixed,
      selection: { has: (guid) => selected.value.has(guid), toggle },
      pin: { toggle: (guid, pinned) => pinning.mutate({ guid, pinned }) },
      merged: state.value.merge.length > 0,
      mappable: rows.data.value?.meta.location != null,
      formatted: everyRow.value.some((row) => row.__paint !== null),
    },
    analytics.data.value?.novelty?.fields ?? null,
  ),
)

const savedLayout = useQuery({
  queryKey: computed(() => ['service', 'Case', 'keyjournal', 'layout', props.workflow] as const),
  queryFn: () => journalApi.layout(props.workflow),
  staleTime: Infinity,
  retry: false,
})

const layout = ref<JournalLayout>(emptyLayout())
let layoutTouched = false
let saveTimer: ReturnType<typeof setTimeout> | undefined
let unsaved = false

watch(
  () => savedLayout.data.value,
  (saved) => {
    if (saved !== undefined && !layoutTouched) layout.value = parseLayout(saved?.json)
  },
  { immediate: true },
)

const savingLayout = useMutation({
  mutationFn: (json: string) => journalApi.saveLayout(props.workflow, json),
  onError: (error) => toasts.apiError(error),
})

const lensEntries = computed(() => layout.value.lenses[state.value.lens])

const columns = computed(() => apply(defaultColumns.value, lensEntries.value))

const choices = computed(() => {
  const on = new Set(visibleFields(defaultColumns.value, lensEntries.value))

  return movable(defaultColumns.value).map((column) => ({
    field: column.field,
    title: column.title,
    on: on.has(column.field),
  }))
})

function changeLayout(entries: ColumnEntry[] | undefined): void {
  layoutTouched = true
  layout.value = withLens(layout.value, state.value.lens, entries)
  unsaved = true
  clearTimeout(saveTimer)
  saveTimer = setTimeout(() => {
    unsaved = false
    savingLayout.mutate(serialiseLayout(layout.value))
  }, 600)
}

function columnMoved(order: string[]): void {
  changeLayout(moved(defaultColumns.value, lensEntries.value, order))
}

function columnResized(event: { field: string; width: number }): void {
  changeLayout(resized(defaultColumns.value, lensEntries.value, event.field, event.width))
}

function columnShown(field: string, on: boolean): void {
  changeLayout(shown(defaultColumns.value, lensEntries.value, field, on))
}

onMounted(() => {
  journalHost.live = true
})

onBeforeUnmount(() => {
  resetJournalHost()
  if (unsaved) {
    clearTimeout(saveTimer)
    savingLayout.mutate(serialiseLayout(layout.value))
  }
})

const everyRow = computed(() =>
  buildRows(
    rows.data.value?.rows ?? [],
    analytics.data.value?.notable?.rows ?? [],
    analytics.data.value?.novelty?.rows ?? null,
    (name, values) => t(name, values ?? {}),
  ).map((row) => ({ ...row, __bulk: bulk.value })),
)

function paintOf(id: number): GridRow['__paint'] {
  return everyRow.value.find((row) => row.Id === id)?.__paint ?? null
}

const marked = computed(() => {
  const open = everyRow.value.find((row) => row.Id === state.value.transaction)

  return {
    field: 'EntityAnalysisModelInstanceEntryGuid',
    values: [open ? guidOf(open) : undefined, mapSelected.value].filter(
      (value): value is string => typeof value === 'string' && value !== '',
    ),
  }
})

function rowPaint(row: object): GridRowPaint | null {
  const paint = (row as GridRow).__paint

  return paint ? { ...paint.row, title: paint.reasons.join('. ') } : null
}

function change(next: JournalState): void {
  void router.replace({ query: mergeJournalState(route.query, next) })
}

const transactions = useTemplateRef<HTMLElement>('transactions')
const elsewhereBlock = useTemplateRef<HTMLElement>('elsewhereBlock')
const expandedIds = ref(new Set<number>())
const initiallyExpanded = state.value.transaction === null ? [] : [state.value.transaction]
let revealing: number | null = null

const elsewhere = computed(() => {
  const id = state.value.transaction

  if (id === null || rows.isPending.value) return null

  return expandedIds.value.has(id) && everyRow.value.some((row) => row.Id === id) ? null : id
})

function rowElement(id: number): HTMLElement | null {
  return transactions.value?.querySelector<HTMLElement>(`[data-testid="journal-row-${id}"]`) ?? null
}

function expanderOf(id: number): HTMLElement | null {
  return rowElement(id)?.querySelector<HTMLElement>('[data-testid="grid-expand"]') ?? null
}

function expanding(event: GridExpandEvent): void {
  const id = (event.row as JournalRow).Id
  const was = expandedIds.value.has(id)
  const next = new Set(expandedIds.value)

  if (event.host) next.add(id)
  else next.delete(id)

  expandedIds.value = next

  if (revealing === id) return

  if (event.host && !was && state.value.transaction !== id)
    change({ ...state.value, transaction: id, drawer: null })

  if (!event.host && was && state.value.transaction === id)
    change({ ...state.value, transaction: null, drawer: null })
}

function reveal(id: number): HTMLElement | null {
  const row = rowElement(id)

  if (row && !expandedIds.value.has(id)) {
    revealing = id
    expanderOf(id)?.click()
    revealing = null
  }

  return row
}

async function open(id: number, drawer: JournalDrawer | null = null): Promise<void> {
  const row = reveal(id)

  await router.replace({
    query: mergeJournalState(route.query, { ...state.value, transaction: id, drawer }),
  })
  await nextTick()

  const target = row && expandedIds.value.has(id) ? row : elsewhereBlock.value

  target?.scrollIntoView?.({ block: 'nearest' })
}

function close(id: number): void {
  const expander = expandedIds.value.has(id) ? expanderOf(id) : null

  if (expander) expander.click()
  else change({ ...state.value, transaction: null, drawer: null })
}

function choose(id: number, drawer: JournalDrawer | null): void {
  change({ ...state.value, transaction: id, drawer })
}

function tabOf(id: number): JournalDrawer | null {
  return state.value.transaction === id ? state.value.drawer : null
}

function rowTestId(row: object): string {
  return `journal-row-${(row as JournalRow).Id}`
}

function addLane(laneKey: string, laneValue: string, op: LaneOperator = 'eq', to?: string): void {
  const lane: Lane =
    op === 'eq' ? { key: laneKey, value: laneValue } : { key: laneKey, value: laneValue, op, to }
  const exists = lanes.value.some((existing) => sameLane(existing, lane))

  if (exists || state.value.merge.length >= maximumLanes) return

  change({ ...state.value, merge: [...state.value.merge, lane] })
}

const mapBlock = useTemplateRef<HTMLElement>('mapBlock')

async function showOnMap(guid: string): Promise<void> {
  mapFocus.value = null
  await nextTick()
  mapFocus.value = guid
  mapBlock.value?.scrollIntoView?.({ block: 'start' })
}

function pivot(pivotKey: string, pivotValue: string): void {
  change({ ...state.value, pivot: { key: pivotKey, value: pivotValue }, transaction: null })
}

function act(event: GridActionEvent): void {
  if (event.id === 'open') void open((event.row as JournalRow).Id)

  if (event.id === 'map') void showOnMap(guidOf(event.row as JournalRow))
}

function exportName(extension: string): string {
  return `journal-${value.value}.${extension}`
}

function csv(): void {
  grid.value?.downloadCsv(exportName('csv'))
}

function excel(): void {
  void grid.value?.downloadXlsx(exportName('xlsx'), t('journal.sheet'))
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="case-journal">
    <EntityRatingBadge :key-name="key" :key-value="value" history />
    <div
      v-if="state.pivot"
      key="pivot"
      class="alert alert-soft flex flex-wrap items-center gap-3"
      role="status"
      data-testid="journal-pivot"
    >
      <span class="text-sm">
        {{ t('journal.pivot.showing', { key: state.pivot.key, value: state.pivot.value }) }}
      </span>
      <button
        type="button"
        class="btn btn-sm"
        data-testid="journal-pivot-back"
        @click="change({ ...state, pivot: null, transaction: null })"
      >
        <Undo2 class="size-4" aria-hidden="true" />
        {{ t('journal.pivot.back', { key: caseKey }) }}
      </button>
    </div>

    <div
      v-if="state.archiveIds.length > 0"
      key="archive"
      class="alert alert-soft flex flex-wrap items-center gap-3"
      role="status"
      data-testid="journal-archive-filter"
    >
      <span class="text-sm">
        {{ t('journal.archiveFilter.showing', { count: state.archiveIds.length }) }}
      </span>
      <button
        type="button"
        class="btn btn-sm"
        data-testid="journal-archive-filter-clear"
        @click="change({ ...state, archiveIds: [] })"
      >
        <Undo2 class="size-4" aria-hidden="true" />
        {{ t('journal.archiveFilter.clear') }}
      </button>
    </div>

    <div
      v-if="rows.data.value?.meta.keyNotIndexed"
      key="not-indexed"
      class="alert alert-warning alert-soft text-sm"
      role="status"
      data-testid="journal-key-not-indexed"
    >
      {{
        t('journal.keyNotIndexed', {
          key: rows.data.value.meta.key,
          limit: rows.data.value.meta.limit,
        })
      }}
    </div>

    <JournalWindow :state="state" @change="change" />

    <JournalStrip
      :analytics="analytics.data.value ?? null"
      :failed="analytics.isError.value"
      @open="open($event)"
    />

    <JournalPeers
      v-if="analytics.data.value?.peers"
      key="peers"
      :peers="analytics.data.value.peers"
      :fields="analytics.data.value.fields"
    />

    <JournalCharts
      v-if="analytics.data.value && analytics.data.value.meta.rowCount > 0"
      key="charts"
      :query="query"
      :fields="analytics.data.value.fields"
    />

    <section
      class="flex min-w-0 flex-col gap-4 rounded-box border border-base-300 bg-base-100 p-3"
      data-testid="journal-card"
    >
      <JournalScope
        :state="state"
        :workflow="workflow"
        :primary="primary"
        :keys="rows.data.value?.meta.drillKeys ?? []"
        :shown="rows.data.value?.meta.rowCount ?? 0"
        :total="rows.data.value?.meta.total ?? 0"
        @change="change"
      >
        <CaseActionLauncher action="journalViews" density="button" place="journal" />
      </JournalScope>

      <section
        ref="transactions"
        class="flex min-w-0 flex-col gap-3"
        aria-labelledby="journal-transactions"
      >
        <h3 id="journal-transactions" class="text-sm heading-title">
          {{ t('journal.section.transactions') }}
        </h3>

        <JournalControls
          :state="state"
          :lenses="rows.data.value?.lenses ?? []"
          :pin-count="pinCount"
          :empty="everyRow.length === 0"
          :formatted="everyRow.some((row) => row.__paint !== null)"
          @change="change"
          @csv="csv"
          @excel="excel"
        >
          <JournalColumns
            :choices="choices"
            :customised="lensEntries !== undefined"
            @toggle="columnShown"
            @reset="changeLayout(undefined)"
          />
          <template #tags>
            <JournalTagBar
              :count="selected.size"
              :total="everyRow.length"
              :busy="tagging.isPending.value || restoring.isPending.value"
              :undo-text="undo?.text ?? null"
              @select-all="selectAll"
              @clear="clearSelection"
              @undo="undo && restoring.mutate(undo.sets)"
              @dismiss="undo = null"
            />
          </template>
        </JournalControls>

        <JournalTagJob
          v-if="job.data.value"
          key="job"
          :job="job.data.value"
          :busy="jobBusy"
          @cancel="stopping.mutate(job.data.value.guid)"
          @undo="reversing.mutate(job.data.value.guid)"
          @dismiss="jobGuid = null"
        />

        <ActivationCards
          :workflow="workflow"
          :request="activationRequest"
          :own-names="ownActivations ?? []"
          :own-only="state.ownOnly"
          @anchor="open($event)"
          @details="open($event, 'activations')"
          @facts="open($event, 'models')"
          @own="change({ ...state, ownOnly: $event })"
        />

        <div v-if="elsewhere !== null" key="elsewhere" ref="elsewhereBlock" class="min-w-0">
          <TransactionPeek
            :key="elsewhere"
            :workflow="workflow"
            :id="elsewhere"
            :case-id="caseId"
            :lanes="lanes"
            :can-add-lane="state.merge.length < maximumLanes"
            :paint="paintOf(elsewhere)"
            :can-show-on-map="rows.data.value?.meta.location != null"
            :notable="notableOf(elsewhere)"
            :tab="state.drawer"
            active
            @show-on-map="showOnMap"
            @close="close(elsewhere)"
            @pivot="pivot"
            @merge="addLane"
            @open="open($event)"
            @tab="choose(elsewhere, $event)"
          />
        </div>

        <div v-if="rows.isPending.value" key="loading" class="skeleton h-40 w-full" role="status">
          <span class="sr-only">{{ t('cases.loading') }}</span>
        </div>
        <div v-else-if="rows.isError.value" key="failed" role="alert" class="alert alert-error">
          <span>{{ t('journal.failed') }}</span>
          <button type="button" class="btn btn-sm" @click="rows.refetch()">
            {{ t('chart.retry') }}
          </button>
        </div>
        <DataGrid
          v-else
          key="grid"
          ref="grid"
          :columns="columns"
          :rows="everyRow"
          :empty-text="t('journal.empty')"
          :label="t('journal.label')"
          :page-size="100"
          :pager-labels="pagerLabels"
          row-key="Id"
          movable
          :row-paint="rowPaint"
          :row-test-id="rowTestId"
          :mark="marked"
          :expand-labels="expandLabels"
          :expanded-keys="initiallyExpanded"
          @expand="expanding"
          @action="act"
          @column-moved="columnMoved"
          @column-resized="columnResized"
        >
          <template #summary="{ id }">
            <TransactionPeek
              :workflow="workflow"
              :id="Number(id)"
              :case-id="caseId"
              :lanes="lanes"
              :can-add-lane="state.merge.length < maximumLanes"
              :paint="paintOf(Number(id))"
              :can-show-on-map="rows.data.value?.meta.location != null"
              :notable="notableOf(Number(id))"
              :tab="tabOf(Number(id))"
              :active="state.transaction === Number(id)"
              @show-on-map="showOnMap"
              @close="close(Number(id))"
              @pivot="pivot"
              @merge="addLane"
              @open="open($event)"
              @tab="choose(Number(id), $event)"
            />
          </template>
        </DataGrid>
      </section>

      <section
        v-if="rows.data.value?.meta.location"
        key="mapblock"
        ref="mapBlock"
        class="flex min-w-0 flex-col gap-3"
        data-testid="journal-map-block"
      >
        <h3 id="journal-map-heading" class="text-sm heading-title">
          {{ t('journal.section.map') }}
        </h3>

        <JournalMapOptions :state="state" @change="change" @fit="mapView?.fit()" />

        <JournalMap
          ref="mapView"
          :workflow="workflow"
          :case-id="caseId"
          :primary="primary"
          :state="state"
          :location="rows.data.value.meta.location"
          :focus="mapFocus"
          @select="mapSelected = $event"
          @open-transaction="open($event)"
        />
      </section>
    </section>

    <JournalTagDialog
      :open="tagsOpen"
      :subtitle="subtitle"
      :count="selected.size"
      :present="present"
      :options="tagOptions.data.value?.tag ?? []"
      :options-failed="tagOptions.isError.value"
      :busy="tagging.isPending.value"
      :problem="tagProblem"
      @close="closePanel"
      @apply="tagging.mutate($event)"
    />
    <JournalTagAllDialog
      :open="tagAllOpen"
      :subtitle="subtitle"
      :preview="preview.data.value ?? null"
      :pending="preview.isPending.value && tagAllOpen"
      :failed="preview.isError.value"
      :options="tagOptions.data.value?.tag ?? []"
      :busy="jobBusy"
      :filtered="state.filter !== null"
      :problem="tagProblem"
      @close="closePanel"
      @apply="submitting.mutate($event)"
    />
    <JournalViewsDialog
      :open="viewsOpen"
      :case-id="caseId"
      :state="state"
      :subtitle="subtitle"
      @close="closePanel"
      @load="change({ ...state, ...$event })"
    />
  </section>
</template>
