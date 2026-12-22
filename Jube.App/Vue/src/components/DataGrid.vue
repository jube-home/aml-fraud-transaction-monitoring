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
import {
  computed,
  onBeforeUnmount,
  onMounted,
  ref,
  toRaw,
  useSlots,
  useTemplateRef,
  watch,
} from 'vue'
import { useI18n } from 'vue-i18n'
import { ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight } from 'lucide-vue-next'
import {
  TabulatorFull as Tabulator,
  type ColumnDefinition,
  type Options,
  type RowComponent,
} from 'tabulator-tables'
import { toTabulatorColumns, type GridLabels } from './dataGridColumns'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { useExpandHosts } from '../composables/useExpandHosts'
import GridDetailScope from './GridDetailScope.vue'
import { holdFocus } from './gridFocus'
import { viewStateFor } from '../story/viewState'
import { buildWorkbook, exportableColumns, saveBuffer } from '../export/xlsx'
import type {
  GridActionEvent,
  GridColumn,
  GridDirection,
  GridExpandEvent,
  GridExpandLabels,
  GridInputEvent,
  GridPagerLabels,
  GridRowPaint,
  GridSort,
} from './dataGridTypes'

const themeClasses = [
  'w-full bg-base-100 text-base-content border-base-300',
  '[&_.tabulator-header]:bg-base-200 [&_.tabulator-header]:border-base-300 [&_.tabulator-header]:text-base-content',
  '[&_.tabulator-col]:bg-base-200 [&_.tabulator-col]:border-base-300 [&_.tabulator-col]:text-base-content',
  '[&_.tabulator-col]:font-sans!',
  '[&_.tabulator-arrow]:border-t-base-content [&_.tabulator-arrow]:border-b-base-content',
  '[&_.tabulator-table]:bg-base-100 [&_.tabulator-table]:text-base-content',
  '[&_.tabulator-row]:bg-base-100 [&_.tabulator-row]:border-base-300 [&_.tabulator-row]:text-base-content',
  '[&_.tabulator-row.tabulator-row-even]:bg-base-200',
  '[&_.tabulator-row.tabulator-selectable:hover]:bg-base-300',
  '[&_.tabulator-cell]:border-base-300',
  '[&_.tabulator-group]:bg-base-200 [&_.tabulator-group]:text-base-content [&_.tabulator-group]:border-base-300',
  '[&_.tabulator-group_span]:text-base-content',
  '[&_.tabulator-cell]:[unicode-bidi:plaintext]',
  '[&_.tabulator-placeholder_span]:text-base-content/70',
  '[&_.tabulator-placeholder-contents]:text-base-content/70',
  '[&_.tabulator-placeholder-contents]:text-sm',
  '[&_.tabulator-placeholder-contents]:font-normal',
]

const portClasses = [
  '[&>.tabulator-tableholder]:h-auto!',
  '[&>.tabulator-tableholder]:max-h-[var(--grid-port,max(24rem,calc(100dvh-16rem)))]',
  'in-data-detail:[&>.tabulator-tableholder]:max-h-96',
]

const markClosed = 'inline-block rtl:-scale-x-100'

const markOpen = 'inline-block rotate-90'

const props = defineProps<{
  columns: GridColumn[]
  rows: object[]
  filterField?: string
  filterText?: string
  sort?: GridSort
  direction?: GridDirection
  emptyText: string
  label: string
  pageSize?: number
  pageSizes?: number[]
  pagerLabels?: GridPagerLabels
  tree?: boolean
  expandable?: boolean
  fill?: boolean
  expandLabels?: GridExpandLabels
  expandedKeys?: unknown[]
  stateKey?: string
  rowKey?: string
  movable?: boolean
  rowPaint?: (row: object) => GridRowPaint | null
  rowTestId?: (row: object) => string
  mark?: { field: string; values: readonly unknown[] }
  groupBy?: string
  groupEmptyText?: string
}>()

