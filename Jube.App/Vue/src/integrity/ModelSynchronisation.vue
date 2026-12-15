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
import { computed, onBeforeUnmount, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { RefreshCw } from 'lucide-vue-next'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ApiError } from '../api/useApi'
import { queryKeys } from '../api/queryKeys'
import { describeApiError } from '../api/problems'
import { directionFor } from '../i18n'
import { fromLocalInput, toLocalInput } from '../composables/localDateTime'
import { useFormat } from '../composables/useFormat'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { eventStreamStatus, onServiceChange } from '../events/appEvents'
import { integrityApi } from './api'
import DataGrid from '../components/DataGrid.vue'
import type { GridBadge, GridColumn } from '../components/dataGridTypes'
import PanelCard from '../components/PanelCard.vue'
import ProblemAlert from '../components/ProblemAlert.vue'

const props = withDefaults(defineProps<{ allowed?: boolean; modelId?: number }>(), {
  allowed: true,
  modelId: undefined,
})

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const queryClient = useQueryClient()
const id = useId()

const direction = computed(() => directionFor(locale.value))
const scope = ref<'tenant' | 'model'>(props.modelId === undefined ? 'tenant' : 'model')
const scopedId = computed(() => (scope.value === 'model' ? props.modelId : undefined))
const picked = ref(toLocalInput(new Date()))
const loadedWhen = ref(picked.value)
const problems = ref<string[]>([])

useDirtyGuard(
  computed(() => props.allowed && picked.value !== loadedWhen.value),
  () => t('crud.leave'),
)

const schedule = useQuery({
  queryKey: computed(() => queryKeys.integritySchedule(scopedId.value)),
  queryFn: () => integrityApi.schedule(scopedId.value),
  retry: false,
})

const pollMilliseconds = 10_000
const rowPending = ref(false)
const syncAreas = [
  'EntityAnalysisModelSynchronisationNodeStatusEntries',
  'EntityAnalysisModelSynchronisationSchedule',
]

const nodes = useQuery({
  queryKey: queryKeys.integritySyncNodes(),
  queryFn: integrityApi.nodeStatus,
  retry: false,
  refetchInterval: () =>
    eventStreamStatus.value !== 'open' || rowPending.value ? pollMilliseconds : false,
})

const stopListening = onServiceChange((change) => {
  if (!syncAreas.includes(change.area)) return

  void queryClient.invalidateQueries({ queryKey: ['integrity', 'schedule'] })
  void queryClient.invalidateQueries({ queryKey: queryKeys.integritySyncNodes() })
})

onBeforeUnmount(stopListening)

watch(
  () => schedule.data.value?.scheduleDate,
  (value) => {
    if (!value) return

    const next = toLocalInput(value)

    if (picked.value === loadedWhen.value) picked.value = next
    loadedWhen.value = next
  },
)

function failure(error: unknown): string[] {
  if (
    error instanceof ApiError &&
    JSON.stringify(error.body ?? '').includes('ScheduleDateTooFarInFuture')
  ) {
    return [t('integrity.sync.tooFar')]
  }

  return describeApiError(error, {
    failed: t('integrity.sync.failed'),
    refused: t('integrity.sync.refused'),
  })
}

const send = useMutation({
  mutationFn: (scheduleDate: string | null) =>
    integrityApi.setSchedule(scheduleDate, scopedId.value),
  onSuccess: async () => {
    problems.value = []
    loadedWhen.value = picked.value
    await queryClient.invalidateQueries({ queryKey: ['integrity'] })
  },
  onError: (error) => {
    problems.value = failure(error)
  },
})

function scheduleAt(): void {
  const date = fromLocalInput(picked.value)

  if (!date) {
    problems.value = [t('integrity.sync.chooseFirst')]

    return
  }

  send.mutate(date.toISOString())
}

const when = (value: unknown) => (value ? dateTime(new Date(value as string)) : '')

function stateBadge(value: unknown): GridBadge {
  return value === 'unavailable'
    ? { label: t('integrity.sync.state.unavailable'), tone: 'error' }
    : value === 'pending'
      ? { label: t('integrity.sync.state.pending'), tone: 'warning' }
      : { label: t('integrity.sync.state.synchronised'), tone: 'success' }
}

