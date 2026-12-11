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
import { directionFor } from '../i18n'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { areaListShapes } from '../formModel/areaListShapes'
import { areaName } from '../formModel/areaName'
import { optionLabel } from '../formModel/recordFacts'
import type { FormModel, RecordValues } from '../formModel/types'
import type { RecordAwaiting } from '../integrity/model'
import type { StoryStep } from '../story/path'
import DataGrid from './DataGrid.vue'
import RecordSummary from './RecordSummary.vue'
import type { GridActionEvent, GridColumn, GridExpandEvent } from './dataGridTypes'

const props = defineProps<{
  model: FormModel
  rows: RecordValues[]
  canOpen: boolean
  awaiting?: Map<number, RecordAwaiting>
  filterText?: string
  expandable?: boolean
  stateKey?: string
}>()

const emit = defineEmits<{
  open: [id: number]
  visible: [count: number]
  expand: [event: GridExpandEvent]
  glimpse: [steps: StoryStep[]]
}>()

const { t, locale } = useI18n()
const expandLabels = useGridExpandLabels()
const { dateTime } = useFormat()
const pagerLabels = usePagerLabels()

const filterField = computed(
  () =>
    props.model.keys.naturalKey ??
    props.model.listColumns.find((column) => !column.hidden)?.field ??
    props.model.keys.id,
)

const direction = computed(() => directionFor(locale.value))
const shape = computed(() => areaListShapes(props.model.area))

function awaitingLabels(row: RecordValues): string[] {
  const found = props.awaiting?.get(row[props.model.keys.id] as number)

  if (!found) return []

  return [
    ...(found.own
      ? [found.deletion ? t('approval.state.deletionAwaiting') : t('approval.state.awaiting')]
      : []),
    ...(found.values > 0 ? [t('hierarchy.valuesAwaiting', { count: found.values })] : []),
  ]
}

function awaitingCell(row: RecordValues): Element {
  const cell = document.createElement('span')

  cell.className = 'flex flex-wrap gap-1'

  for (const label of awaitingLabels(row)) {
    const pill = document.createElement(props.canOpen ? 'button' : 'span')

    pill.className = props.canOpen
      ? 'badge badge-sm badge-warning cursor-pointer'
      : 'badge badge-sm badge-warning'
    pill.textContent = label
    pill.dataset.testid = 'row-awaiting'

    if (pill instanceof HTMLButtonElement) {
      pill.type = 'button'
      pill.title = t('crud.open')
      pill.addEventListener('click', () => emit('open', row[props.model.keys.id] as number))
    }

    cell.append(pill)
  }

  return cell
}

const awaitingColumn = computed<GridColumn[]>(() =>
  props.awaiting === undefined
    ? []
    : [
        {
          field: 'awaitingApproval',
          title: t('models.col.approval'),
          width: 230,
          draw: (row) => awaitingCell(row as RecordValues),
        },
      ],
)

const dataColumns = computed<GridColumn[]>(() =>
  props.model.listColumns
    .filter((column) => !column.hidden)
    .map((column): GridColumn => {
      const field = props.model.fields.find((candidate) => candidate.name === column.field)
      const chosen = (field?.options.length ?? 0) > 0
      const type = chosen ? 'string' : field?.type

      return {
        field: column.field,
        title: column.title,
        minWidth: 140,
        draw: shape.value?.draw[column.field] as GridColumn['draw'],
        mono: type === 'integer' || type === 'number' || type === 'datetime' || type === 'guid',
        align: type === 'integer' || type === 'number' ? 'end' : undefined,
        type:
          type === 'integer' || type === 'number'
            ? 'number'
            : type === 'datetime'
              ? 'date'
              : 'text',
        badge:
          type === 'boolean'
            ? (value) =>
                value === true
                  ? { label: t('crud.yes'), tone: 'success' }
                  : { label: t('crud.no'), tone: 'neutral' }
            : undefined,
        format: chosen
          ? (value) => optionLabel(field, value) ?? String(value ?? '')
          : type === 'datetime'
            ? (value) => (value ? dateTime(String(value)) : '')
            : undefined,
      }
    }),
)

const columns = computed<GridColumn[]>(() => [
  ...dataColumns.value.slice(0, 1),
  ...awaitingColumn.value,
  ...dataColumns.value.slice(1),
  ...(props.canOpen
    ? [
        {
          field: '',
          title: t('crud.actions'),
          width: 120,
          pinned: true,
          actions: () => [{ id: 'open', label: t('crud.open') }],
        } satisfies GridColumn,
      ]
    : []),
])

function onAction(event: GridActionEvent): void {
  if (event.id !== 'open') return

  emit('open', (event.row as RecordValues)[props.model.keys.id] as number)
}
</script>

<template>
  <DataGrid
    :columns="columns"
    :rows="rows"
    :direction="direction"
    :filter-field="filterField"
    :filter-text="filterText"
    :page-size="25"
    :pager-labels="pagerLabels"
    :empty-text="t('crud.empty')"
    :label="t('crud.list', { area: areaName(model.area) })"
    :expandable="expandable"
    :state-key="stateKey"
    :expand-labels="expandLabels"
    :row-key="model.keys.id"
    :group-by="shape?.groupBy"
    :group-empty-text="shape ? t(shape.emptyGroupKey) : undefined"
    @action="onAction"
    @expand="(event) => emit('expand', event)"
    @visible-rows="(count) => emit('visible', count)"
  >
    <template #summary="{ row }">
      <RecordSummary
        :model="model"
        :row="row as RecordValues"
        @open="(steps) => emit('glimpse', steps)"
      />
    </template>
  </DataGrid>
</template>
