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
import { ApiError } from '../api/useApi'
import { queryKeys } from '../api/queryKeys'
import { hasPermission, meQueryOptions } from '../auth/me'
import { useConfirmStore } from '../stores/confirm'
import { useToasts } from '../stores/toasts'
import { defaultsApi, type DefaultProvisionResult } from './api'
import { defaultAreaOf } from './areas'

const props = defineProps<{ areaId: number }>()

const { t } = useI18n()
const toasts = useToasts()
const confirm = useConfirmStore()
const client = useQueryClient()

const area = computed(() => defaultAreaOf(props.areaId))
const me = useQuery(meQueryOptions)
const allowed = computed(
  () => area.value !== undefined && hasPermission(me.data.value, area.value.permission),
)

const state = useQuery({
  queryKey: computed(() => queryKeys.defaultProvision(props.areaId)),
  queryFn: () => defaultsApi.state(props.areaId),
  enabled: allowed,
  retry: false,
})

const asking = ref(false)

watch(
  () => state.isError.value,
  (failed) => {
    if (failed) toasts.apiError(state.error.value)
  },
)

function refresh(): void {
  void client.invalidateQueries({ queryKey: queryKeys.defaultProvision(props.areaId) })

  for (const family of area.value?.families ?? []) {
    void client.invalidateQueries({ queryKey: [...family] })
  }
}

function failed(error: unknown): void {
  toasts.apiError(error)

  if (error instanceof ApiError && error.kind === 'conflict') {
    void state.refetch()
  }
}

function announce(result: DefaultProvisionResult): void {
  if (result.renamedNames.length > 0) {
    toasts.info(t('defaults.renamed', { names: result.renamedNames.join(', ') }))
  }

  if (result.keptNames.length > 0) {
    toasts.info(t('defaults.keptNames', { names: result.keptNames.join(', ') }))
  }
}

const provision = useMutation({
  mutationFn: () => defaultsApi.provision(props.areaId),
  onSuccess: (result) => {
    toasts.success(t('defaults.provisioned', { count: result.copied }))
    announce(result)
    refresh()
  },
  onError: failed,
})

const reset = useMutation({
  mutationFn: () => defaultsApi.reset(props.areaId),
  onSuccess: (result) => {
    toasts.success(t('defaults.resetDone', { replaced: result.replaced, kept: result.kept }))
    announce(result)
    refresh()
  },
  onError: failed,
})

const working = computed(() => provision.isPending.value || reset.isPending.value)
const busy = computed(() => asking.value || working.value)
const provisioned = computed(() => state.data.value?.provisioned === true)
const shown = computed(() => allowed.value && area.value !== undefined && state.data.value)

async function askReset(): Promise<void> {
  if (area.value === undefined) return

  asking.value = true

  try {
    const fresh = (await state.refetch()).data

    if (fresh === undefined) return

    const confirmed = await confirm.ask({
      title: t('defaults.resetConfirm.title'),
      body: t(area.value.resetBody, {
        pristine: fresh.pristineCount,
        edited: fresh.editedCount,
        missing: fresh.missingCount,
      }),
      confirmLabel: t('defaults.reset.confirm'),
      cancelLabel: t('defaults.cancel'),
    })

    if (confirmed) reset.mutate()
  } finally {
    asking.value = false
  }
}

function onClick(): void {
  if (busy.value) return

  if (provisioned.value) {
    void askReset()

    return
  }

  provision.mutate()
}
</script>

<template>
  <button
    v-if="shown && area"
    type="button"
    class="btn btn-sm"
    :disabled="working"
    :aria-busy="working"
    :data-testid="`${provisioned ? 'default-reset' : 'default-provision'}-${area.id}`"
    @click="onClick"
  >
    <span v-if="working" class="loading loading-spinner loading-xs" aria-hidden="true"></span>
    {{ t(provisioned ? area.resetLabel : area.provisionLabel) }}
  </button>
</template>
