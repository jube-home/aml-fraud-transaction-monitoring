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
import { computed, toRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'
import { useInfiniteQuery } from '@tanstack/vue-query'
import { SlidersHorizontal } from 'lucide-vue-next'
import LoadMoreButton from '../../components/LoadMoreButton.vue'
import DataGrid from '../../components/DataGrid.vue'
import type { GridActionEvent, GridColumn } from '../../components/dataGridTypes'
import { usePagerLabels } from '../../composables/usePagerLabels'
import { directionFor } from '../../i18n'
import { useBeatBack } from '../../story/beatBack'
import { definitionLabel } from '../definitionName'
import { instanceColumns, instanceRow } from '../instanceGrid'
import type { ProcessDefinition } from '../processApi'
import {
  defaultFilters,
  requestOf,
  searchApi,
  searchKey,
  searchLink,
  type SearchRow,
  type SearchState,
} from '../searchApi'
import { useBeatContext } from '../../story/beatContext'

const props = defineProps<{ definition: ProcessDefinition }>()

const emit = defineEmits<{ open: [instanceId: number]; back: [] }>()

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()
const direction = computed(() => directionFor(locale.value))

useBeatBack(() => ({
  label: definitionLabel(props.definition.name, props.definition.definitionKey),
  testid: 'process-instances-back',
  run: () => emit('back'),
}))

const states: SearchState[] = ['running', 'completed', 'all']
const kept = useBeatContext<{ state: SearchState }>('instanceFilters', () => ({ state: 'running' }))
const state = toRef(kept, 'state')

const filters = computed(() => ({
  ...defaultFilters,
  state: state.value,
  definitionKey: props.definition.definitionKey,
}))

const result = useInfiniteQuery({
  queryKey: computed(
    () => [...searchKey, 'story', props.definition.definitionKey, state.value] as const,
  ),
  queryFn: ({ pageParam }) => searchApi.search(requestOf(filters.value, pageParam || undefined)),
  initialPageParam: '',
  getNextPageParam: (last) => last.nextCursor ?? undefined,
  staleTime: 0,
  retry: false,
})

const first = computed(() => result.data.value?.pages[0])

const counts = computed(() => {
  const byState = new Map((first.value?.byState ?? []).map((facet) => [facet.name, facet.count]))
  const running = byState.get('RUNNING') ?? 0
  const completed = (byState.get('COMPLETED') ?? 0) + (byState.get('CANCELLED') ?? 0)

  return { running, completed, all: running + completed }
})

const context = computed(() => ({ t, locale: locale.value }))

const rows = computed(() =>
  (result.data.value?.pages ?? [])
    .flatMap((page) => page.rows)
    .map((row) => instanceRow(row, context.value)),
)

const columns = computed<GridColumn[]>(() => instanceColumns(context.value))

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as SearchRow).instanceId)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="process-instances-beat">
    <div class="flex flex-wrap items-center gap-3">
      <div class="join" role="group" :aria-label="t('processSearch.stateGroup')">
        <button
          v-for="candidate in states"
          :key="candidate"
          type="button"
          class="btn btn-sm join-item"
          :class="{ 'btn-active btn-primary': state === candidate }"
          :aria-pressed="state === candidate"
          :data-testid="`process-instances-state-${candidate}`"
          @click="state = candidate"
        >
          {{ t(`processSearch.state.${candidate}`) }}
          <span class="badge badge-ghost badge-xs font-mono tabular-nums">{{
            counts[candidate]
          }}</span>
        </button>
      </div>
      <RouterLink
        class="btn btn-sm ms-auto"
        :to="searchLink({ state, definitionKey: definition.definitionKey })"
        data-testid="process-instances-search"
      >
        <SlidersHorizontal class="size-4" aria-hidden="true" />
        {{ t('processSearch.search') }}
      </RouterLink>
    </div>

    <p v-if="result.isError.value" key="failed" role="alert" class="alert alert-error">
      {{ t('processSearch.failed') }}
    </p>
    <div
      v-else-if="result.isPending.value"
      key="loading"
      class="skeleton h-48 w-full"
      role="status"
      :aria-label="t('crud.loading')"
    ></div>
    <div v-else key="grid" class="flex min-w-0 flex-col gap-2">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :page-size="25"
        :pager-labels="pagerLabels"
        :empty-text="t('processSearch.none')"
        :label="t('nav.adminProcessInstances')"
        row-key="instanceId"
        @action="onAction"
      />
      <LoadMoreButton
        v-if="result.hasNextPage.value"
        :label="t('processSearch.loadMore')"
        :busy="result.isFetchingNextPage.value"
        testid="process-instances-more"
        @more="result.fetchNextPage()"
      />
    </div>
  </div>
</template>
