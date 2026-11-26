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
import { useRouter } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { ChevronLeft, ChevronRight, Filter, ListFilter, MessagesSquare, X } from 'lucide-vue-next'
import { meQueryOptions } from '../auth/me'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import FieldHelp from '../components/FieldHelp.vue'
import GridRowSummary from '../components/GridRowSummary.vue'
import PanelCard from '../components/PanelCard.vue'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import {
  conversationColumns,
  conversationFacts,
  conversationStats,
  type ConversationGridContext,
  type ConversationsView,
} from './conversationGrid'
import {
  conversationOrigins,
  conversationSearchApi,
  conversationsKey,
  conversationStates,
  emptyFilter,
  type ConversationFilter,
  type ConversationRow,
} from './conversationSearchApi'
import { encodeConversationAddress } from './conversationStoryPath'

const view = defineModel<ConversationsView>('view', { required: true })

const emit = defineEmits<{
  open: [conversationId: number]
  shown: [count: number]
}>()

const { t, locale } = useI18n()
const router = useRouter()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()
const me = useQuery(meQueryOptions)

const landlord = computed(() => me.data.value?.landlord === true)
const direction = computed(() => directionFor(locale.value))

const draft = ref<ConversationFilter>({ ...view.value.applied })
const applied = computed(() => view.value.applied)
const cursors = computed(() => view.value.cursors)
const cursor = computed(() => cursors.value[cursors.value.length - 1] ?? null)

const loaded = useQuery({
  queryKey: computed(() => conversationsKey(applied.value, cursor.value)),
  queryFn: () => conversationSearchApi.list(applied.value, cursor.value),
  retry: false,
})

const rows = computed<ConversationRow[]>(() => loaded.data.value?.rows ?? [])

watch(
  () => (loaded.data.value ? rows.value.length : undefined),
  (count) => {
    if (count !== undefined) emit('shown', count)
  },
  { immediate: true },
)

function apply(): void {
  view.value = { applied: { ...draft.value }, cursors: [null] }
}

function clear(): void {
  draft.value = { ...emptyFilter }
  apply()
}

function older(): void {
  const next = loaded.data.value?.nextAfterId

  if (next !== null && next !== undefined)
    view.value = { ...view.value, cursors: [...cursors.value, next] }
}

function newer(): void {
  if (cursors.value.length > 1) view.value = { ...view.value, cursors: cursors.value.slice(0, -1) }
}

function when(value: string | null): string {
  if (value === null) return ''

  const date = new Date(value.endsWith('Z') ? value : `${value}Z`)

  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat(locale.value, {
        year: 'numeric',
        month: 'short',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
      }).format(date)
}

const context = computed<ConversationGridContext>(() => ({
  t,
  landlord: landlord.value,
  when,
  href: (conversationId) =>
    router.resolve({
      name: 'adminAskJoobyConversations',
      query: { path: encodeConversationAddress(conversationId) },
    }).href,
  open: (conversationId) => emit('open', conversationId),
}))

