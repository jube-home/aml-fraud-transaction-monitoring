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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { OctagonPause, Play, Server } from 'lucide-vue-next'
import { validationReasons } from '../api/problems'
import { ApiError } from '../api/useApi'
import { meQueryOptions } from '../auth/me'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { useToasts } from '../stores/toasts'
import {
  nodeRefreshInterval,
  nodeState,
  platformHoldApi,
  platformHoldKey,
  reasonLimit,
  reasonReady,
  tallyNodes,
  type PlatformHoldState,
} from './platformHoldApi'
import { nodeColumns } from './platformHoldGrid'
import { notePlatformHold } from './platformHoldState'

const { t, locale } = useI18n()
const format = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const me = useQuery(meQueryOptions)
const allowed = computed(() => me.data.value?.landlord === true)

const state = useQuery({
  queryKey: platformHoldKey,
  queryFn: () => platformHoldApi.get(),
  refetchInterval: nodeRefreshInterval,
  retry: false,
  enabled: allowed,
})

const reason = ref('')
const reasons = ref<string[]>([])
const conflicted = ref(false)

const held = computed(() => state.data.value?.held === true)
useDirtyGuard(
  computed(() => !held.value && reason.value.trim() !== ''),
  () => t('crud.leave'),
)

const nodes = computed(() =>
  (state.data.value?.nodes ?? []).map((node) => ({ ...node, state: nodeState(node) })),
)
const tally = computed(() => tallyNodes(state.data.value))
const direction = computed(() => directionFor(locale.value))

const columns = computed(() =>
  nodeColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
  }),
)

watch(
  () => state.data.value?.held,
  (value) => {
    if (value !== undefined) notePlatformHold(value)
  },
  { immediate: true },
)

function failure(error: unknown): void {
  if (error instanceof ApiError && error.kind === 'conflict') {
    conflicted.value = true
    void state.refetch()

    return
  }

  if (error instanceof ApiError && error.kind === 'validation') {
    reasons.value = validationReasons(error, t('platformHold.refused'))

    return
  }

  toasts.apiError(error)
}