const emit = defineEmits<{
  ready: []
  sort: [sort: GridSort | undefined]
  visibleRows: [count: number]
  action: [event: GridActionEvent]
  input: [event: GridInputEvent]
  expand: [event: GridExpandEvent]
  columnMoved: [fields: string[]]
  columnResized: [event: { field: string; width: number }]
}>()

const defaultPageSizes = [10, 25, 50, 100]
const sizes = computed(() => props.pageSizes ?? defaultPageSizes)

const slots = useSlots()

const { hosts, onExpand: trackHost } = useExpandHosts()

const discard = useDiscardAsk()
const unsavedRows = new Set<unknown>()

function trackUnsaved(id: unknown, dirty: boolean): void {
  if (dirty) unsavedRows.add(id)
  else unsavedRows.delete(id)
}

const canExpand = computed(() => props.expandable || !!slots.summary)

function announce(event: GridExpandEvent): void {
  trackHost(event)
  emit('expand', event)
}

function rowOf(id: unknown): object | undefined {
  const key = props.rowKey ?? 'id'

  return props.rows.find((row) => (row as Record<string, unknown>)[key] === id)
}

const { t } = useI18n()

function labels(): GridLabels {
  return { actions: t('crud.actions') }
}

const handlers = {
  onAction: (event: GridActionEvent) => emit('action', event),
  onInput: (event: GridInputEvent) => emit('input', event),
}

const classes = computed(() => (props.fill ? themeClasses : [...themeClasses, ...portClasses]))

const host = useTemplateRef<HTMLDivElement>('host')
const parking = useTemplateRef<HTMLDivElement>('parking')
const page = ref(1)
const pages = ref(1)
const size = ref(props.pageSize ?? 25)
const total = ref(0)

let table: Tabulator | undefined
let built = false
let seeded: object[] = []
let seededColumns: GridColumn[] = []

const saved = props.stateKey ? viewStateFor(props.stateKey) : undefined
const expanded = new Set<unknown>(saved ? saved.expanded : (props.expandedKeys ?? []))
let restoring = saved !== undefined && saved.page > 1
const detailObservers = new Map<HTMLElement, ResizeObserver>()

function keyOf(row: RowComponent): unknown {
  return (row.getData() as Record<string, unknown>)[props.rowKey ?? 'id']
}

function hostOf(row: RowComponent): HTMLElement | undefined {
  const found = row.getElement().querySelector<HTMLElement>(':scope > [data-detail]')

  if (found) return found

  const created = document.createElement('div')

  created.dataset.detail = ''
  created.setAttribute('role', 'cell')
  created.className =
    'sticky start-0 box-border w-(--grid-view,100%) max-w-full shrink-0 basis-auto border-t border-base-300 bg-base-100 p-3 whitespace-normal'
  syncView()
  row.getElement().append(created)

  if (typeof ResizeObserver !== 'undefined') {
    const observer = new ResizeObserver(() => {
      if (created.isConnected) fit(row, true)
      else release(created)
    })

    observer.observe(created)
    detailObservers.set(created, observer)
  }

  return created
}

function release(detail: HTMLElement): void {
  detailObservers.get(detail)?.disconnect()
  detailObservers.delete(detail)
}

function isLifted(): boolean {
  return !props.fill && hosts.value.size > 0
}

function scrolledAround(element: HTMLElement): () => void {
  const places: [Element, number, number][] = []

  for (let node: Element | null = element; node; node = node.parentElement) {
    if (node.scrollTop || node.scrollLeft) places.push([node, node.scrollLeft, node.scrollTop])
  }

  return () => {
    for (const [node, left, top] of places) {
      node.scrollLeft = left
      node.scrollTop = top
    }
  }
}

