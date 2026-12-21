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
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent, GridColumn, GridTone } from '../components/dataGridTypes'
import { directionFor } from '../i18n'
import { usePagerLabels } from '../composables/usePagerLabels'
import type { ColumnRole } from './state'
import type { IntrospectionColumn } from './types'

interface ColumnRow {
  ordinal: number
  name: string
  dataTypeName: string
  role: string
  explicit: boolean
  hidden: boolean
}

const props = defineProps<{
  columns: IntrospectionColumn[]
  roles: Map<string, ColumnRole>
  includeGrid?: boolean
  gridHidden?: string[]
  locked?: boolean
}>()

const emit = defineEmits<{ toggle: [name: string] }>()

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()

const direction = computed(() => directionFor(locale.value))

function roleLabel(role: ColumnRole | undefined): string {
  if (!role) return t('datasource.columns.unused')

  return role.explicit
    ? t('datasource.columns.chosen', { role: role.name })
    : t('datasource.columns.byPosition', { role: role.name })
}

const rows = computed<ColumnRow[]>(() =>
  [...props.columns]
    .sort((a, b) => a.ordinal - b.ordinal)
    .map((column) => {
      const role = props.roles.get(column.name)

      return {
        ordinal: column.ordinal,
        name: column.name,
        dataTypeName: column.dataTypeName,
        role: roleLabel(role),
        explicit: role?.explicit === true,
        hidden: props.gridHidden?.includes(column.name) === true,
      }
    }),
)

const tones = computed(
  () =>
    new Map<string, GridTone>(
      rows.value.map((row) => [row.role, row.explicit ? 'info' : 'neutral']),
    ),
)

const inGridColumn = computed<GridColumn>(() => ({
  field: 'hidden',
  title: t('datasource.columns.inGrid'),
  actions: (row) => [
    {
      id: 'inGrid',
      label: (row as ColumnRow).hidden
        ? t('datasource.columns.hidden')
        : t('datasource.columns.shown'),
      disabled: props.locked === true,
    },
  ],
}))

const gridColumns = computed<GridColumn[]>(() => [
  {
    field: 'ordinal',
    title: t('datasource.columns.ordinal'),
    type: 'number',
    mono: true,
    width: 64,
  },
  { field: 'name', title: t('datasource.columns.name'), mono: true },
  { field: 'dataTypeName', title: t('datasource.columns.type'), mono: true },
  {
    field: 'role',
    title: t('datasource.columns.role'),
    badge: (value) => ({
      label: String(value ?? ''),
      tone: tones.value.get(String(value ?? '')) ?? 'neutral',
    }),
  },
  ...(props.includeGrid ? [inGridColumn.value] : []),
])

function act(event: GridActionEvent): void {
  if (event.id === 'inGrid') emit('toggle', (event.row as ColumnRow).name)
}

function rowTestId(row: object): string {
  return `datasource-column-${(row as ColumnRow).ordinal}`
}
</script>

<template>
  <div data-testid="datasource-columns">
    <DataGrid
      :columns="gridColumns"
      :rows="rows"
      row-key="ordinal"
      :direction="direction"
      :empty-text="t('datasource.columns.empty')"
      :label="t('datasource.columns.title')"
      :page-size="25"
      :pager-labels="pagerLabels"
      :row-test-id="rowTestId"
      @action="act"
    />
  </div>
</template>
