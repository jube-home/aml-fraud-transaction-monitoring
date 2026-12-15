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
import { Gauge, Plus } from 'lucide-vue-next'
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
import { profileColumns } from './modelBenchmarkGrid'
import { modelBenchmarkApi, profilesKey, type ModelProfile } from './modelBenchmarkApi'

const emit = defineEmits<{ open: [guid: string]; create: []; shown: [count: number] }>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const profiles = useQuery({
  queryKey: profilesKey,
  queryFn: () => modelBenchmarkApi.profiles(),
  retry: false,
})

const rows = computed(() => profiles.data.value ?? [])

const columns = computed(() =>
  profileColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
    percent: (value) => format.percent(value),
  }),
)

watch(
  () => (profiles.data.value ? rows.value.length : undefined),
  (count) => {
    if (count !== undefined) emit('shown', count)
  },
  { immediate: true },
)

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as ModelProfile).guid)
}
</script>

<template>
  <PanelCard :level="2" :flush="rows.length > 0">
    <template #icon>
      <Gauge class="size-4" />
    </template>
    <template #actions>
      <FieldHelp :label="t('askJoobyBenchmark.title')" :text="t('askJoobyBenchmark.hint')" />
      <span class="badge badge-primary badge-sm font-mono tabular-nums">{{ rows.length }}</span>
      <button
        type="button"
        class="btn btn-sm btn-primary ms-auto"
        data-testid="model-profile-new"
        @click="emit('create')"
      >
        <Plus class="size-4" aria-hidden="true" />
        {{ t('crud.new') }}
      </button>
    </template>

    <ApiAlert v-if="profiles.isError.value" key="failed" data-testid="model-profiles-failed">
      {{ t('askJoobyBenchmark.failed') }}
    </ApiAlert>
    <div
      v-else-if="profiles.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="model-profiles-empty">
      {{ t('askJoobyBenchmark.none') }}
    </EmptyState>
    <div v-else key="table" class="min-w-0" data-testid="model-profiles-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        :empty-text="t('askJoobyBenchmark.none')"
        :label="t('askJoobyBenchmark.title')"
        :expand-labels="expandLabels"
        row-key="guid"
        @action="onAction"
      />
    </div>
  </PanelCard>
</template>