function holdPlace(): () => void {
  const element = host.value
  const holder = element?.querySelector<HTMLElement>('.tabulator-tableholder')

  if (!element || !holder) return () => {}

  const restore = scrolledAround(holder)

  element.style.minHeight = `${element.offsetHeight}px`

  return () => {
    restore()
    requestAnimationFrame(() =>
      requestAnimationFrame(() => {
        restore()
        element.style.minHeight = ''
      }),
    )
  }
}

function redrawInPlace(): void {
  const restore = holdPlace()
  const refocus = holdFocus(host.value)

  void table?.redraw(true)
  restore()
  refocus()
}

function writable(rows: readonly object[]): object[] {
  return rows.map((row) => ({ ...toRaw(row) }))
}

function replaceRows(rows: object[]): void {
  const restore = hosts.value.size > 0 ? holdPlace() : undefined
  const refocus = holdFocus(host.value)

  void table?.replaceData(writable(rows))?.then(() => {
    restore?.()
    refocus()
    syncPager()
  })
}

function syncView(): void {
  const holder = host.value?.querySelector<HTMLElement>('.tabulator-tableholder')

  if (host.value && holder && holder.clientWidth > 0) {
    host.value.style.setProperty('--grid-view', `${holder.clientWidth}px`)
  }
}

function fit(row: RowComponent, open: boolean): void {
  void row.normalizeHeight()

  const element = row.getElement()

  element.style.height = open ? 'auto' : ''
  element.style.overflow = open ? 'visible' : ''
  scheduleRegrow()
}

let regrowFrame = 0

function scheduleRegrow(): void {
  if (!built || regrowFrame) return

  regrowFrame = requestAnimationFrame(() => {
    regrowFrame = 0
    if (!isLifted()) void table?.redraw()
    restoreFocus()
  })
}

let refocusKey: unknown = undefined
let refocusPending = false

function restoreFocus(): void {
  if (!refocusPending) return

  refocusPending = false

  const active = document.activeElement

  if (active && active !== document.body && active.isConnected) return

  const row = table?.getRows().find((candidate) => keyOf(candidate) === refocusKey)

  row?.getElement().querySelector<HTMLElement>('[data-testid="grid-expand"]')?.focus()
}

function showDetail(row: RowComponent): void {
  const host = hostOf(row)

  announce({ id: keyOf(row), row: row.getData(), host })
  fit(row, true)
}

function hideDetail(row: RowComponent): void {
  const detail = row.getElement().querySelector<HTMLElement>(':scope > [data-detail]')

  if (row.getElement().contains(document.activeElement)) {
    refocusKey = keyOf(row)
    refocusPending = true
  }

  if (detail) {
    release(detail)
    detail.remove()
  }

  announce({ id: keyOf(row), row: row.getData(), host: undefined })
  fit(row, false)
}

