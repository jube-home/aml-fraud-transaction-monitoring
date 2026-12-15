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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { List, Search } from 'lucide-vue-next'
import { queryKeys } from '../api/queryKeys'
import { directionFor } from '../i18n'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { integrityApi } from './api'
import { dependencyRows } from './model'
import { entityKindLabel } from './labels'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent, GridBadge, GridColumn } from '../components/dataGridTypes'
import DependencyLinksDetail from './DependencyLinksDetail.vue'
import ProblemAlert from '../components/ProblemAlert.vue'
import PanelCard from '../components/PanelCard.vue'

const props = defineProps<{ modelId: number }>()

const emit = defineEmits<{ select: [id: string] }>()

const { t, te, locale } = useI18n()
const expandLabels = useGridExpandLabels()
const pagerLabels = usePagerLabels()

const direction = computed(() => directionFor(locale.value))
const search = ref('')

const graph = useQuery({
  queryKey: computed(() => queryKeys.integrityGraph(props.modelId)),
  queryFn: () => integrityApi.graph(props.modelId),
  retry: false,
})

const rows = computed(() => (graph.data.value ? dependencyRows(graph.data.value) : []))

function missingBadge(value: unknown): GridBadge {
  return (value as number) > 0
    ? { label: String(value), tone: 'error' }
    : { label: '0', tone: 'neutral' }
}

const columns = computed<GridColumn[]>(() => [
  {
    field: 'kind',
    title: t('integrity.deps.col.kind'),
    width: 190,
    format: (value) => entityKindLabel(t, te, String(value)),
  },
  { field: 'name', title: t('integrity.deps.col.entity'), minWidth: 200 },
  {
    field: 'active',
    title: t('integrity.deps.col.active'),
    width: 90,
    format: (value) => (value ? t('integrity.yes') : t('integrity.no')),
  },
  { field: 'usesCount', title: t('integrity.deps.col.uses'), align: 'end', mono: true, width: 90 },
  {
    field: 'usedByCount',
    title: t('integrity.deps.col.usedBy'),
    align: 'end',
    mono: true,
    width: 100,
  },
  {
    field: 'missingCount',
    title: t('integrity.deps.col.missing'),
    align: 'end',
    width: 140,
    badge: missingBadge,
  },
  {
    field: 'show',
    title: '',
    hiddenTitle: t('integrity.deps.col.actions'),
    width: 120,
    actions: () => [{ id: 'show', label: t('integrity.deps.show') }],
  },
])

function onAction(event: GridActionEvent): void {
  emit('select', (event.row as { id: string }).id)
}
</script>

<template>
  <PanelCard class="min-w-0" :level="2" :title="t('integrity.deps.entities')" flush>
    <template #icon>
      <List class="size-4" aria-hidden="true" />
    </template>
    <template #actions>
      <span class="badge badge-primary badge-sm font-mono tabular-nums">{{ rows.length }}</span>
      <label class="input input-sm ms-auto w-56">
        <Search aria-hidden="true" class="size-4 shrink-0 opacity-70" />
        <input
          v-model="search"
          type="search"
          class="grow"
          :aria-label="t('integrity.deps.filter')"
          :placeholder="t('crud.searchPlaceholder')"
          data-testid="dependency-filter"
        />
      </label>
    </template>
    <div class="flex min-w-0 flex-col" data-testid="dependency-entities">
      <ProblemAlert
        v-if="graph.isError.value"
        key="failed"
        :reasons="[t('integrity.deps.failed')]"
      />
      <DataGrid
        v-else
        key="grid"
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :empty-text="t('integrity.deps.none')"
        :label="t('integrity.deps.entities')"
        row-key="id"
        filter-field="name"
        :filter-text="search"
        :page-size="25"
        :page-sizes="[25, 50, 100, 200]"
        :pager-labels="pagerLabels"
        :expand-labels="expandLabels"
        @action="onAction"
      >
        <template #summary="{ id: rowId }">
          <DependencyLinksDetail
            :uses="rows.find((row) => row.id === rowId)?.uses ?? []"
            :used-by="rows.find((row) => row.id === rowId)?.usedBy ?? []"
          />
        </template>
      </DataGrid>
    </div>
  </PanelCard>
</template>
