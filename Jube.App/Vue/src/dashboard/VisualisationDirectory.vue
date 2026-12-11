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
import { Plus, RefreshCw, Search } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import { ApiError } from '../api/useApi'
import { queryKeys } from '../api/queryKeys'
import { directionFor } from '../i18n'
import DataGrid from '../components/DataGrid.vue'
import DefaultProvisionButton from '../defaults/DefaultProvisionButton.vue'
import type { GridActionEvent, GridColumn } from '../components/dataGridTypes'
import { useFormat } from '../composables/useFormat'
import { usePagerLabels } from '../composables/usePagerLabels'
import { dashboardApi } from './api'
import { listedEntries, type EditTarget } from './url'

const emit = defineEmits<{ open: [guid: string, inactive: boolean]; edit: [target: EditTarget] }>()

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const pagerLabels = usePagerLabels()

const search = ref('')
const includeInactive = ref(false)

const me = useQuery(meQueryOptions)
const canCreate = computed(() => hasPermission(me.data.value, 31))
const direction = computed(() => directionFor(locale.value))

const directory = useQuery({
  queryKey: queryKeys.visualisationDirectory(),
  queryFn: () => dashboardApi.directory(),
  retry: false,
})

const everything = useQuery({
  queryKey: queryKeys.visualisationAll(),
  queryFn: () => dashboardApi.all(),
  enabled: includeInactive,
  retry: false,
})

const summary = useQuery({
  queryKey: queryKeys.visualisationSummary(),
  queryFn: () => dashboardApi.summary(),
  retry: false,
})

const windowDays = computed(() => summary.data.value?.[0]?.windowDays ?? 30)

const rows = computed(() =>
  [
    ...listedEntries(directory.data.value ?? []).map((entry) => ({ ...entry, active: true })),
    ...(includeInactive.value
      ? listedEntries(everything.data.value ?? []).filter((entry) => !entry.active)
      : []),
  ].map((entry) => {
    const found = summary.data.value?.find((candidate) => candidate.registryId === entry.id)

    return {
      ...entry,
      tiles: found?.datasourceCount,
      parameters: found?.parameterCount,
      lastRun: found?.lastExecutionDate ?? null,
      failed: found?.failuresInWindow,
    }
  }),
)

const forbidden = computed(
  () => directory.error.value instanceof ApiError && directory.error.value.kind === 'forbidden',
)

const shown = computed(() => {
  const needle = search.value.trim().toLowerCase()

  return needle === ''
    ? rows.value.length
    : rows.value.filter((row) => (row.name ?? '').toLowerCase().includes(needle)).length
})

function failedCell(row: object): Element {
  const failed = (row as { failed?: number }).failed ?? 0
  const element = document.createElement('span')

  if (failed > 0) {
    element.className = 'badge badge-sm badge-error'
    element.textContent = String(failed)
  }

  return element
}

const columns = computed<GridColumn[]>(() => [
  { field: 'name', title: t('visualisation.directory.col.name'), minWidth: 220 },
  {
    field: 'tiles',
    title: t('visualisation.directory.col.tiles'),
    mono: true,
    align: 'end',
    width: 100,
    type: 'number',
  },
  {
    field: 'parameters',
    title: t('visualisation.directory.col.parameters'),
    mono: true,
    align: 'end',
    width: 130,
    type: 'number',
  },
  {
    field: 'lastRun',
    title: t('visualisation.directory.col.lastRun'),
    mono: true,
    width: 180,
    type: 'date',
    format: (value) => (value ? dateTime(String(value)) : ''),
  },
  {
    field: 'active',
    title: t('models.col.status'),
    width: 130,
    badge: (value) =>
      value === false
        ? { label: t('models.inactive'), tone: 'warning' }
        : { label: t('models.active'), tone: 'success' },
  },
  {
    field: 'failed',
    title: t('visualisation.directory.col.failed'),
    align: 'end',
    width: 110,
    draw: failedCell,
  },
  {
    field: '',
    title: t('crud.actions'),
    width: 110,
    pinned: true,
    actions: () => [{ id: 'open', label: t('visualisation.directory.open') }],
  },
])

function onAction(event: GridActionEvent): void {
  if (event.id !== 'open') return

  const row = event.row as { guid: string; active: boolean }

  emit('open', row.guid, !row.active)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="visualisation-directory">
    <div class="flex flex-wrap items-center gap-3">
      <label class="input input-sm w-full max-w-xs">
        <Search class="size-4 opacity-60" aria-hidden="true" />
        <input
          v-model="search"
          type="search"
          :placeholder="t('visualisation.directory.searchPlaceholder')"
          :aria-label="t('visualisation.directory.search')"
          data-testid="directory-search"
        />
      </label>
      <span
        v-if="directory.isSuccess.value && search.trim() !== ''"
        key="count"
        class="badge badge-sm badge-neutral font-mono"
        data-testid="directory-count"
        >{{ t('visualisation.directory.count', { count: shown }) }}</span
      >
      <label v-if="canCreate" class="label cursor-pointer gap-2 text-sm">
        <input
          v-model="includeInactive"
          type="checkbox"
          class="toggle toggle-sm"
          data-testid="directory-include-inactive"
        />
        {{ t('visualisation.directory.includeInactive') }}
      </label>
      <button
        type="button"
        class="btn btn-sm ms-auto"
        :disabled="directory.isFetching.value"
        data-testid="directory-refresh"
        @click="directory.refetch()"
      >
        <RefreshCw aria-hidden="true" class="size-4" />
        {{ t('visualisation.refresh') }}
      </button>
      <DefaultProvisionButton :area-id="1" />
      <button
        v-if="canCreate"
        type="button"
        class="btn btn-sm btn-primary"
        data-testid="directory-new"
        @click="emit('edit', { kind: 'new' })"
      >
        <Plus aria-hidden="true" class="size-4" />
        {{ t('visualisation.directory.new') }}
      </button>
    </div>

    <div v-if="directory.isPending.value" key="loading" class="skeleton h-40 w-full"></div>

    <div
      v-else-if="directory.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error items-start text-sm"
      data-testid="directory-failed"
    >
      <span>{{ forbidden ? t('visualisation.forbidden') : t('visualisation.loadFailed') }}</span>
      <button
        v-if="!forbidden"
        key="retry"
        type="button"
        class="btn btn-sm"
        data-testid="directory-retry"
        @click="directory.refetch()"
      >
        {{ t('visualisation.retry') }}
      </button>
    </div>

    <p
      v-else-if="rows.length === 0"
      key="empty"
      class="text-sm text-secondary"
      data-testid="directory-empty"
    >
      {{ t('visualisation.directory.empty') }}
    </p>

    <div v-else key="list" class="flex min-w-0 flex-col gap-3" data-testid="directory-list">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        filter-field="name"
        :filter-text="search"
        :sort="{ field: 'name', dir: 'asc' }"
        :page-size="25"
        :pager-labels="pagerLabels"
        :empty-text="t('visualisation.directory.noMatch')"
        :label="t('visualisation.directory.list')"
        row-key="guid"
        state-key="visualisation-directory"
        @action="onAction"
      />
      <p class="text-xs text-secondary" data-testid="directory-window-note">
        {{ t('visualisation.directory.windowNote', { days: windowDays }) }}
      </p>
    </div>
  </div>
</template>