function expanderColumn(): ColumnDefinition {
  return {
    title: props.expandLabels?.expand ?? '',
    field: '',
    width: 48,
    hozAlign: 'center',
    titleFormatter: (cell) => {
      const header = document.createElement('span')
      const hidden = document.createElement('span')

      hidden.className = 'sr-only'
      hidden.textContent = cell.getValue() as string
      header.append(hidden)

      const label = props.expandLabels?.reset

      if (label) {
        const button = document.createElement('button')
        const glyph = document.createElementNS('http://www.w3.org/2000/svg', 'svg')

        for (const [name, value] of Object.entries({
          viewBox: '0 0 24 24',
          width: '14',
          height: '14',
          fill: 'none',
          stroke: 'currentColor',
          'stroke-width': '2.5',
          'stroke-linecap': 'round',
          'stroke-linejoin': 'round',
        }))
          glyph.setAttribute(name, value)

        for (const path of ['M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8', 'M3 3v5h5']) {
          const stroke = document.createElementNS('http://www.w3.org/2000/svg', 'path')

          stroke.setAttribute('d', path)
          glyph.append(stroke)
        }

        button.type = 'button'
        button.className = 'btn btn-xs btn-circle'
        button.dataset.testid = 'grid-reset'
        button.setAttribute('aria-label', label)
        button.title = label
        glyph.setAttribute('aria-hidden', 'true')
        button.append(glyph)
        button.addEventListener('click', (event) => {
          event.stopPropagation()
          resetExpansion()
        })
        resetButton = button
        syncResetButton()
        header.append(button)
      }

      return header
    },
    headerSort: false,
    formatter: (cell) => {
      const row = cell.getRow()
      const open = expanded.has(keyOf(row))
      const button = document.createElement('button')

      button.type = 'button'
      button.className = 'btn btn-ghost btn-xs btn-circle'
      button.dataset.testid = 'grid-expand'
      button.setAttribute('aria-expanded', String(open))
      button.setAttribute(
        'aria-label',
        open ? (props.expandLabels?.collapse ?? '') : (props.expandLabels?.expand ?? ''),
      )

      const mark = document.createElement('span')

      mark.setAttribute('aria-hidden', 'true')
      mark.className = open ? markOpen : markClosed
      mark.textContent = '›'
      button.append(mark)
      button.addEventListener('click', async () => {
        const key = keyOf(row)
        const now = !expanded.has(key)

        if (!now && unsavedRows.has(key) && !(await discard())) return

        if (now) expanded.add(key)
        else expanded.delete(key)

        if (saved) saved.expanded = [...expanded]

        button.setAttribute('aria-expanded', String(now))
        button.setAttribute(
          'aria-label',
          now ? (props.expandLabels?.collapse ?? '') : (props.expandLabels?.expand ?? ''),
        )
        mark.className = now ? markOpen : markClosed

        if (now) showDetail(row)
        else hideDetail(row)
      })

      return button
    },
  }
}

function withExpander(columns: ColumnDefinition[]): ColumnDefinition[] {
  return canExpand.value ? [expanderColumn(), ...columns] : columns
}

function applyFilter(): void {
  if (!table || !built) return

  if (props.filterField && props.filterText) {
    table.setFilter(props.filterField, 'like', props.filterText)
  } else {
    table.clearFilter(true)
  }

  emit('visibleRows', table.getDataCount('active'))
}

function applySort(): void {
  if (!table || !built) return

  if (props.sort) {
    table.setSort(props.sort.field, props.sort.dir)
  } else {
    table.clearSort()
  }
}

function repairAccessibilityTree(): void {
  const holder = host.value?.querySelector('.tabulator-tableholder')

  holder?.setAttribute('role', 'rowgroup')
  holder?.querySelector('.tabulator-placeholder')?.setAttribute('role', 'row')
  holder?.querySelector('.tabulator-placeholder-contents')?.setAttribute('role', 'gridcell')
  host.value?.querySelector('.tabulator-table')?.setAttribute('role', 'presentation')

  for (const group of holder?.querySelectorAll('.tabulator-group') ?? [])
    group.setAttribute('role', 'row')

  host.value?.removeAttribute('aria-owns')
}

function setExpanded(expanded: boolean): void {
  if (!table || !built) return

  const walk = (rows: RowComponent[]): void => {
    for (const row of rows) {
      if (expanded) row.treeExpand()
      else row.treeCollapse()

      walk(row.getTreeChildren())
    }
  }

  walk(table.getRows())
}

let resetButton: HTMLButtonElement | undefined

function syncResetButton(): void {
  if (!resetButton) return

  const open = hosts.value.size > 0

  resetButton.disabled = !open
}

watch(
  () => hosts.value.size,
  () => {
    syncResetButton()
    scheduleRegrow()
  },
)

async function resetExpansion(): Promise<void> {
  if (!table || !built) return
  if (unsavedRows.size > 0 && !(await discard())) return
  if (!table) return

  const open = table.getRows().filter((row) => expanded.has(keyOf(row)))

  for (const row of open) hideDetail(row)

  expanded.clear()

  if (saved) saved.expanded = []

  for (const row of open) row.reformat()
}

