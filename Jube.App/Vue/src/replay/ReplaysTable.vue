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
import { computed, toRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { GitCompareArrows, History, Play, TriangleAlert } from 'lucide-vue-next'
import DataGrid from '../components/DataGrid.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import EmptyState from '../components/EmptyState.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { comparable, replayApi, replayKey } from './replayApi'
import { replayColumns } from './replayListGrid'
import { useBeatContext } from '../story/beatContext'

const emit = defineEmits<{
  open: [guid: string]
  start: []
  compare: [first: string, second: string]
  shown: [count: number]
}>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const replays = useQuery({
  queryKey: replayKey,
  queryFn: () => replayApi.list(),
  refetchInterval: 10_000,
  retry: false,
})

const rows = computed(() => replays.data.value ?? [])
const comparing = useBeatContext<{ selected: string[] }>('compareSelection', () => ({
  selected: [],
}))
const selected = toRef(comparing, 'selected')

const columns = computed(() =>
  replayColumns(
    {
      t,
      dateTime: (value) => format.dateTime(value),
      selected: () => selected.value,
      toggle: (guid, checked) => {
        selected.value = checked
          ? [...selected.value.filter((id) => id !== guid), guid]
          : selected.value.filter((id) => id !== guid)
      },
    },
    (guid) => emit('open', guid),
  ),
)

watch(
  () => (replays.data.value ? rows.value.length : undefined),
  (count) => {
    if (count !== undefined) emit('shown', count)
  },
  { immediate: true },
)

function compare(): void {
  if (comparable(selected.value)) emit('compare', selected.value[0]!, selected.value[1]!)
}
</script>

<template>
  <PanelCard :level="2" :flush="rows.length > 0">
    <template #icon>
      <History class="size-4" />
    </template>
    <template #actions>
      <FieldHelp
        :label="t('replay.title')"
        :text="`${t('replay.lede')}\n${t('replay.hint')}`"
        data-testid="replay-lede"
      />
      <span class="badge badge-primary badge-sm font-mono tabular-nums">{{ rows.length }}</span>
      <button
        v-if="rows.length > 0"
        type="button"
        class="btn btn-sm ms-auto"
        :disabled="!comparable(selected)"
        data-testid="replay-compare"
        @click="compare"
      >
        <GitCompareArrows class="size-4" aria-hidden="true" />
        {{ t('replay.compare') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :class="rows.length > 0 ? '' : 'ms-auto'"
        data-testid="replay-new"
        @click="emit('start')"
      >
        <Play class="size-4" aria-hidden="true" />
        {{ t('replay.start') }}
      </button>
    </template>

    <div v-if="replays.isError.value" key="failed" role="alert" class="alert alert-error">
      <TriangleAlert class="size-5" aria-hidden="true" />
      <span>{{ t('replay.failed') }}</span>
    </div>
    <div
      v-else-if="replays.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="replay-empty">
      {{ t('replay.none') }}
    </EmptyState>
    <div v-else key="table" class="min-w-0" data-testid="replay-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        :empty-text="t('replay.none')"
        :label="t('replay.title')"
        :expand-labels="expandLabels"
        row-key="guid"
      />
    </div>
  </PanelCard>
</template>
