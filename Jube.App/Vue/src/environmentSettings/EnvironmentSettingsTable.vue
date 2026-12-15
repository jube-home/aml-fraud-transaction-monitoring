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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { Search, SlidersHorizontal } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import EmptyState from '../components/EmptyState.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import {
  environmentInstancesKey,
  environmentSettingApi,
  environmentSettingsKey,
  instanceLabel,
  settingsRefreshInterval,
  type EnvironmentSetting,
} from './environmentSettingsApi'
import { settingColumns } from './environmentSettingsGrid'
import { viewStateFor } from '../story/viewState'

const props = defineProps<{ chosen: string }>()

const emit = defineEmits<{
  choose: [instance: string]
  open: [setting: { instance: string; key: string }]
  shown: [count: number]
}>()

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const instances = useQuery({
  queryKey: environmentInstancesKey,
  queryFn: () => environmentSettingApi.instances(),
  refetchInterval: settingsRefreshInterval,
  retry: false,
})

const kept = viewStateFor('list:environmentSettings')
const filterText = ref(kept.search)

watch(filterText, (text) => {
  kept.search = text
})

const instance = computed(() => {
  const list = instances.data.value ?? []

  return list.some((candidate) => candidate.instance === props.chosen)
    ? props.chosen
    : (list[0]?.instance ?? '')
})

const settings = useQuery({
  queryKey: computed(() => environmentSettingsKey(instance.value)),
  queryFn: () => environmentSettingApi.list(instance.value),
  refetchInterval: settingsRefreshInterval,
  retry: false,
  enabled: computed(() => instance.value !== ''),
})

const rows = computed(() => settings.data.value ?? [])
const direction = computed(() => directionFor(locale.value))
const columns = computed(() => settingColumns({ t }))

watch(
  () => (settings.data.value ? rows.value.length : undefined),
  (count) => {
    if (count !== undefined) emit('shown', count)
  },
  { immediate: true },
)

function onAction(event: GridActionEvent): void {
  if (event.id !== 'edit') return

  const row = event.row as EnvironmentSetting

  emit('open', { instance: row.instance, key: row.key })
}
</script>

<template>
  <PanelCard :level="2" flush>
    <template #icon>
      <SlidersHorizontal class="size-4" />
    </template>
    <template #actions>
      <FieldHelp :label="t('environmentSettings.title')" :text="t('environmentSettings.hint')" />
      <span class="badge badge-primary badge-sm font-mono tabular-nums">{{ rows.length }}</span>
      <label
        v-if="instance !== ''"
        key="instance"
        class="ms-auto flex max-w-full min-w-0 items-center gap-2 text-sm"
      >
        <span>{{ t('environmentSettings.instance') }}</span>
        <select
          class="select select-sm w-72 max-w-full min-w-0"
          :value="instance"
          data-testid="environment-settings-instance"
          @change="emit('choose', ($event.target as HTMLSelectElement).value)"
        >
          <option v-for="item in instances.data.value" :key="item.instance" :value="item.instance">
            {{ instanceLabel(item, t) }}
          </option>
        </select>
      </label>
      <label v-if="instance !== ''" key="filter" class="input input-sm w-64">
        <Search aria-hidden="true" class="size-4 shrink-0 opacity-70" />
        <input
          v-model="filterText"
          type="search"
          class="grow"
          :aria-label="t('environmentSettings.filter')"
          :placeholder="t('environmentSettings.filter')"
          data-testid="environment-settings-filter"
        />
      </label>
    </template>

    <ApiAlert
      v-if="instances.isError.value || settings.isError.value"
      key="failed"
      class="m-3 text-sm"
      data-testid="environment-settings-failed"
    >
      {{ t('environmentSettings.failed') }}
    </ApiAlert>
    <div
      v-else-if="instances.isPending.value"
      key="pending"
      class="flex flex-col gap-3 p-3"
      role="status"
    >
      <span class="sr-only">{{ t('environmentSettings.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <EmptyState
      v-else-if="(instances.data.value ?? []).length === 0"
      key="empty"
      data-testid="environment-settings-empty"
    >
      {{ t('environmentSettings.none') }}
    </EmptyState>
    <div v-else key="content" class="min-w-0" data-testid="environment-settings-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        filter-field="key"
        :filter-text="filterText"
        :empty-text="t('environmentSettings.none')"
        :label="t('environmentSettings.title')"
        :expand-labels="expandLabels"
        row-key="key"
        @action="onAction"
      />
    </div>
  </PanelCard>
</template>
