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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { hasPermission, meQueryOptions } from '../auth/me'
import { mapApi, mapKey, mapPermission, type CaseState } from '../process/mapApi'
import DataGrid from '../components/DataGrid.vue'
import GridExportButtons from '../components/GridExportButtons.vue'
import type { GridActionEvent, GridColumn } from '../components/dataGridTypes'
import { useFormat } from '../composables/useFormat'
import { useToasts } from '../stores/toasts'
import { useHotkey } from '../hotkeys/useHotkey'
import { usePagerLabels } from '../composables/usePagerLabels'
import {
  caseCell,
  dueCell,
  lockCell,
  riskCell,
  valueText,
  whyCell,
  type CellContext,
} from './cells'
import { asFilterSort, sortKeys } from './labels'
import { buildFilterColumns } from './filterColumns'
import BulkCloseDialog from './BulkCloseDialog.vue'
import BulkReassignDialog from './BulkReassignDialog.vue'
import { bulkApi, bulkReassignPermission, skipSummary, type BulkResult } from './bulkApi'
import { useCaseSelection } from './caseSelection'
import { onInteractive, stepCursor } from './rowCursor'
import { defaultSort } from './pageState'
import type { CasePage, CaseRow } from './types'
import { queryKeys } from '../api/queryKeys'

const props = defineProps<{
  page: CasePage
  sort: number
  editable: boolean
  exporting: boolean
  loadingMore?: boolean
}>()

const emit = defineEmits<{
  sort: [sort: number]
  peek: [caseId: number]
  open: [caseId: number]
  edit: []
  exportCsv: []
  exportExcel: []
  more: []
}>()

const { t } = useI18n()
const { dateTime, number, percent } = useFormat()
const pagerLabels = usePagerLabels()
const toasts = useToasts()
const client = useQueryClient()
const selection = useCaseSelection()
const panel = ref<'close' | 'reassign' | null>(null)
const me = useQuery(meQueryOptions)
const processFilter = ref<'all' | 'waitingOnMe' | 'waitingOnOthers' | 'running'>('all')
const showsProcess = computed(() => hasPermission(me.data.value, mapPermission))
const pageIds = computed(() => props.page.rows.map((row) => (row as CaseRow).caseId).slice(0, 200))

const states = useQuery({
  queryKey: computed(() => [...mapKey, 'cases', pageIds.value] as const),
  queryFn: () => mapApi.caseStates(pageIds.value),
  enabled: computed(() => showsProcess.value && pageIds.value.length > 0),
  staleTime: 10_000,
  retry: false,
})

const stateOf = computed(() => {
  const map = new Map<number, CaseState>()

  for (const state of Array.isArray(states.data.value) ? states.data.value : [])
    map.set(state.caseId, state)

  return map
})

const visibleRows = computed(() => {
  if (processFilter.value === 'all') return props.page.rows

  return props.page.rows.filter((row) => {
    const state = stateOf.value.get((row as CaseRow).caseId)

    if (processFilter.value === 'waitingOnMe') return state?.waitingOnMe === true
    if (processFilter.value === 'waitingOnOthers')
      return (state?.running ?? 0) > 0 && state?.waitingOnMe !== true

    return (state?.running ?? 0) > 0
  })
})

function processCell(row: CaseRow, known: ReadonlyMap<number, CaseState>): HTMLElement {
  const state = known.get(row.caseId)
  const chip = document.createElement('span')

  if (!state || (state.running === 0 && !state.waitingOnMe)) return chip

  chip.className = state.waitingOnMe ? 'badge badge-sm badge-warning' : 'badge badge-sm badge-info'
  chip.dataset.testid = 'cases-process-chip'
  chip.textContent = state.waitingOnMe ? t('cases.process.waitingOnMe') : t('cases.process.running')

  return chip
}
const canReassign = computed(() => hasPermission(me.data.value, bulkReassignPermission))

watch(
  () => props.page.rows,
  (rows) => selection.keepOnly(rows.map((row) => (row as CaseRow).caseId)),
)

function selectCell(row: CaseRow): HTMLElement {
  const box = document.createElement('input')

  box.type = 'checkbox'
  box.className = 'checkbox checkbox-sm'
  box.checked = selection.has(row.caseId)
  box.dataset.testid = 'cases-select'
  box.setAttribute('aria-label', t('cases.bulk.select'))
  box.addEventListener('change', () => {
    if (!selection.toggle(row.caseId, box.checked)) {
      box.checked = false
      toasts.info(t('cases.bulk.limit'))
    }
  })

  return box
}

function clearSelection(): void {
  selection.clear()

  for (const box of document.querySelectorAll<HTMLInputElement>(
    '[data-testid="cases-list"] [data-testid="cases-select"]',
  ))
    box.checked = false
}

function report(result: BulkResult): void {
  panel.value = null
  clearSelection()
  void client.invalidateQueries({ queryKey: queryKeys.service('Case') })

  if (result.skipped === 0) {
    toasts.success(t('cases.bulk.done', { done: number(result.done) }))

    return
  }

  const reasons = [...skipSummary(result)]
    .map(([id, n]) => `${t(`cases.bulk.skip.${id}`)} (${number(n)})`)
    .join('; ')

  toasts.info(
    t('cases.bulk.partial', {
      done: number(result.done),
      skipped: number(result.skipped),
      reasons,
    }),
  )
}

