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
import { useQueries, useQuery } from '@tanstack/vue-query'
import { ListTodo } from 'lucide-vue-next'
import DataGrid from '../../components/DataGrid.vue'
import type { GridActionEvent, GridColumn } from '../../components/dataGridTypes'
import PanelCard from '../../components/PanelCard.vue'
import { useFormat } from '../../composables/useFormat'
import { usePagerLabels } from '../../composables/usePagerLabels'
import { directionFor } from '../../i18n'
import { definitionLabel } from '../definitionName'
import { processApi, processListKey, processVersionsKey, statusPending } from '../processApi'

const emit = defineEmits<{ open: [definitionId: number, versionId: number | undefined] }>()

interface WaitingRow {
  id: number
  name: string
  definitionKey: string
  kindLabel: string
  version: string
  submitted: string
  versionId: number | undefined
}

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const pagerLabels = usePagerLabels()
const direction = computed(() => directionFor(locale.value))

const definitions = useQuery({
  queryKey: processListKey,
  queryFn: () => processApi.list(),
  staleTime: 10_000,
  retry: false,
})

const waiting = computed(() =>
  (Array.isArray(definitions.data.value) ? definitions.data.value : []).filter(
    (definition) => definition.latestStatus === statusPending,
  ),
)

const versions = useQueries({
  queries: computed(() =>
    waiting.value.map((definition) => ({
      queryKey: processVersionsKey(definition.id),
      queryFn: () => processApi.versions(definition.id),
      retry: false,
      staleTime: 10_000,
    })),
  ),
})

const rows = computed<WaitingRow[]>(() =>
  waiting.value.map((definition, index) => {
    const found = versions.value[index]?.data
    const pending = (Array.isArray(found) ? found : []).find(
      (version) => version.status === statusPending,
    )

    return {
      id: definition.id,
      name: definitionLabel(definition.name, definition.definitionKey),
      definitionKey: definition.definitionKey,
      kindLabel: t(`process.kinds.${definition.kind}`),
      version: t('process.versionLabel', { version: definition.latestVersionNumber }),
      submitted: [
        pending?.submittedUser ?? '',
        pending?.submittedDate ? dateTime(pending.submittedDate) : '',
      ]
        .filter((part) => part !== '')
        .join(', '),
      versionId: pending?.id,
    }
  }),
)

function nameCell(row: object): HTMLElement {
  const item = row as WaitingRow
  const button = document.createElement('button')
  const name = document.createElement('span')
  const key = document.createElement('span')

  button.type = 'button'
  button.className = 'flex cursor-pointer flex-col items-start py-0.5 text-start leading-tight'
  button.dataset.testid = `process-waiting-open-${item.id}`
  name.className = 'link link-primary font-medium'
  name.textContent = item.name
  key.className = 'font-mono text-xs text-base-content/70'
  key.textContent = item.definitionKey
  button.append(name, key)
  button.addEventListener('click', () => emit('open', item.id, item.versionId))

  return button
}

const columns = computed<GridColumn[]>(() => [
  { field: 'name', title: t('process.name'), minWidth: 260, draw: nameCell },
  { field: 'kindLabel', title: t('process.kind'), width: 160 },
  { field: 'version', title: t('process.version'), width: 120, mono: true },
  { field: 'submitted', title: t('process.submittedBy'), minWidth: 240 },
  {
    field: '',
    title: t('process.actions'),
    hiddenTitle: t('process.actions'),
    width: 120,
    pinned: true,
    actions: () => [{ id: 'review', label: t('models.waiting.review') }],
  },
])

function onAction(event: GridActionEvent): void {
  const item = event.row as WaitingRow

  emit('open', item.id, item.versionId)
}
</script>

<template>
  <PanelCard
    v-if="rows.length > 0"
    :title="t('process.statuses.2')"
    compact
    :level="2"
    data-testid="process-waiting"
  >
    <template #icon>
      <ListTodo class="size-4" />
    </template>
    <template #actions>
      <span
        class="badge badge-warning badge-sm font-mono tabular-nums"
        data-testid="process-waiting-count"
        >{{ rows.length }}</span
      >
    </template>
    <DataGrid
      auto-height
      :columns="columns"
      :rows="rows"
      :direction="direction"
      :page-size="10"
      :page-sizes="[10, 25, 50]"
      :pager-labels="pagerLabels"
      :empty-text="t('process.none')"
      :label="t('process.statuses.2')"
      row-key="id"
      @action="onAction"
    />
  </PanelCard>
</template>