function downloadCsv(filename: string): void {
  table?.download('csv', filename, { bom: true })
}

function groupHeader(value: unknown, count: number): HTMLElement {
  const header = document.createElement('span')

  header.dataset.testid = 'grid-group'
  header.setAttribute('role', 'gridcell')
  header.textContent = `${value ? String(value) : (props.groupEmptyText ?? '')} (${count})`

  return header
}

function grouping(): Partial<Options> {
  if (!props.groupBy) return {}

  return { groupBy: props.groupBy, groupHeader: groupHeader as unknown as Options['groupHeader'] }
}

function pagination(): Partial<Options> {
  if (!props.pageSize) return {}

  return {
    pagination: true,
    paginationMode: 'local',
    paginationSize: props.pageSize,
    paginationElement: parking.value ?? undefined,
    paginationButtonCount: 0,
    paginationCounter: undefined,
  }
}

function syncPager(): void {
  if (!table || !built || !props.pageSize) return

  page.value = table.getPage() || 1
  if (saved && !restoring) saved.page = page.value
  pages.value = table.getPageMax() || 1
  size.value = table.getPageSize() as number
  total.value = table.getDataCount('active')
}

function goTo(next: number): void {
  table?.setPage(Math.min(Math.max(next, 1), pages.value))
}

function setSize(next: number): void {
  table?.setPageSize(next)
}

function paintRow(row: RowComponent): void {
  const element = row.getElement()

  if (props.rowTestId) element.dataset.testid = props.rowTestId(row.getData())

  const paint = props.rowPaint?.(row.getData()) ?? null

  element.style.color = paint?.fore ?? ''
  element.style.backgroundColor = paint?.back ?? ''
  element.style.fontWeight = paint?.bold ? '700' : ''

  if (paint?.title) element.title = paint.title
  else element.removeAttribute('title')

  const marked = isMarked(row.getData())

  element.style.boxShadow = marked ? 'inset 0.25rem 0 0 0 var(--color-primary)' : ''
  element.style.outline = marked ? '2px solid var(--color-primary)' : ''
  element.style.outlineOffset = marked ? '-2px' : ''

  if (marked) element.setAttribute('aria-current', 'true')
  else element.removeAttribute('aria-current')
}

function isMarked(data: object): boolean {
  const mark = props.mark

  return (
    !!mark &&
    mark.values.length > 0 &&
    mark.values.includes((data as Record<string, unknown>)[mark.field])
  )
}

async function showMarked(): Promise<void> {
  if (!table || !built) return

  const rows = table.getRows('active')

  rows.forEach((row) => row.reformat())

  const first = rows.find((row) => isMarked(row.getData()))

  if (!first) return

  if (props.pageSize) await table.setPageToRow(first)

  first.getElement().scrollIntoView?.({ block: 'nearest' })
}