const closeSelected = useMutation({
  mutationFn: (input: { reasonId: number; note: string | null }) =>
    bulkApi.close(selection.ids(), input.reasonId, input.note),
  onSuccess: report,
  onError: (error) => toasts.apiError(error),
})

const reassignSelected = useMutation({
  mutationFn: (toUser: string) => bulkApi.reassign(selection.ids(), toUser),
  onSuccess: report,
  onError: (error) => toasts.apiError(error),
})

const nowMs = ref(Date.now())

const context = computed<CellContext>(() => ({
  t,
  number,
  nowMs: nowMs.value,
  percent,
}))

const columns = computed<GridColumn[]>(() => {
  const chips = stateOf.value

  return [
    {
      field: 'select',
      title: t('cases.bulk.select'),
      hiddenTitle: t('cases.bulk.select'),
      width: 52,
      draw: (row) => selectCell(row as CaseRow),
    },
    {
      field: 'risk',
      title: t('cases.column.risk'),
      width: 230,
      draw: (row) => riskCell(row as CaseRow, context.value),
    },
    {
      field: 'caseId',
      title: t('cases.column.case'),
      width: 190,
      draw: (row) => caseCell(row as CaseRow, context.value),
    },
    {
      field: 'attention',
      title: t('cases.column.why'),
      minWidth: 260,
      draw: (row) => whyCell(row as CaseRow, context.value),
    },
    {
      field: 'value',
      title: t('cases.column.value'),
      align: 'end',
      mono: true,
      width: 110,
      draw: (row) => {
        const cell = document.createElement('span')

        cell.className = 'font-mono text-sm tabular-nums'
        cell.textContent = valueText(row as CaseRow, context.value)

        return cell
      },
    },
    {
      field: 'serviceLevel',
      title: t('cases.column.due'),
      width: 200,
      draw: (row) => dueCell(row as CaseRow, context.value),
    },
    {
      field: 'statusName',
      title: t('cases.column.status'),
      width: 160,
      draw: (row) => lockCell(row as CaseRow, context.value),
    },
    ...(showsProcess.value
      ? [
          {
            field: 'process',
            title: t('cases.column.process'),
            width: 140,
            draw: (row: unknown) => processCell(row as CaseRow, chips),
          },
        ]
      : []),
    ...buildFilterColumns(props.page.columns, { t, number, dateTime }),
    {
      field: 'actions',
      title: t('cases.column.actions'),
      hiddenTitle: t('cases.column.actions'),
      width: 150,
      pinned: true,
      actions: () => [
        { id: 'peek', label: t('cases.action.peek') },
        { id: 'open', label: t('cases.action.open') },
      ],
    },
  ]
})

const sorts = computed(() =>
  Object.entries(sortKeys)
    .filter(([value]) => Number(value) !== asFilterSort || props.page.filterSorted)
    .map(([value, key]) => ({ value: Number(value), label: t(key) })),
)

const shownSort = computed(() =>
  props.sort === asFilterSort && !props.page.filterSorted ? defaultSort : props.sort,
)

function act(event: GridActionEvent): void {
  const caseId = (event.row as CaseRow).caseId

  if (event.id === 'peek') emit('peek', caseId)
  else emit('open', caseId)
}

const cursor = ref<number | null>(null)
const cursorMark = computed(() => ({
  field: 'caseId',
  values: cursor.value === null ? [] : [cursor.value],
}))
const visibleIds = computed(() => visibleRows.value.map((row) => (row as CaseRow).caseId))

watch(visibleIds, (ids) => {
  if (cursor.value !== null && !ids.includes(cursor.value)) cursor.value = null
})

function move(delta: 1 | -1): void {
  cursor.value = stepCursor(visibleIds.value, cursor.value, delta)
}

function selectUnderCursor(): void {
  document
    .querySelector<HTMLInputElement>(
      '[data-testid="cases-list"] .tabulator-row[aria-current] [data-testid="cases-select"]',
    )
    ?.click()
}

const rowKeysFree = (): boolean =>
  visibleIds.value.length > 0 && !onInteractive(document.activeElement)
const enterFree = (): boolean =>
  visibleIds.value.length > 0 && !onInteractive(document.activeElement)
const anyRows = (): boolean => visibleIds.value.length > 0
const group = 'hotkeys.group.cases'

