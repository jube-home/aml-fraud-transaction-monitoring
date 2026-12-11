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
import { KeyRound } from 'lucide-vue-next'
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
  archiveKeysApi,
  archiveKeysListKey,
  archiveKeyStatuses,
  filterFields,
  listLimit,
  listRefetchInterval,
  statusLabelKey,
  type ArchiveKeyReindex,
} from './archiveKeysApi'
import { fieldColumns } from './archiveKeysGrid'

const props = defineProps<{ modelGuid: string }>()

const emit = defineEmits<{ open: [guid: string] }>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const fields = useQuery({
  queryKey: archiveKeysListKey(),
  queryFn: () => archiveKeysApi.list(),
  refetchInterval: (query) => listRefetchInterval(query.state.data),
  retry: false,
})

const status = ref(0)
const all = computed(() => fields.data.value ?? [])
const rows = computed(() => filterFields(all.value, status.value, props.modelGuid))

const columns = computed(() =>
  fieldColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
    percent: (value) => format.percent(value),
  }),
)

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as ArchiveKeyReindex).guid)
}
</script>

<template>
  <PanelCard :title="t('archiveKeys.fields.title')" :level="2" :flush="rows.length > 0">
    <template #icon>
      <KeyRound class="size-4" />
    </template>
    <template #actions>
      <FieldHelp :label="t('archiveKeys.fields.title')" :text="t('archiveKeys.fields.hint')" />
      <span
        class="badge badge-primary badge-sm font-mono tabular-nums"
        data-testid="archive-keys-count"
        >{{ rows.length }}</span
      >
      <label class="flex items-center gap-2 text-sm">
        <span>{{ t('archiveKeys.columns.status') }}</span>
        <select
          v-model.number="status"
          class="select select-sm w-44"
          data-testid="archive-keys-filter-status"
        >
          <option :value="0">{{ t('archiveKeys.fields.all') }}</option>
          <option v-for="id in archiveKeyStatuses" :key="id" :value="id">
            {{ t(statusLabelKey(id)) }}
          </option>
        </select>
      </label>
    </template>

    <ApiAlert v-if="fields.isError.value" key="failed" data-testid="archive-keys-failed">
      {{ t('archiveKeys.fields.failed') }}
    </ApiAlert>
    <div v-else-if="fields.isPending.value" key="loading" class="flex flex-col gap-3" role="status">
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="archive-keys-empty">
      {{ t('archiveKeys.fields.none') }}
    </EmptyState>
    <div v-else key="table" class="min-w-0" data-testid="archive-keys-table">
      <p
        v-if="all.length >= listLimit"
        class="px-4 pt-3 text-sm text-base-content/70"
        data-testid="archive-keys-capped"
      >
        {{ t('archiveKeys.fields.capped', { count: format.number(listLimit) }) }}
      </p>
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        :empty-text="t('archiveKeys.fields.none')"
        :label="t('archiveKeys.fields.title')"
        :expand-labels="expandLabels"
        row-key="guid"
        @action="onAction"
      />
    </div>
  </PanelCard>
</template>