function build(): void {
  if (!host.value) return

  host.value.classList.remove('tabulator-rtl', 'tabulator-ltr')

  seeded = props.rows
  seededColumns = props.columns
  table = new Tabulator(host.value, {
    data: writable(props.rows),
    columns: withExpander(
      toTabulatorColumns(props.columns, props.direction ?? 'ltr', handlers, labels()),
    ),
    layout: 'fitColumns',
    ...(props.movable ? { movableColumns: true } : {}),
    ...(props.fill ? { height: '100%' } : { renderVertical: 'basic' as const }),
    rowFormatter: (row) => {
      paintRow(row)
      if (canExpand.value && expanded.has(keyOf(row))) showDetail(row)
    },
    textDirection: props.direction ?? 'auto',
    placeholder: props.emptyText,
    ...pagination(),
    ...grouping(),
    ...(props.tree
      ? {
          dataTree: true,
          dataTreeStartExpanded: true,
          dataTreeChildIndent: 18,
          dataTreeBranchElement: false,
        }
      : {}),
    initialSort: props.sort ? [{ column: props.sort.field, dir: props.sort.dir }] : undefined,
    initialFilter:
      props.filterField && props.filterText
        ? [{ field: props.filterField, type: 'like', value: props.filterText }]
        : undefined,
  })

  table.on('tableBuilt', () => {
    built = true

    if (props.columns !== seededColumns) {
      void table?.setColumns(
        withExpander(
          toTabulatorColumns(props.columns, props.direction ?? 'ltr', handlers, labels()),
        ),
      )
    }

    if (props.rows !== seeded) void table?.replaceData(writable(props.rows))?.then(syncPager)
    syncPager()

    if (saved && restoring) {
      void Promise.resolve(table?.setPage(Math.min(saved.page, table.getPageMax() || 1))).finally(
        () => {
          restoring = false
          syncPager()
        },
      )
    }

    observeHolder()
    repairAccessibilityTree()
    emit('ready')
    emit('visibleRows', table?.getDataCount('active') ?? 0)
  })

  if (props.movable) {
    table.on('columnMoved', (_column, columns) => {
      emit(
        'columnMoved',
        columns.map((column) => column.getField()).filter((field) => !!field),
      )
    })

    table.on('columnResized', (column) => {
      const field = column.getField()

      if (field) emit('columnResized', { field, width: column.getWidth() })
    })
  }

  table.on('pageLoaded', syncPager)
  table.on('dataFiltered', syncPager)
  table.on('dataProcessed', syncPager)
  table.on('renderComplete', repairAccessibilityTree)

  table.on('dataSorted', (sorters) => {
    const first = sorters[0]

    emit(
      'sort',
      first ? { field: first.field, dir: first.dir === 'desc' ? 'desc' : 'asc' } : undefined,
    )
  })
}

let resizer: ResizeObserver | undefined
let lastWidth = 0
let observedHolder: HTMLElement | undefined
let lastHolderWidth = 0

function observeHolder(): void {
  const holder = host.value?.querySelector<HTMLElement>(':scope > .tabulator-tableholder')

  if (!resizer || !holder || holder === observedHolder) return

  if (observedHolder) resizer.unobserve(observedHolder)
  observedHolder = holder
  resizer.observe(holder)
}

onMounted(() => {
  build()

  if (host.value && typeof ResizeObserver !== 'undefined') {
    resizer = new ResizeObserver((entries) => {
      for (const entry of entries) {
        if (entry.target !== host.value) {
          if (entry.contentRect.width !== lastHolderWidth) {
            lastHolderWidth = entry.contentRect.width
            syncView()
          }

          continue
        }

        const width = entry.contentRect.width

        if (width > 0 && width !== lastWidth) {
          lastWidth = width
          syncView()

          if (built) redrawInPlace()
        }
      }
    })
    resizer.observe(host.value)
    observeHolder()
  }
})

onBeforeUnmount(() => {
  cancelAnimationFrame(regrowFrame)
  regrowFrame = 0
  resizer?.disconnect()
  for (const observer of detailObservers.values()) observer.disconnect()
  detailObservers.clear()
  table?.destroy()
  table = undefined
  built = false
})

watch(
  () => props.columns,
  (columns) => {
    if (built)
      void table?.setColumns(
        withExpander(toTabulatorColumns(columns, props.direction ?? 'ltr', handlers, labels())),
      )
  },
)

watch(
  () => props.rows,
  (rows) => {
    if (built) replaceRows(rows)
  },
)

watch(
  () => props.direction,
  () => {
    table?.destroy()
    table = undefined
    built = false
    build()
  },
)

watch(
  () => props.mark,
  () => {
    void showMarked()
  },
  { deep: true },
)

watch(() => [props.filterField, props.filterText], applyFilter)
watch(() => props.sort, applySort)

