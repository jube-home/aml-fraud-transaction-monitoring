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
import { useDiscardAsk } from '../../composables/useDiscardAsk'
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { hasPermission, meQueryOptions } from '../../auth/me'
import { useToasts } from '../../stores/toasts'
import HoldReasonForm from './HoldReasonForm.vue'
import { noteDecision, noteGateRefusal } from './decisionApi'
import { operationsApi, type HoldView } from './operationsApi'
import { queryKeys } from '../../api/queryKeys'

const props = defineProps<{ caseId: number; hold: HoldView }>()

const emit = defineEmits<{ pending: [] }>()

const releasePermission = 68

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const canDecide = computed(() => hasPermission(me.data.value, releasePermission))
const deciding = ref<{ release: boolean } | null>(null)
const reason = ref('')

const discard = useDiscardAsk()

async function back(): Promise<void> {
  if (reason.value.trim() !== '' && !(await discard())) return

  deciding.value = null
}

function begin(release: boolean): void {
  deciding.value = { release }
  reason.value = ''
}

const decide = useMutation({
  mutationFn: (request: { release: boolean }) =>
    request.release
      ? operationsApi.releaseHold(
          props.caseId,
          props.hold.entityAnalysisModelInstanceEntryGuid,
          reason.value.trim(),
        )
      : operationsApi.refuseHold(
          props.caseId,
          props.hold.entityAnalysisModelInstanceEntryGuid,
          reason.value.trim(),
        ),
  onSuccess: (result, request) => {
    if (noteDecision(result, toasts, t, client, props.caseId)) {
      deciding.value = null
      reason.value = ''
      emit('pending')

      return
    }

    toasts.success(
      t(request.release ? 'caseDetail.hold.releasedToast' : 'caseDetail.hold.refusedToast'),
    )
    deciding.value = null
    reason.value = ''
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
  },
  onError: (error) => {
    if (!noteGateRefusal(error, toasts, t)) toasts.apiError(error)
    void client.invalidateQueries({
      queryKey: [...queryKeys.service('Case'), 'holds', props.caseId],
    })
  },
})

function confirm(): void {
  if (deciding.value && reason.value.trim() !== '') decide.mutate(deciding.value)
}
</script>

<template>
  <p v-if="!canDecide" key="permission" class="text-xs text-base-content/70">
    {{ t('caseDetail.hold.needPermission') }}
  </p>
  <div v-else-if="deciding === null" key="choose">
    <div class="flex flex-wrap items-center gap-2">
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="hold.releaseHookName === null"
        :data-testid="`case-hold-release-${hold.entityAnalysisModelInstanceEntryGuid}`"
        @click="begin(true)"
      >
        {{ t('caseDetail.hold.release') }}
      </button>
      <button
        type="button"
        class="btn btn-sm"
        :data-testid="`case-hold-refuse-${hold.entityAnalysisModelInstanceEntryGuid}`"
        @click="begin(false)"
      >
        {{ t('caseDetail.hold.refuse') }}
      </button>
    </div>
    <p v-if="hold.releaseHookName === null" key="nohook" class="mt-1 text-xs text-error">
      {{ t('caseDetail.hold.noHookNote') }}
    </p>
  </div>
  <HoldReasonForm
    v-else
    key="reason"
    v-model="reason"
    :title="deciding.release ? t('caseDetail.hold.releaseTitle') : t('caseDetail.hold.refuseTitle')"
    :note="
      deciding.release
        ? t('caseDetail.hold.releaseNote')
        : hold.refuseCallsHook
          ? t('caseDetail.hold.refuseCalls')
          : t('caseDetail.hold.refuseRecords')
    "
    :hint="t('caseDetail.hold.reasonHint')"
    :confirm-label="
      deciding.release ? t('caseDetail.hold.releaseConfirm') : t('caseDetail.hold.refuseConfirm')
    "
    :danger="!deciding.release"
    :busy="decide.isPending.value"
    testid="case-hold"
    @back="back"
    @confirm="confirm()"
  />
</template>
