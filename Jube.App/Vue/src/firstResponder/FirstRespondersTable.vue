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
import { computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { Play, Siren } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import EmptyState from '../components/EmptyState.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import {
  firstResponderApi,
  firstResponderKey,
  listRefetchInterval,
  type FirstResponderInstance,
} from './firstResponderApi'
import { instanceColumns } from './firstResponderListGrid'

const emit = defineEmits<{
  open: [guid: string]
  start: []
  shown: [count: number]
}>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const instances = useQuery({
  queryKey: firstResponderKey,
  queryFn: () => firstResponderApi.list(),
  refetchInterval: (query) => listRefetchInterval(query.state.data),
  retry: false,
})

const rows = computed(() => instances.data.value ?? [])

const columns = computed(() =>
  instanceColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
  }),
)

watch(
  () => (instances.data.value ? rows.value.length : undefined),
  (count) => {
    if (count !== undefined) emit('shown', count)
  },
  { immediate: true },
)

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as FirstResponderInstance).guid)
}
</script>

<template>
  <PanelCard :level="2" :flush="rows.length > 0">
    <template #icon>
      <Siren class="size-4" />
    </template>
    <template #actions>
      <FieldHelp :label="t('firstResponder.title')" :text="t('firstResponder.hint')" />
      <span class="badge badge-primary badge-sm font-mono tabular-nums">{{ rows.length }}</span>
      <button
        type="button"
        class="btn btn-sm btn-primary ms-auto"
        data-testid="first-responder-new"
        @click="emit('start')"
      >
        <Play class="size-4 rtl:-scale-x-100" aria-hidden="true" />
        {{ t('firstResponder.run') }}
      </button>
    </template>

    <ApiAlert v-if="instances.isError.value" key="failed" data-testid="first-responder-failed">
      {{ t('firstResponder.failed') }}
    </ApiAlert>
    <div
      v-else-if="instances.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="first-responder-empty">
      {{ t('firstResponder.none') }}
    </EmptyState>
    <div v-else key="table" class="min-w-0" data-testid="first-responder-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        :empty-text="t('firstResponder.none')"
        :label="t('firstResponder.title')"
        :expand-labels="expandLabels"
        row-key="guid"
        @action="onAction"
      />
    </div>
  </PanelCard>
</template>