const change = useMutation({
  mutationFn: (next: boolean) =>
    platformHoldApi.set({
      held: next,
      reason: next ? reason.value.trim() : (state.data.value?.reason ?? null),
      version: state.data.value?.version ?? null,
    }),
  onMutate: () => {
    reasons.value = []
    conflicted.value = false
  },
  onSuccess: (result: PlatformHoldState) => {
    if (result.held) reason.value = ''
    client.setQueryData(platformHoldKey, result)
    notePlatformHold(result.held)
    toasts.success(result.held ? t('platformHold.nowHeld') : t('platformHold.nowReleased'))
  },
  onError: failure,
})
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminPlatformHold-page">
    <h1 class="sr-only">{{ t('platformHold.title') }}</h1>

    <div
      v-if="me.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="platform-hold-loading"
    >
      <span class="sr-only">{{ t('platformHold.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-48 w-full"></div>
    </div>

    <ApiAlert
      v-else-if="me.isError.value || !allowed"
      key="denied"
      kind="denied"
      data-testid="platform-hold-denied"
    >
      {{ t('platformHold.denied') }}
    </ApiAlert>

    <template v-else>
      <PanelCard :level="2">
        <template #icon>
          <OctagonPause class="size-4" />
        </template>
        <template #actions>
          <FieldHelp :label="t('platformHold.title')" :text="t('platformHold.hint')" />
          <span
            :class="['badge badge-sm ms-auto font-mono', held ? 'badge-warning' : 'badge-soft']"
            data-testid="platform-hold-state"
            >{{ held ? t('platformHold.stateHeld') : t('platformHold.stateRunning') }}</span
          >
        </template>

        <ApiAlert v-if="state.isError.value" key="failed" data-testid="platform-hold-failed">
          {{ t('platformHold.failed') }}
        </ApiAlert>
        <div
          v-else-if="state.isPending.value"
          key="pending"
          class="flex flex-col gap-3"
          role="status"
        >
          <span class="sr-only">{{ t('platformHold.loading') }}</span>
          <div class="skeleton h-10 w-full"></div>
        </div>
        <div v-else key="state" class="flex flex-col gap-4">
          <ApiAlert
            v-if="conflicted"
            key="conflict"
            kind="warning"
            data-testid="platform-hold-conflict"
          >
            {{ t('platformHold.conflict') }}
          </ApiAlert>
          <ApiAlert
            v-if="reasons.length > 0"
            key="reasons"
            class="text-sm"
            data-testid="platform-hold-reasons"
          >
            <ul class="flex flex-col gap-1">
              <li v-for="(text, index) in reasons" :key="index" dir="auto">{{ text }}</li>
            </ul>
          </ApiAlert>

          <dl class="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-[auto_1fr]">
            <dt class="text-base-content/70">{{ t('platformHold.changedBy') }}</dt>
            <dd data-testid="platform-hold-user" dir="auto">
              {{ state.data.value?.updatedUser ?? '–' }}
            </dd>
            <dt class="text-base-content/70">{{ t('platformHold.changedDate') }}</dt>
            <dd class="font-mono tabular-nums" data-testid="platform-hold-date">
              {{
                state.data.value?.updatedDate ? format.dateTime(state.data.value.updatedDate) : '–'
              }}
            </dd>
            <dt class="text-base-content/70">{{ t('platformHold.reasonShown') }}</dt>
            <dd data-testid="platform-hold-reason" dir="auto">
              {{ state.data.value?.reason || '–' }}
            </dd>
          </dl>

          <label v-if="!held" key="reason" class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('platformHold.reason') }}</span>
            <textarea
              v-model="reason"
              class="textarea w-full"
              rows="2"
              :maxlength="reasonLimit"
              :placeholder="t('platformHold.reasonPlaceholder')"
              data-testid="platform-hold-reason-input"
            ></textarea>
            <span class="text-xs text-base-content/70">{{ t('platformHold.reasonHelp') }}</span>
          </label>

          <div class="flex flex-wrap justify-end gap-2">
            <button
              v-if="!held"
              key="hold"
              type="button"
              class="btn btn-sm btn-warning"
              :disabled="change.isPending.value || !reasonReady(reason)"
              data-testid="platform-hold-hold"
              @click="change.mutate(true)"
            >
              <OctagonPause class="size-4" aria-hidden="true" />
              {{ t('platformHold.hold') }}
            </button>
            <button
              v-else
              key="release"
              type="button"
              class="btn btn-sm btn-primary"
              :disabled="change.isPending.value"
              data-testid="platform-hold-release"
              @click="change.mutate(false)"
            >
              <Play class="size-4 rtl:-scale-x-100" aria-hidden="true" />
              {{ t('platformHold.release') }}
            </button>
          </div>
        </div>
      </PanelCard>

      <PanelCard :title="t('platformHold.nodes')" :level="2" :flush="nodes.length > 0">
        <template #icon>
          <Server class="size-4" />
        </template>
        <template #actions>
          <span class="badge badge-primary badge-sm ms-auto font-mono tabular-nums">{{
            nodes.length
          }}</span>
        </template>

        <ApiAlert v-if="held && tally.safe" key="safe" kind="info" data-testid="platform-hold-safe">
          {{ t('platformHold.safe') }}
        </ApiAlert>
        <ApiAlert
          v-else-if="held && tally.total > 0"
          key="waiting"
          kind="warning"
          data-testid="platform-hold-waiting"
        >
          {{ t('platformHold.waiting', { quiesced: tally.quiesced, total: tally.total }) }}
        </ApiAlert>
        <ApiAlert
          v-else-if="held && tally.ignored > 0"
          key="noLive"
          kind="warning"
          data-testid="platform-hold-no-live"
        >
          {{ t('platformHold.noLive') }}
        </ApiAlert>
        <p
          v-if="held && tally.ignored > 0"
          key="ignored"
          class="px-4 py-2 text-sm text-base-content/70"
          data-testid="platform-hold-ignored"
        >
          {{ t('platformHold.ignored', { count: tally.ignored }) }}
        </p>

        <EmptyState v-if="nodes.length === 0" key="empty" data-testid="platform-hold-no-nodes">
          {{ t('platformHold.noNodes') }}
        </EmptyState>
        <div v-else key="table" class="min-w-0" data-testid="platform-hold-nodes">
          <DataGrid
            :columns="columns"
            :rows="nodes"
            :direction="direction"
            :pager-labels="pagerLabels"
            :page-size="25"
            :empty-text="t('platformHold.noNodes')"
            :label="t('platformHold.nodes')"
            :expand-labels="expandLabels"
            row-key="instance"
          />
        </div>
      </PanelCard>
    </template>
  </section>
</template>