const columns = computed(() => conversationColumns(context.value))

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as ConversationRow).id)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="conversations-list">
    <PanelCard :title="t('payloadGrid.filters')" :level="2" compact>
      <template #icon>
        <ListFilter class="size-4" />
      </template>
      <form
        class="flex flex-wrap items-end gap-3"
        data-testid="conversations-filters"
        @submit.prevent="apply"
      >
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.text') }}</span>
          <input
            v-model="draft.text"
            type="search"
            maxlength="200"
            class="input input-sm w-64"
            data-testid="conversations-filter-text"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.user') }}</span>
          <input
            v-model="draft.user"
            type="text"
            class="input input-sm w-40"
            data-testid="conversations-filter-user"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.origin') }}</span>
          <select
            v-model="draft.origin"
            class="select select-sm w-44"
            data-testid="conversations-filter-origin"
          >
            <option value="">{{ t('askJoobyConversations.filters.any') }}</option>
            <option v-for="origin in conversationOrigins" :key="origin" :value="origin">
              {{ t(`askJoobyConversations.origins.${origin}`) }}
            </option>
          </select>
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.state') }}</span>
          <select
            v-model="draft.state"
            class="select select-sm w-36"
            data-testid="conversations-filter-state"
          >
            <option v-for="state in conversationStates" :key="state" :value="state">
              {{ t(`askJoobyConversations.states.${state}`) }}
            </option>
          </select>
        </label>
        <label v-if="landlord" class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.tenant') }}</span>
          <input
            v-model="draft.tenant"
            type="text"
            inputmode="numeric"
            class="input input-sm w-28"
            data-testid="conversations-filter-tenant"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.from') }}</span>
          <input
            v-model="draft.from"
            type="datetime-local"
            class="input input-sm"
            data-testid="conversations-filter-from"
          />
        </label>
        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.to') }}</span>
          <input
            v-model="draft.to"
            type="datetime-local"
            class="input input-sm"
            data-testid="conversations-filter-to"
          />
        </label>
        <label class="label cursor-pointer gap-2 text-sm">
          <input
            v-model="draft.flagged"
            type="checkbox"
            class="checkbox checkbox-sm"
            data-testid="conversations-filter-flagged"
          />
          {{ t('askJoobyConversations.filters.flagged') }}
        </label>
        <label class="label cursor-pointer gap-2 text-sm">
          <input
            v-model="draft.guardRejected"
            type="checkbox"
            class="checkbox checkbox-sm"
            data-testid="conversations-filter-guard"
          />
          {{ t('askJoobyConversations.filters.guard') }}
        </label>
        <button type="submit" class="btn btn-sm btn-primary" data-testid="conversations-apply">
          <Filter class="size-4" aria-hidden="true" />
          {{ t('askJoobyConversations.filters.apply') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          data-testid="conversations-clear"
          @click="clear"
        >
          <X class="size-4" aria-hidden="true" />
          {{ t('askJoobyConversations.filters.clear') }}
        </button>
      </form>
    </PanelCard>

    <p
      v-if="loaded.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="conversations-failed"
    >
      {{ t('askJoobyConversations.failed') }}
    </p>

    <div
      v-else-if="loaded.isLoading.value"
      key="loading"
      class="skeleton h-64 w-full"
      role="status"
      :aria-label="t('crud.loading')"
      data-testid="conversations-list-loading"
    ></div>

    <PanelCard
      v-else-if="loaded.data.value"
      key="list"
      :title="t('askJoobyConversations.title')"
      :level="2"
      flush
    >
      <template #icon>
        <MessagesSquare class="size-4" />
      </template>
      <template #actions>
        <FieldHelp
          :label="t('askJoobyConversations.title')"
          :text="t('askJoobyConversations.hint')"
        />
        <span class="badge badge-sm font-mono tabular-nums">{{ rows.length }}</span>
      </template>

      <p
        v-if="rows.length === 0"
        key="empty"
        class="p-3 text-sm text-base-content/70"
        data-testid="conversations-empty"
      >
        {{ t('askJoobyConversations.empty') }}
      </p>

      <div v-else key="table" class="max-w-full min-w-0" data-testid="conversations-table">
        <DataGrid
          :columns="columns"
          :rows="rows"
          :direction="direction"
          :pager-labels="pagerLabels"
          :empty-text="t('askJoobyConversations.empty')"
          :label="t('askJoobyConversations.title')"
          :expand-labels="expandLabels"
          auto-height
          row-key="id"
          @action="onAction"
        >
          <template #summary="{ row }">
            <GridRowSummary
              v-if="row"
              :stats="conversationStats(row as ConversationRow, context)"
              :facts="conversationFacts(row as ConversationRow, context)"
              :testid="`conversations-summary-${(row as ConversationRow).id}`"
            />
          </template>
        </DataGrid>
      </div>

      <div class="flex flex-wrap justify-end gap-2 border-t border-base-300 px-2 pt-2">
        <button
          type="button"
          class="btn btn-sm"
          :disabled="cursors.length < 2"
          data-testid="conversations-newer"
          @click="newer"
        >
          <ChevronLeft class="size-4 rtl:rotate-180" aria-hidden="true" />
          {{ t('askJoobyConversations.newer') }}
        </button>
        <button
          type="button"
          class="btn btn-sm"
          :disabled="!loaded.data.value.hasMore"
          data-testid="conversations-older"
          @click="older"
        >
          {{ t('askJoobyConversations.older') }}
          <ChevronRight class="size-4 rtl:rotate-180" aria-hidden="true" />
        </button>
      </div>
    </PanelCard>
  </div>
</template>
