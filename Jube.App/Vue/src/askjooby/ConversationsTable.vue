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
import { MessagesSquare } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import SearchCard from '../components/SearchCard.vue'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import CursorPager from '../components/CursorPager.vue'
import { directionFor } from '../i18n'
import {
  conversationColumns,
  type ConversationGridContext,
  type ConversationsView,
} from './conversationGrid'
import {
  controlRunsPermission,
  conversationOrigins,
  conversationSearchApi,
  conversationsKey,
  conversationStates,
  emptyFilter,
  pollInterval,
  readConversationsPermission,
  readRunsPermission,
  type ConversationFilter,
  type ConversationRow,
} from './conversationSearchApi'
import { encodeConversationAddress } from './conversationStoryPath'
import {
  filterableHealthFlags,
  healthFlagIds,
  runStateIds,
  runStates,
  stopReasonIds,
  stopReasons,
} from './askJoobyRunMonitorApi'
import { effortGrades, effortRank, healthLevels, levelRank } from './turnHealth'
import ConversationPeek from './ConversationPeek.vue'

const view = defineModel<ConversationsView>('view', { required: true })

const emit = defineEmits<{
  open: [conversationId: number]
  shown: [count: number]
}>()

const { t, locale } = useI18n()
const router = useRouter()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const draft = ref<ConversationFilter>({ ...view.value.applied })
const applied = computed(() => view.value.applied)
const cursors = computed(() => view.value.cursors)
const cursor = computed(() => cursors.value[cursors.value.length - 1] ?? null)

const loaded = useQuery({
  queryKey: computed(() => conversationsKey(applied.value, cursor.value)),
  queryFn: () => conversationSearchApi.list(applied.value, cursor.value),
  refetchInterval: (query) =>
    cursor.value === null ? pollInterval(query.state.data, applied.value) : false,
  retry: false,
})

const rows = computed<ConversationRow[]>(() => loaded.data.value?.rows ?? [])
const me = useQuery(meQueryOptions)
const canReadTranscript = computed(
  () =>
    loaded.data.value?.canReadTranscript ??
    hasPermission(me.data.value, readConversationsPermission),
)
const canReadTurns = computed(
  () =>
    loaded.data.value?.canReadTurns ??
    (hasPermission(me.data.value, readRunsPermission) ||
      hasPermission(me.data.value, controlRunsPermission)),
)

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

function first(): void {
  view.value = { ...view.value, cursors: [null] }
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
  when,
  href: (conversationId) =>
    router.resolve({
      name: 'adminAskJoobyConversations',
      query: { path: encodeConversationAddress(conversationId) },
    }).href,
  open: (conversationId) => emit('open', conversationId),
  canReadTranscript: canReadTranscript.value,
  canReadTurns: canReadTurns.value,
}))

