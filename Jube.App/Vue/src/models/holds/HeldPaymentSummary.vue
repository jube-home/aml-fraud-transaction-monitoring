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
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { useDirtyGuard } from '../../composables/useDirtyGuard'
import { useDiscardAsk } from '../../composables/useDiscardAsk'
import { useFormat } from '../../composables/useFormat'
import { useToasts } from '../../stores/toasts'
import HoldLegs from '../../cases/detail/HoldLegs.vue'
import HoldReasonForm from '../../cases/detail/HoldReasonForm.vue'
import { isPast, stateText } from '../../cases/detail/holdText'
import {
  holdAction,
  holdsApi,
  requestStatus,
  requestStatusKey,
  type ModelHold,
  type RequestStep,
} from './api'

const props = defineProps<{ modelId: number; hold: ModelHold; canRequest: boolean }>()

const { t } = useI18n()
const format = useFormat()
const toasts = useToasts()
const client = useQueryClient()

const asking = ref<{ release: boolean } | null>(null)
const reason = ref('')
const note = ref('')

const reasonTyped = computed(() => asking.value !== null && reason.value.trim() !== '')
const discard = useDiscardAsk()

useDirtyGuard(
  computed(() => reasonTyped.value || note.value.trim() !== ''),
  () => t('crud.leave'),
)

async function back(): Promise<void> {
  if (reasonTyped.value && !(await discard())) return

  asking.value = null
}

function refresh(): void {
  void client.invalidateQueries({ queryKey: ['service', 'PaymentHold'] })
}

function begin(release: boolean): void {
  asking.value = { release }
  reason.value = ''
}

const ask = useMutation({
  mutationFn: (release: boolean) =>
    holdsApi.request(
      props.modelId,
      props.hold.entityAnalysisModelInstanceEntryGuid,
      release ? holdAction.release : holdAction.refuse,
      reason.value.trim(),
    ),
  onSuccess: () => {
    toasts.success(t('models.holds.requested'))
    asking.value = null
    reason.value = ''
  },
  onError: (error) => toasts.apiError(error),
  onSettled: refresh,
})

const act = useMutation({
  mutationFn: (request: { step: RequestStep; id: number; version: number }) =>
    holdsApi.step(request.step, request.id, request.version, note.value.trim()),
  onSuccess: (result, request) => {
    note.value = ''

    if (request.step === 'Approve' && result.statusId === requestStatus.overtaken) {
      toasts.info(t('models.holds.status.overtaken'))

      return
    }

    toasts.success(t('models.holds.recorded'))
  },
  onError: (error) => toasts.apiError(error),
  onSettled: refresh,
})

function step(name: RequestStep): void {
  const request = props.hold.request

  if (request) act.mutate({ step: name, id: request.id, version: request.version })
}

function confirm(): void {
  if (asking.value && reason.value.trim() !== '') ask.mutate(asking.value.release)
}
</script>

