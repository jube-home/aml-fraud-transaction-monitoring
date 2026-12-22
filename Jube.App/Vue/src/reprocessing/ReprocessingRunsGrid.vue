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
import DataGrid from '../components/DataGrid.vue'
import type {
  GridAction,
  GridActionEvent,
  GridColumn,
  GridExpandLabels,
} from '../components/dataGridTypes'
import ReprocessingRunRecord from './ReprocessingRunRecord.vue'
import { statusTone, unfinished } from './model'
import type { ReprocessingRun } from './types'

const props = defineProps<{ rows: ReprocessingRun[]; canStop: boolean }>()

const emit = defineEmits<{ stop: [id: number] }>()

const { t, locale } = useI18n()
const { dateTime, number } = useFormat()

const direction = computed(() => directionFor(locale.value))

const expandLabels = computed<GridExpandLabels>(() => ({
  expand: t('reprocessing.expand'),
  collapse: t('reprocessing.collapse'),
}))

const moment = (value: unknown) => (value ? dateTime(new Date(value as string)) : '')

const count = (field: string, title: string): GridColumn => ({
  field,
  title,
  align: 'end',
  mono: true,
  width: 100,
  format: (value) => (value === null || value === undefined ? '' : number(value as number)),
})

const date = (field: string, title: string): GridColumn => ({
  field,
  title,
  mono: true,
  width: 170,
  format: moment,
})

function actionsOf(row: object): GridAction[] {
  return props.canStop && unfinished((row as ReprocessingRun).statusId)
    ? [{ id: 'stop', label: t('reprocessing.stop') }]
    : []
}

const columns = computed<GridColumn[]>(() => [
  {
    field: 'statusId',
    title: t('reprocessing.column.status'),
    width: 140,
    badge: (value) => ({
      label: t(`reprocessing.status.${Number(value)}`),
      tone: statusTone(Number(value)),
    }),
  },
  date('createdDate', t('reprocessing.column.requested')),
  { field: 'createdUser', title: t('reprocessing.column.by'), width: 130 },
  date('startedDate', t('reprocessing.column.started')),
  date('referenceDate', t('reprocessing.column.reached')),
  count('availableCount', t('reprocessing.column.available')),
  count('sampledCount', t('reprocessing.column.sampled')),
  count('matchedCount', t('reprocessing.column.matched')),
  count('rewrittenCount', t('reprocessing.column.rewritten')),
  count('unchangedCount', t('reprocessing.column.unchanged')),
  count('errorCount', t('reprocessing.column.errors')),
  date('completedDate', t('reprocessing.column.completed')),
  {
    field: 'actions',
    title: '',
    hiddenTitle: t('reprocessing.column.actions'),
    width: 110,
    actions: actionsOf,
  },
])

function onAction(event: GridActionEvent): void {
  if (event.id === 'stop') emit('stop', (event.row as ReprocessingRun).id)
}
</script>

<template>
  <DataGrid
    :columns="columns"
    :rows="props.rows"
    :direction="direction"
    :expand-labels="expandLabels"
    :empty-text="t('reprocessing.empty')"
    :label="t('reprocessing.title')"
    row-key="id"
    @action="onAction"
  >
    <template #summary="{ row }">
      <ReprocessingRunRecord v-if="row" :run="row as ReprocessingRun" />
    </template>
  </DataGrid>
</template>