const rows = computed(() =>
  (nodes.data.value ?? []).map((node) => ({
    ...node,
    state: node.instanceAvailable
      ? node.synchronisationPending
        ? 'pending'
        : 'synchronised'
      : 'unavailable',
  })),
)

const anyPending = computed(() => rows.value.some((row) => row.state === 'pending'))

watch(anyPending, (value) => (rowPending.value = value), { immediate: true })

const statusText = computed(() => {
  if (rows.value.length === 0) return ''

  const done = rows.value.filter((row) => row.state === 'synchronised').length

  return t(anyPending.value ? 'integrity.sync.status.pending' : 'integrity.sync.status.synced', {
    done,
    total: rows.value.length,
  })
})

const columns = computed<GridColumn[]>(() => [
  { field: 'instance', title: t('integrity.sync.col.instance'), minWidth: 180 },
  {
    field: 'heartbeatDate',
    title: t('integrity.sync.col.heartbeat'),
    mono: true,
    width: 190,
    format: when,
  },
  {
    field: 'synchronisedDate',
    title: t('integrity.sync.col.synchronised'),
    mono: true,
    width: 190,
    format: when,
  },
  {
    field: 'state',
    title: t('integrity.sync.col.state'),
    width: 160,
    badge: stateBadge,
  },
])
</script>

<template>
  <PanelCard
    :title="scopedId === undefined ? t('integrity.sync.tenantTitle') : t('integrity.sync.title')"
    :compact="modelId === undefined"
  >
    <template #icon>
      <RefreshCw class="size-4" aria-hidden="true" />
    </template>
    <div class="flex min-w-0 flex-col gap-3" data-testid="model-synchronisation">
      <p class="text-sm text-secondary">
        {{ scopedId === undefined ? t('integrity.sync.tenantHint') : t('integrity.sync.hint') }}
      </p>

      <form
        v-if="allowed"
        key="form"
        class="flex flex-wrap items-end gap-x-4 gap-y-3"
        @submit.prevent="scheduleAt"
      >
        <label
          v-if="modelId !== undefined"
          key="scope"
          class="flex flex-col gap-1"
          :for="`${id}-scope`"
        >
          <span class="label text-xs">{{ t('integrity.sync.scope') }}</span>
          <select
            :id="`${id}-scope`"
            v-model="scope"
            class="select select-sm"
            data-testid="sync-scope"
          >
            <option value="tenant">{{ t('integrity.sync.scopeTenant') }}</option>
            <option value="model">{{ t('integrity.sync.scopeModel') }}</option>
          </select>
        </label>
        <label class="flex flex-col gap-1" :for="`${id}-when`">
          <span class="label text-xs">{{ t('integrity.sync.when') }}</span>
          <input
            :id="`${id}-when`"
            v-model="picked"
            type="datetime-local"
            class="input input-sm font-mono"
            data-testid="sync-when"
          />
        </label>
        <div class="flex gap-2">
          <button
            type="submit"
            class="btn btn-sm"
            :disabled="send.isPending.value"
            data-testid="sync-schedule"
          >
            {{
              scopedId === undefined
                ? t('integrity.sync.scheduleTenant')
                : t('integrity.sync.schedule')
            }}
          </button>
          <button
            type="button"
            class="btn btn-sm"
            :disabled="send.isPending.value"
            data-testid="sync-now"
            @click="send.mutate(null)"
          >
            {{ scopedId === undefined ? t('integrity.sync.nowTenant') : t('integrity.sync.now') }}
          </button>
        </div>
      </form>

      <ProblemAlert
        v-if="problems.length > 0"
        key="problems"
        :reasons="problems"
        data-testid="sync-problems"
      />

      <p role="status" aria-live="polite" class="text-xs text-secondary" data-testid="sync-status">
        {{ statusText }}
      </p>

      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :empty-text="t('integrity.sync.empty')"
        :label="t('integrity.sync.title')"
        row-key="instance"
      />
    </div>
  </PanelCard>
</template>
