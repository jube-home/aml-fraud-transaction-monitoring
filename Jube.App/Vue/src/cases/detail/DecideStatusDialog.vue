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
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { ArrowRightLeft, ChevronsUp, Star } from 'lucide-vue-next'
import { useToasts } from '../../stores/toasts'
import { handleChecklistRefusal } from '../checklist/refusal'
import { noteBlocked, noteDecision, noteGateRefusal } from './decisionApi'
import PanelCard from '../../components/PanelCard.vue'
import ChecklistGateBanner from '../checklist/ChecklistGateBanner.vue'
import { useChecklistGate } from '../checklist/useCaseChecklist'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import { escalationTarget } from './decide'
import { closedStatus, operationsApi, type CaseRecord } from './operationsApi'
import { refusalText } from './refusalText'
import type { CaseDetail, CaseStatusChoice } from './types'
import { queryKeys } from '../../api/queryKeys'

const props = defineProps<{
  open: boolean
  detail: CaseDetail
  statuses: CaseStatusChoice[]
  editable: boolean
  userName: string
  canOverrideChecklist?: boolean
  canOpenStep?: boolean
}>()

const emit = defineEmits<{ close: []; openChecklist: []; openStep: []; overrideChecklist: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const status = ref(props.detail.caseWorkflowStatusGuid)
const rating = ref(props.detail.rating)
const stars = [1, 2, 3, 4, 5]
const problem = ref('')

const { gate } = useChecklistGate(
  () => props.detail.id,
  () => ({
    open: props.detail.closedStatusId !== closedStatus.closed,
    mine: props.detail.locked && props.detail.lockedUser === props.userName,
    permitted: props.canOverrideChecklist ?? false,
    userName: props.userName,
  }),
)

watch(
  () => props.open,
  (open) => {
    if (open) {
      status.value = props.detail.caseWorkflowStatusGuid
      rating.value = props.detail.rating
      problem.value = ''
    }
  },
)

const current = computed(() =>
  props.statuses.find((choice) => choice.guid === props.detail.caseWorkflowStatusGuid),
)
const target = computed(() => escalationTarget(props.statuses, props.detail.caseWorkflowStatusGuid))
const statusChanged = computed(
  () =>
    status.value !== props.detail.caseWorkflowStatusGuid || rating.value !== props.detail.rating,
)
const gated = computed(() => gate.value.blocked)

const reason = computed(() => {
  if (gated.value) return t('caseDetail.decide.statusGated')

  return statusChanged.value ? '' : t('caseDetail.decide.statusUnchanged')
})

const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

const change = useMutation({
  mutationFn: (patch: Partial<CaseRecord>) => operationsApi.change(props.detail.id, patch),
  onSuccess: (result) => {
    if (noteDecision(result, toasts, t, client, props.detail.id)) {
      emit('close')

      return
    }

    toasts.success(t('caseDetail.decide.saved'))
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    emit('close')
  },
  onMutate: () => {
    problem.value = ''
  },
  onError: (error) => {
    const notices = {
      ...toasts,
      error: (text: string) => {
        problem.value = text

        return toasts.error(text)
      },
    }

    if (noteGateRefusal(error, notices, t) || noteBlocked(error, notices, t)) return

    const handled = handleChecklistRefusal(error, {
      client,
      error: notices.error,
      fallback: t('caseDetail.checklist.gate.refused'),
    })

    if (handled) return

    toasts.apiError(error)
    problem.value = refusalText(error, t('caseDetail.decide.refused'))
  },
})

function save(): void {
  change.mutate({ caseWorkflowStatusGuid: status.value, rating: rating.value })
}

function escalate(): void {
  if (target.value) change.mutate({ caseWorkflowStatusGuid: target.value.guid })
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('caseDetail.decide.statusTitle')"
    :subtitle="subtitle"
    :problem="problem"
    :icon="ArrowRightLeft"
    testid="case-status-dialog"
    :dirty="statusChanged"
    @close="emit('close')"
  >
    <ChecklistGateBanner
      :names="gate.names"
      :steps="gate.steps"
      :can-open-step="canOpenStep"
      :override="gate.override"
      :can-override="gate.canOverride"
      :own="gate.own"
      testid="case-status-gate"
      @open-checklist="emit('openChecklist')"
      @open-step="emit('openStep')"
      @override="emit('overrideChecklist')"
    />

    <PanelCard
      compact
      class="min-w-0"
      :title="t('caseDetail.decide.currentStatus')"
      :hint="t('caseDetail.cardHints.currentStatus')"
    >
      <div class="flex flex-wrap items-center justify-between gap-3">
        <span class="badge badge-sm font-mono" data-testid="case-decide-status">{{
          current?.name ?? ''
        }}</span>
        <div class="flex min-w-0 flex-wrap items-center gap-3">
          <span v-if="target" key="target" class="truncate text-xs text-base-content/70">
            {{ t('caseDetail.decide.escalateTo', { status: target.name ?? '' }) }}
          </span>
          <span v-else key="none" class="text-xs text-base-content/70">
            {{ t('caseDetail.decide.noEscalation') }}
          </span>
          <div
            class="tooltip tooltip-left"
            :data-tip="target && gated ? t('caseDetail.decide.statusGated') : undefined"
          >
            <button
              type="button"
              class="btn btn-sm"
              :disabled="!target || !editable || gated || change.isPending.value"
              data-testid="case-status-escalate"
              @click="escalate()"
            >
              <ChevronsUp class="size-4" aria-hidden="true" />
              {{ t('caseDetail.decide.escalate') }}
            </button>
          </div>
        </div>
      </div>
    </PanelCard>

    <PanelCard
      compact
      class="min-w-0"
      :title="t('caseDetail.decide.moveTo')"
      :hint="t('caseDetail.cardHints.moveTo')"
    >
      <ul class="flex flex-col gap-1" role="radiogroup" :aria-label="t('caseDetail.decide.moveTo')">
        <li v-for="choice in statuses" :key="choice.guid">
          <label
            class="flex cursor-pointer items-center gap-3 rounded-field border border-base-300 px-3 py-2 text-sm"
          >
            <input
              v-model="status"
              type="radio"
              name="case-status-choice"
              class="radio radio-sm"
              :value="choice.guid"
              :disabled="!editable"
              :data-testid="`case-status-option-${choice.guid}`"
            />
            <span class="flex-1">{{ choice.name }}</span>
          </label>
        </li>
      </ul>
    </PanelCard>

    <PanelCard
      compact
      class="min-w-0"
      :title="t('caseDetail.decide.rating')"
      :hint="t('caseDetail.cardHints.rating')"
      data-testid="case-rating"
    >
      <div
        class="flex items-center gap-1"
        role="radiogroup"
        :aria-label="t('caseDetail.decide.rating')"
      >
        <button
          v-for="star in stars"
          :key="star"
          type="button"
          role="radio"
          class="btn btn-ghost btn-sm btn-square"
          :aria-checked="rating === star"
          :aria-label="t('caseDetail.decide.ratingStars', { count: star })"
          :disabled="!editable"
          :data-testid="`case-rating-${star}`"
          @click="rating = rating === star ? 0 : star"
        >
          <Star
            class="size-5"
            :class="star <= rating ? 'fill-warning text-warning' : 'text-base-content/40'"
            aria-hidden="true"
          />
        </button>
      </div>
    </PanelCard>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <div class="tooltip tooltip-left" :data-tip="reason || undefined">
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!statusChanged || gated || change.isPending.value"
          :title="reason || undefined"
          data-testid="case-status-move"
          @click="save()"
        >
          {{ t('caseDetail.decide.saveChanges') }}
        </button>
      </div>
    </template>
  </DecideDialog>
</template>
