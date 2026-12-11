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
import { Search, Server, SlidersHorizontal } from 'lucide-vue-next'
import { RouterLink } from 'vue-router'
import { meQueryOptions } from '../auth/me'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { directionFor } from '../i18n'
import {
  askJoobySettingsApi,
  groupByCategory,
  matchesFilter,
  settingsKey,
  type AskJoobySetting,
} from './askJoobySettingsApi'
import { settingColumns } from './askJoobySettingsGrid'
import { viewStateFor } from '../story/viewState'

const emit = defineEmits<{ open: [key: string] }>()

const { t, locale } = useI18n()

const me = useQuery(meQueryOptions)

const loaded = useQuery({
  queryKey: settingsKey(),
  queryFn: () => askJoobySettingsApi.list(),
  retry: false,
})

const kept = viewStateFor('list:askJoobySettings')
const filterText = ref(kept.search)

watch(filterText, (text) => {
  kept.search = text
})

const landlord = computed(() => me.data.value?.landlord === true)
const canWrite = computed(() => loaded.data.value?.canWrite === true)
const direction = computed(() => directionFor(locale.value))
const columns = computed(() => settingColumns({ t, canWrite: canWrite.value }))

const help = computed(
  () =>
    `${t('askJoobySettings.hint')}\n${t('askJoobySettings.takesEffect', {
      seconds: loaded.data.value?.cacheSeconds ?? 30,
    })}`,
)

const rows = computed(() =>
  groupByCategory(loaded.data.value?.settings ?? []).flatMap((group) => {
    const category = t(`askJoobySettings.categories.${group.category}`)

    return group.items
      .filter((setting) => matchesFilter(setting, filterText.value, category))
      .map((setting) => ({
        ...setting,
        category,
        shown: setting.effectiveValue ?? t('askJoobySettings.notSet'),
      }))
  }),
)

function onAction(event: GridActionEvent): void {
  if (event.id === 'edit') emit('open', (event.row as AskJoobySetting).key)
}
</script>

<template>
  <PanelCard :level="2" flush data-testid="settings-card">
    <template #icon>
      <SlidersHorizontal class="size-4" />
    </template>
    <template #actions>
      <FieldHelp :label="t('askJoobySettings.title')" :text="help" />
      <span
        class="badge badge-sm badge-primary font-mono tabular-nums"
        data-testid="settings-count"
        >{{ rows.length }}</span
      >
      <RouterLink
        v-if="landlord"
        key="environment"
        :to="{ name: 'adminEnvironmentSettings' }"
        class="btn btn-ghost btn-sm ms-auto"
        data-testid="settings-environment-link"
      >
        <Server class="size-4" aria-hidden="true" />
        {{ t('nav.adminEnvironmentSettings') }}
      </RouterLink>
      <label key="filter" class="input input-sm w-64 max-w-full" :class="{ 'ms-auto': !landlord }">
        <Search aria-hidden="true" class="size-4 shrink-0 opacity-70" />
        <input
          v-model="filterText"
          type="search"
          class="grow"
          :aria-label="t('askJoobySettings.filter')"
          :placeholder="t('askJoobySettings.filter')"
          data-testid="settings-filter"
        />
      </label>
    </template>

    <ApiAlert
      v-if="loaded.isError.value"
      key="failed"
      class="m-3 text-sm"
      data-testid="settings-failed"
    >
      {{ t('askJoobySettings.failed') }}
    </ApiAlert>
    <div
      v-else-if="loaded.isPending.value"
      key="pending"
      class="flex flex-col gap-3 p-3"
      role="status"
      data-testid="settings-list-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <div v-else key="content" class="min-w-0" data-testid="settings-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        group-by="category"
        :empty-text="t('askJoobySettings.noMatch')"
        :label="t('askJoobySettings.title')"
        row-key="key"
        :row-test-id="(row) => `settings-row-${(row as AskJoobySetting).key}`"
        @action="onAction"
      />
    </div>
  </PanelCard>
</template>