const columns = computed(() => conversationColumns(context.value))

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as ConversationRow).id)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="conversations-list">
    <SearchCard
      :title="t('payloadGrid.filters')"
      :submit-label="t('askJoobyConversations.filters.apply')"
      submit-testid="conversations-apply"
      form-testid="conversations-filters"
      @search="apply"
    >
      <label v-if="canReadTranscript" key="text" class="col-span-full flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('askJoobyConversations.filters.text') }}</span>
        <input
          v-model="draft.text"
          type="search"
          maxlength="200"
          class="input input-sm w-full"
          data-testid="conversations-filter-text"
        />
      </label>
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('askJoobyConversations.filters.user') }}</span>
        <input
          v-model="draft.user"
          type="text"
          class="input input-sm w-full"
          data-testid="conversations-filter-user"
        />
      </label>
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('askJoobyConversations.filters.origin') }}</span>
        <select
          v-model="draft.origin"
          class="select select-sm w-full"
          data-testid="conversations-filter-origin"
        >
          <option value="">{{ t('askJoobyConversations.filters.any') }}</option>
          <option v-for="origin in conversationOrigins" :key="origin" :value="origin">
            {{ t(`askJoobyConversations.origins.${origin}`) }}
          </option>
        </select>
      </label>
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('askJoobyConversations.filters.state') }}</span>
        <select
          v-model="draft.state"
          class="select select-sm w-full"
          data-testid="conversations-filter-state"
        >
          <option v-for="state in conversationStates" :key="state" :value="state">
            {{ t(`askJoobyConversations.states.${state}`) }}
          </option>
        </select>
      </label>
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('askJoobyConversations.filters.from') }}</span>
        <input
          v-model="draft.from"
          type="datetime-local"
          class="input input-sm w-full"
          data-testid="conversations-filter-from"
        />
      </label>
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('askJoobyConversations.filters.to') }}</span>
        <input
          v-model="draft.to"
          type="datetime-local"
          class="input input-sm w-full"
          data-testid="conversations-filter-to"
        />
      </label>
      <template v-if="canReadTurns">
        <label class="flex min-w-0 flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.turnState') }}</span>
          <select
            v-model.number="draft.turnState"
            class="select select-sm w-full"
            data-testid="conversations-filter-turn-state"
          >
            <option value="">{{ t('askJoobyConversations.filters.any') }}</option>
            <option v-for="state in runStates" :key="state" :value="runStateIds[state]">
              {{ t(`askJoobyRuns.states.${state}`) }}
            </option>
          </select>
        </label>
        <label class="flex min-w-0 flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.stopReason') }}</span>
          <select
            v-model.number="draft.stopReason"
            class="select select-sm w-full"
            data-testid="conversations-filter-stop"
          >
            <option value="">{{ t('askJoobyConversations.filters.any') }}</option>
            <option v-for="reason in stopReasons" :key="reason" :value="stopReasonIds[reason]">
              {{ t(`askJoobyRuns.stopReasons.${reason}`) }}
            </option>
          </select>
        </label>
        <label class="flex min-w-0 flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.level') }}</span>
          <select
            v-model.number="draft.level"
            class="select select-sm w-full"
            data-testid="conversations-filter-level"
          >
            <option value="">{{ t('askJoobyConversations.filters.any') }}</option>
            <option v-for="level in healthLevels.slice(1)" :key="level" :value="levelRank(level)">
              {{ t(`turnHealth.levels.${level}`) }}
            </option>
          </select>
        </label>
        <label class="flex min-w-0 flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyConversations.filters.effort') }}</span>
          <select
            v-model.number="draft.effort"
            class="select select-sm w-full"
            data-testid="conversations-filter-effort"
          >
            <option value="">{{ t('askJoobyConversations.filters.any') }}</option>
            <option
              v-for="effort in effortGrades.slice(1)"
              :key="effort"
              :value="effortRank(effort)"
            >
              {{ t(`turnHealth.efforts.${effort}`) }}
            </option>
          </select>
        </label>
        <label class="flex min-w-0 flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.health') }}</span>
          <select
            v-model.number="draft.health"
            class="select select-sm w-full"
            data-testid="conversations-filter-health"
          >
            <option value="">{{ t('askJoobyConversations.filters.any') }}</option>
            <option v-for="flag in filterableHealthFlags" :key="flag" :value="healthFlagIds[flag]">
              {{ t(`askJoobyRuns.health.${flag}`) }}
            </option>
          </select>
        </label>
        <label class="flex min-w-0 flex-col gap-1">
          <span class="label text-xs">{{ t('askJoobyRuns.filters.agent') }}</span>
          <input
            v-model="draft.agent"
            type="text"
            maxlength="100"
            class="input input-sm w-full"
            data-testid="conversations-filter-agent"
          />
        </label>
      </template>
      <label class="label cursor-pointer gap-2 self-end text-sm">
        <input
          v-model="draft.flagged"
          type="checkbox"
          class="checkbox checkbox-sm"
          data-testid="conversations-filter-flagged"
        />
        {{ t('askJoobyConversations.filters.flagged') }}
      </label>
      <label class="label cursor-pointer gap-2 self-end text-sm">
        <input
          v-model="draft.guardRejected"
          type="checkbox"
          class="checkbox checkbox-sm"
          data-testid="conversations-filter-guard"
        />
        {{ t('askJoobyConversations.filters.guard') }}
      </label>
      <template #secondary>
        <button type="button" class="btn btn-sm" data-testid="conversations-clear" @click="clear">
          {{ t('askJoobyConversations.filters.clear') }}
        </button>
      </template>
    </SearchCard>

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

    <PanelCard v-else-if="loaded.data.value" key="list" :level="2" flush>
      <template #icon>
        <MessagesSquare class="size-4" />
      </template>
      <template #actions>
        <FieldHelp
          :label="t('askJoobyConversations.title')"
          :text="t('askJoobyConversations.hint')"
        />
        <span class="badge badge-primary badge-sm font-mono tabular-nums">{{ rows.length }}</span>
        <span
          v-if="canReadTurns"
          key="live"
          class="badge badge-sm ms-auto"
          :class="loaded.data.value.liveCount > 0 ? 'badge-info' : 'badge-ghost'"
          data-testid="conversations-live-count"
        >
          {{ t('askJoobyRuns.liveCount', { count: loaded.data.value.liveCount }) }}
        </span>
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
          row-key="id"
          @action="onAction"
        >
          <template #summary="{ row }">
            <ConversationPeek
              v-if="row"
              :row="row as ConversationRow"
              @open="(id) => emit('open', id)"
            />
          </template>
        </DataGrid>
      </div>

      <CursorPager
        :label="t('askJoobyConversations.title')"
        :page="cursors.length"
        :has-next="loaded.data.value.hasMore"
        :previous-label="t('askJoobyConversations.newer')"
        :next-label="t('askJoobyConversations.older')"
        testid="conversations"
        @first="first"
        @previous="newer"
        @next="older"
      />
    </PanelCard>
  </div>
</template>
