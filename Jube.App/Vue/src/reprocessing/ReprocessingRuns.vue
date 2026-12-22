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
import { computed, inject, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { describeApiError, bodyReasons } from '../api/problems'
import { ApiError } from '../api/useApi'
import { hasPermission, meQueryOptions } from '../auth/me'
import { useFormat } from '../composables/useFormat'
import { changedFieldsKey } from '../formModel/changedKey'
import { reprocessingPermission } from '../permissions/areaOperations'
import { platformHeld } from '../platformHold/platformHoldState'
import { useConfirmStore } from '../stores/confirm'
import PanelCard from '../components/PanelCard.vue'
import ProblemAlert from '../components/ProblemAlert.vue'
import RefreshButton from '../components/RefreshButton.vue'
import ReprocessingRunsGrid from './ReprocessingRunsGrid.vue'
import { reprocessingApi } from './api'
import { anyUnfinished, blockedReason, intervalKey } from './model'

const props = defineProps<{
  ruleId: number
  name: string
  active: boolean
  sample: number
  value: number
  interval: string
}>()

const { t } = useI18n()
const { number } = useFormat()
const confirm = useConfirmStore()
const queryClient = useQueryClient()
const changed = inject(changedFieldsKey, ref<string[]>([]))
const me = useQuery(meQueryOptions)

const key = computed(() => ['reprocessing', 'runs', props.ruleId])

const runs = useQuery({
  queryKey: key,
  queryFn: () => reprocessingApi.runs(props.ruleId),
  retry: false,
  refetchInterval: (query) => (anyUnfinished(query.state.data ?? []) ? 3000 : false),
})

const rows = computed(() => runs.data.value ?? [])
const pending = ref(false)
const problems = ref<string[]>([])

const blocked = computed(() =>
  blockedReason({
    canTrigger: hasPermission(me.data.value, reprocessingPermission.triggerRun),
    active: props.active,
    dirty: changed.value.length > 0,
    unfinished: anyUnfinished(rows.value),
    pending: pending.value || runs.isPending.value,
  }),
)

const canStop = computed(() => hasPermission(me.data.value, reprocessingPermission.stopRun))

const windowText = computed(() =>
  t('reprocessing.window', {
    value: number(props.value),
    unit: t(intervalKey(props.interval)),
  }),
)

const refresh = () => queryClient.invalidateQueries({ queryKey: key.value })

function refusal(error: unknown, fallback: string): string[] {
  if (error instanceof ApiError && error.status === 409) return bodyReasons(error.body, fallback)

  return describeApiError(error, { failed: fallback, refused: t('reprocessing.refused') })
}

async function start(): Promise<void> {
  const yes = await confirm.ask({
    title: t('reprocessing.confirm.title'),
    body: t('reprocessing.confirm.body', {
      name: props.name,
      window: windowText.value,
      sample: number(props.sample),
    }),
    confirmLabel: t('reprocessing.reprocess'),
    cancelLabel: t('reprocessing.cancel'),
  })

  if (!yes) return

  pending.value = true
  problems.value = []

  try {
    await reprocessingApi.start(props.ruleId)
  } catch (error) {
    problems.value = refusal(error, t('reprocessing.startFailed'))
  } finally {
    await refresh()
    pending.value = false
  }
}

async function stop(id: number): Promise<void> {
  const yes = await confirm.ask({
    title: t('reprocessing.stopConfirm.title'),
    body: t('reprocessing.stopConfirm.body'),
    confirmLabel: t('reprocessing.stop'),
    cancelLabel: t('reprocessing.cancel'),
  })

  if (!yes) return

  problems.value = []

  try {
    await reprocessingApi.stop(id)
  } catch (error) {
    if (!(error instanceof ApiError && error.status === 404)) {
      problems.value = refusal(error, t('reprocessing.stopFailed'))
    }
  } finally {
    await refresh()
  }
}
</script>

<template>
  <PanelCard :title="t('reprocessing.title')" data-testid="reprocessing-runs">
    <template #actions>
      <span class="ms-auto flex items-center gap-2">
        <RefreshButton
          :busy="runs.isFetching.value"
          testid="reprocess-refresh"
          @refresh="refresh"
        />
        <span :title="blocked ? t(blocked) : undefined" data-testid="reprocess-reason">
          <button
            type="button"
            class="btn btn-sm btn-primary"
            data-testid="reprocess-start"
            :disabled="blocked !== undefined"
            :title="blocked ? t(blocked) : undefined"
            @click="start"
          >
            {{ t('reprocessing.reprocess') }}
          </button>
        </span>
      </span>
    </template>

    <p class="text-sm text-secondary">
      {{ t('reprocessing.reads', { window: windowText, sample: number(props.sample) }) }}
    </p>

    <div v-if="platformHeld" key="held" class="alert alert-info" data-testid="reprocess-held">
      {{ t('reprocessing.held') }}
    </div>

    <ProblemAlert v-if="problems.length > 0" key="problems" :reasons="problems" />
    <ProblemAlert
      v-if="runs.isError.value"
      key="loadFailed"
      :reasons="[t('reprocessing.loadFailed')]"
    />

    <div class="min-w-0">
      <ReprocessingRunsGrid :rows="rows" :can-stop="canStop" @stop="stop" />
    </div>
  </PanelCard>
</template>