useHotkey({
  id: 'cases.row.next',
  spec: 'j',
  labelKey: 'hotkeys.cases.rowNext',
  groupKey: group,
  handler: () => move(1),
  enabled: anyRows,
})
useHotkey({
  id: 'cases.row.previous',
  spec: 'k',
  labelKey: 'hotkeys.cases.rowPrevious',
  groupKey: group,
  handler: () => move(-1),
  enabled: anyRows,
})
useHotkey({
  id: 'cases.row.down',
  spec: 'down',
  labelKey: 'hotkeys.cases.rowNext',
  groupKey: group,
  handler: () => move(1),
  enabled: rowKeysFree,
})
useHotkey({
  id: 'cases.row.up',
  spec: 'up',
  labelKey: 'hotkeys.cases.rowPrevious',
  groupKey: group,
  handler: () => move(-1),
  enabled: rowKeysFree,
})
useHotkey({
  id: 'cases.row.open',
  spec: 'enter',
  labelKey: 'hotkeys.cases.rowOpen',
  groupKey: group,
  handler: () => cursor.value !== null && emit('open', cursor.value),
  enabled: enterFree,
})
useHotkey({
  id: 'cases.row.peek',
  spec: 'p',
  labelKey: 'hotkeys.cases.rowPeek',
  groupKey: group,
  handler: () => cursor.value !== null && emit('peek', cursor.value),
  enabled: anyRows,
})
useHotkey({
  id: 'cases.row.select',
  spec: 'x',
  labelKey: 'hotkeys.cases.rowSelect',
  groupKey: group,
  handler: selectUnderCursor,
  enabled: anyRows,
})

function pick(event: Event): void {
  emit('sort', Number((event.target as HTMLSelectElement).value))
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-2" data-testid="cases-list">
    <div class="flex flex-wrap items-center justify-between gap-2">
      <p class="font-mono text-xs tabular-nums text-base-content/70" data-testid="cases-total">
        {{
          page.total > page.rows.length
            ? t('cases.list.firstOf', { n: number(page.rows.length), total: number(page.total) })
            : t('cases.list.all', { total: number(page.total) })
        }}
      </p>
      <button
        v-if="editable"
        key="edit"
        type="button"
        class="btn btn-sm"
        data-testid="cases-edit-search"
        @click="emit('edit')"
      >
        {{ t('cases.list.editSearch') }}
      </button>
      <GridExportButtons
        :disabled="page.rows.length === 0 || exporting"
        @csv="emit('exportCsv')"
        @excel="emit('exportExcel')"
      />
      <label v-if="showsProcess" class="flex items-center gap-2">
        <span class="text-xs">{{ t('cases.process.filter') }}</span>
        <select v-model="processFilter" class="select select-sm" data-testid="cases-process-filter">
          <option value="all">{{ t('cases.process.all') }}</option>
          <option value="waitingOnMe">{{ t('cases.process.waitingOnMe') }}</option>
          <option value="waitingOnOthers">{{ t('cases.process.waitingOnOthers') }}</option>
          <option value="running">{{ t('cases.process.running') }}</option>
        </select>
      </label>
      <label class="flex items-center gap-2">
        <span class="text-xs">{{ t('cases.sort.label') }}</span>
        <select class="select select-sm" :value="shownSort" data-testid="cases-sort" @change="pick">
          <option v-for="option in sorts" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>
      </label>
    </div>

    <div
      v-if="selection.count.value > 0"
      key="bulk"
      class="flex flex-wrap items-center gap-2 rounded-box bg-base-200 p-2"
      data-testid="cases-bulk-bar"
    >
      <span class="font-mono text-xs tabular-nums" data-testid="cases-bulk-count">{{
        t('cases.bulk.selected', { count: number(selection.count.value) })
      }}</span>
      <button
        type="button"
        class="btn btn-sm"
        data-testid="cases-bulk-close"
        @click="panel = 'close'"
      >
        {{ t('cases.bulk.close') }}
      </button>
      <button
        v-if="canReassign"
        type="button"
        class="btn btn-sm"
        data-testid="cases-bulk-reassign"
        @click="panel = 'reassign'"
      >
        {{ t('cases.bulk.reassign') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-ghost"
        data-testid="cases-bulk-clear"
        @click="clearSelection()"
      >
        {{ t('cases.bulk.clear') }}
      </button>
    </div>

    <BulkCloseDialog
      :open="panel === 'close'"
      :count="selection.count.value"
      :busy="closeSelected.isPending.value"
      @confirm="(reasonId, note) => closeSelected.mutate({ reasonId, note })"
      @cancel="panel = null"
    />
    <BulkReassignDialog
      v-if="canReassign"
      :open="panel === 'reassign'"
      :count="selection.count.value"
      :busy="reassignSelected.isPending.value"
      @confirm="(toUser) => reassignSelected.mutate(toUser)"
      @cancel="panel = null"
    />

    <div class="h-[max(18rem,calc(100dvh-31rem))] min-h-0">
      <DataGrid
        fill
        :columns="columns"
        :rows="visibleRows"
        :empty-text="t('cases.list.empty')"
        :label="t('cases.list.label')"
        :page-size="100"
        :pager-labels="pagerLabels"
        row-key="caseId"
        :mark="cursorMark"
        @action="act"
      />
    </div>

    <div v-if="page.total > page.rows.length" key="more" class="flex justify-center">
      <button
        type="button"
        class="btn btn-sm"
        :disabled="loadingMore"
        data-testid="cases-load-more"
        @click="emit('more')"
      >
        {{ t('cases.list.loadMore', { n: number(page.total - page.rows.length) }) }}
      </button>
    </div>
  </section>
</template>
