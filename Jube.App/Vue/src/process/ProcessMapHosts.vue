<!--
  Copyright (C) 2022-present Jube Holdings Limited.

  This file is part of Jube™ software.

  Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
  as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
  Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
  of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

  You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
  see <https://www.gnu.org/licenses/>.
-->
<script setup vapor lang="ts">
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import DataGrid from '../components/DataGrid.vue'
import GridExportButtons from '../components/GridExportButtons.vue'
import GridFilter from '../components/GridFilter.vue'
import type { GridColumn } from '../components/dataGridTypes'
import { usePagerLabels } from '../composables/usePagerLabels'
import { exportCap, saveText, toCsv } from '../cases/exportRows'
import { buildWorkbook, saveBuffer, type SheetColumn } from '../export/xlsx'
import { directionFor } from '../i18n'
import { gridLink, gridText } from './gridLink'
import { mapKindNames, type MapRow, type ProcessMapLink } from './mapApi'

const props = defineProps<{
  rows: MapRow[]
  link?: (processKey: string) => ProcessMapLink | null
}>()

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()
const direction = computed(() => directionFor(locale.value))
const filterText = ref('')

const gridRows = computed(() =>
  props.rows.map((row, id) => ({
    ...row,
    id,
    kind: t(`processMap.kinds.${mapKindNames[row.hostKindId]}`),
    state: row.attached ? (row.enabled ? t('processMap.on') : t('processMap.off')) : '',
    process: row.attached ? row.processKey : t('processMap.nothingAttached'),
  })),
)

const visible = computed(() => {
  const needle = filterText.value.trim().toLowerCase()

  if (needle === '') return gridRows.value

  return gridRows.value.filter((row) =>
    [row.kind, row.hostName, row.workflowName ?? '', row.starts, row.process].some((text) =>
      text.toLowerCase().includes(needle),
    ),
  )
})

function processCell(row: object): Element {
  const { attached, processKey, process } = row as MapRow & { process: string }

  if (!attached) {
    const muted = gridText(process)

    muted.className = 'text-base-content/60'

    return muted
  }

  const target = props.link?.(processKey) ?? null

  if (!target) return gridText(processKey)

  return gridLink({
    text: processKey,
    href: target.href,
    className: 'link link-hover',
    testId: `process-map-open-${processKey}`,
    open: target.open,
  })
}

const columns = computed<GridColumn[]>(() => [
  { field: 'kind', title: t('processMap.col.kind'), width: 140 },
  { field: 'hostName', title: t('processMap.col.item'), minWidth: 180 },
  { field: 'workflowName', title: t('processMap.col.workflow'), width: 180 },
  { field: 'starts', title: t('processMap.col.starts'), minWidth: 200 },
  { field: 'process', title: t('processMap.col.process'), width: 180, draw: processCell },
  {
    field: 'state',
    title: t('processMap.col.state'),
    width: 100,
    badge: (value) => ({
      label: String(value ?? ''),
      tone: value === t('processMap.on') ? 'success' : 'neutral',
    }),
  },
  {
    field: 'running',
    title: t('processMap.col.running'),
    align: 'end',
    mono: true,
    type: 'number',
    width: 110,
  },
  {
    field: 'runs24Hours',
    title: t('processMap.col.runs'),
    align: 'end',
    mono: true,
    type: 'number',
    width: 190,
  },
])

const sheetColumns = computed<SheetColumn[]>(() =>
  columns.value.map((column) => ({
    title: column.title,
    field: column.field,
    type: column.type ?? 'text',
    width: column.width,
  })),
)

function fileName(extension: string): string {
  return `process-map-${new Date().toISOString().slice(0, 10)}.${extension}`
}

function exportCsv(): void {
  saveText(toCsv(sheetColumns.value, visible.value.slice(0, exportCap)), fileName('csv'))
}

async function exportExcel(): Promise<void> {
  saveBuffer(
    await buildWorkbook(
      sheetColumns.value,
      visible.value.slice(0, exportCap),
      t('processMap.hostsTitle'),
    ),
    fileName('xlsx'),
  )
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="process-map-hosts">
    <div class="flex flex-wrap items-end gap-3">
      <GridFilter v-model="filterText" testid="process-map-filter" />
      <div class="ms-auto">
        <GridExportButtons :disabled="visible.length === 0" @csv="exportCsv" @excel="exportExcel" />
      </div>
    </div>
    <DataGrid
      :columns="columns"
      :rows="visible"
      :direction="direction"
      :empty-text="t('processMap.none')"
      :label="t('processMap.tile')"
      :page-size="25"
      :page-sizes="[25, 50, 100]"
      :pager-labels="pagerLabels"
      :row-test-id="(row) => `process-map-row-${(row as { id: number }).id}`"
    />
  </div>
</template>