<template>
  <div
    class="flex min-w-0 flex-col gap-2"
    :data-testid="`held-payment-${hold.entityAnalysisModelInstanceEntryGuid}`"
  >
    <p class="text-xs text-base-content/70">
      {{ t('caseDetail.hold.heldSince') }} {{ format.dateTime(hold.stampedDate) }}
      <span
        v-if="hold.stateId === 1 && hold.dueDate"
        key="due"
        class="block"
        :class="isPast(hold.dueDate) ? 'font-medium text-error' : ''"
        data-testid="held-payment-due"
      >
        {{ t('caseDetail.hold.duePeriod') }} {{ format.dateTime(hold.dueDate) }}
      </span>
      <span v-if="hold.stateId === 1" class="block">
        {{ t('caseDetail.hold.hook') }}:
        {{ hold.releaseHookName ?? t('caseDetail.hold.noHook') }}
      </span>
    </p>
    <p v-if="hold.decision" key="decision" class="text-sm" data-testid="held-payment-decision">
      {{
        t('caseDetail.hold.decision', {
          state: stateText(t, hold.stateId),
          user: hold.decision.actor ?? '',
          when: format.dateTime(hold.decision.date),
        })
      }}
      <span class="block text-xs text-base-content/70">{{
        t('caseDetail.hold.decisionReason', { reason: hold.decision.reason ?? '' })
      }}</span>
      <span v-if="hold.decision.approvers?.length" class="block text-xs text-base-content/70">{{
        t('models.holds.approvedBy', { users: hold.decision.approvers.join(', ') })
      }}</span>
    </p>
    <HoldLegs
      :legs="hold.legs"
      :testid="`held-payment-legs-${hold.entityAnalysisModelInstanceEntryGuid}`"
    />
    <div
      v-if="hold.request"
      key="request"
      class="flex min-w-0 flex-col gap-2 rounded-box bg-base-200 p-3"
      data-testid="held-payment-request"
    >
      <p class="text-sm">
        <span class="badge badge-sm" data-testid="held-payment-request-status">{{
          t(requestStatusKey(hold.request.statusId))
        }}</span>
        {{
          t(hold.request.actionId === 1 ? 'models.holds.asksRelease' : 'models.holds.asksRefuse', {
            user: hold.request.maker ?? '',
          })
        }}
      </p>
      <p class="text-xs">
        {{ t('caseDetail.hold.decisionReason', { reason: hold.request.reason ?? '' }) }}
      </p>
      <p v-if="hold.request.note" key="note" class="text-xs text-base-content/70">
        {{ hold.request.note }}
      </p>
      <input
        v-if="hold.request.canApprove"
        key="input"
        v-model="note"
        type="text"
        class="input input-sm w-full"
        maxlength="1000"
        :aria-label="t('models.holds.note')"
        :placeholder="t('models.holds.note')"
      />
      <p v-if="hold.request.canApprove" key="warning" class="alert alert-warning py-1 text-xs">
        {{ t('models.holds.approveWarning') }}
      </p>
      <div class="flex flex-wrap items-center gap-2">
        <button
          v-if="hold.request.canApprove"
          key="approve"
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="act.isPending.value"
          data-testid="held-payment-approve"
          @click="step('Approve')"
        >
          {{ t('models.holds.approve') }}
        </button>
        <button
          v-if="hold.request.canApprove"
          key="reject"
          type="button"
          class="btn btn-sm btn-error"
          :disabled="act.isPending.value"
          data-testid="held-payment-reject"
          @click="step('Reject')"
        >
          {{ t('models.holds.reject') }}
        </button>
        <button
          v-if="hold.request.canApply"
          key="apply"
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="act.isPending.value"
          data-testid="held-payment-apply"
          @click="step('Apply')"
        >
          {{ t('models.holds.apply') }}
        </button>
        <button
          v-if="hold.request.canResubmit"
          key="resubmit"
          type="button"
          class="btn btn-sm"
          :disabled="act.isPending.value"
          data-testid="held-payment-resubmit"
          @click="step('Resubmit')"
        >
          {{ t('models.holds.resubmit') }}
        </button>
        <button
          v-if="hold.request.canRetract"
          key="retract"
          type="button"
          class="btn btn-sm"
          :disabled="act.isPending.value"
          data-testid="held-payment-retract"
          @click="step('Retract')"
        >
          {{ t('models.holds.retract') }}
        </button>
      </div>
    </div>
    <template v-else-if="hold.stateId === 1 && canRequest">
      <div v-if="asking === null" key="choose">
        <div class="flex flex-wrap items-center gap-2">
          <button
            type="button"
            class="btn btn-sm btn-primary"
            :disabled="hold.releaseHookName === null"
            data-testid="held-payment-release"
            @click="begin(true)"
          >
            {{ t('models.holds.requestRelease') }}
          </button>
          <button
            type="button"
            class="btn btn-sm"
            data-testid="held-payment-refuse"
            @click="begin(false)"
          >
            {{ t('models.holds.requestRefuse') }}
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
        :title="
          asking?.release ? t('models.holds.requestRelease') : t('models.holds.requestRefuse')
        "
        :note="t('models.holds.requestNote')"
        :hint="t('models.holds.reasonHint')"
        :confirm-label="t('models.holds.send')"
        :danger="!asking?.release"
        :busy="ask.isPending.value"
        testid="held-payment"
        @back="back()"
        @confirm="confirm()"
      />
    </template>
  </div>
</template>