async function downloadXlsx(filename: string, sheetName = 'Data'): Promise<void> {
  if (!table || !built) return

  const buffer = await buildWorkbook(
    exportableColumns(props.columns),
    table.getData('active') as Record<string, unknown>[],
    sheetName,
  )

  saveBuffer(buffer, filename)
}

defineExpose({
  downloadCsv,
  downloadXlsx,
  expandAll: () => setExpanded(true),
  collapseAll: () => setExpanded(false),
})
</script>

<template>
  <div :class="fill ? 'flex h-full min-h-0 flex-col' : ''">
    <div ref="host" :aria-label="label" :class="[classes, fill ? 'min-h-0 flex-1' : '']"></div>
    <div v-if="pageSize" ref="parking" hidden></div>
    <template v-for="[id, detailHost] in hosts" :key="String(id)">
      <Teleport :to="detailHost">
        <GridDetailScope @dirty="(dirty) => trackUnsaved(id, dirty)">
          <slot name="summary" :id="id" :row="rowOf(id)"></slot>
        </GridDetailScope>
      </Teleport>
    </template>
    <nav
      v-if="pageSize && pagerLabels"
      :aria-label="`${pagerLabels.navigation}: ${label}`"
      class="flex flex-wrap items-center justify-between gap-3 rounded-b-box border border-t-0 border-base-300 bg-base-200 px-3 py-2 text-sm"
      data-testid="grid-pager"
    >
      <p class="font-mono tabular-nums" role="status" data-testid="grid-pager-summary">
        {{
          pagerLabels.summary(
            total === 0 ? 0 : (page - 1) * size + 1,
            Math.min(page * size, total),
            total,
          )
        }}
      </p>
      <div class="flex flex-wrap items-center gap-3">
        <label class="flex items-center gap-2">
          <span class="label">{{ pagerLabels.pageSize }}</span>
          <select
            class="select select-xs w-auto"
            :value="size"
            data-testid="grid-pager-size"
            @change="setSize(Number(($event.target as HTMLSelectElement).value))"
          >
            <option v-for="option in sizes" :key="option" :value="option">{{ option }}</option>
          </select>
        </label>
        <div class="join">
          <button
            type="button"
            class="btn btn-xs btn-square join-item border-base-300 bg-base-100"
            :aria-label="pagerLabels.first"
            :disabled="page <= 1"
            data-testid="grid-pager-first"
            @click="goTo(1)"
          >
            <ChevronsLeft aria-hidden="true" class="size-4 rtl:rotate-180" />
          </button>
          <button
            type="button"
            class="btn btn-xs btn-square join-item border-base-300 bg-base-100"
            :aria-label="pagerLabels.previous"
            :disabled="page <= 1"
            data-testid="grid-pager-previous"
            @click="goTo(page - 1)"
          >
            <ChevronLeft aria-hidden="true" class="size-4 rtl:rotate-180" />
          </button>
          <span
            class="join-item flex items-center border border-base-300 bg-base-100 px-3 font-mono text-xs tabular-nums"
            data-testid="grid-pager-page"
          >
            {{ pagerLabels.page(page, pages) }}
          </span>
          <button
            type="button"
            class="btn btn-xs btn-square join-item border-base-300 bg-base-100"
            :aria-label="pagerLabels.next"
            :disabled="page >= pages"
            data-testid="grid-pager-next"
            @click="goTo(page + 1)"
          >
            <ChevronRight aria-hidden="true" class="size-4 rtl:rotate-180" />
          </button>
          <button
            type="button"
            class="btn btn-xs btn-square join-item border-base-300 bg-base-100"
            :aria-label="pagerLabels.last"
            :disabled="page >= pages"
            data-testid="grid-pager-last"
            @click="goTo(pages)"
          >
            <ChevronsRight aria-hidden="true" class="size-4 rtl:rotate-180" />
          </button>
        </div>
      </div>
    </nav>
  </div>
</template>
