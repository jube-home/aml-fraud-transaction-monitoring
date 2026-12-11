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
import { computed, nextTick, ref, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { Bot } from 'lucide-vue-next'
import { describeApiError } from '../../api/problems'
import { queryKeys } from '../../api/queryKeys'
import PanelCard from '../../components/PanelCard.vue'
import { useToasts } from '../../stores/toasts'
import {
  acceptedState,
  agentApi,
  agentKey,
  currentRun,
  maximumOverrideReason,
  overriddenState,
  pendingState,
} from './agentApi'
import { acceptedNote } from './agentNote'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import type { CaseDetail } from './types'

const props = defineProps<{ open: boolean; detail: CaseDetail }>()

const emit = defineEmits<{ close: []; accepted: [note: string] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const runs = useQuery({
  queryKey: computed(() => agentKey(props.detail.id)),
  queryFn: () => agentApi.list(props.detail.id),
  staleTime: 30_000,
  retry: false,
})

const run = computed(() => currentRun(runs.data.value))
const overriding = ref(false)
const reason = ref('')
const problem = ref('')
const reasonField = useTemplateRef<HTMLInputElement>('reasonField')
const dirty = computed(() => reason.value.trim() !== '')
const pending = computed(() => run.value?.stateId === pendingState)
const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

const outcomeText = computed(() => {
  if (run.value?.recommendedOutcomeId === 1) return t('caseDetail.agent.confirmed')
  if (run.value?.recommendedOutcomeId === 2) return t('caseDetail.agent.notConfirmed')

  return t('caseDetail.agent.inconclusive')
})

watch(
  () => props.open,
  (open) => {
    if (!open) return

    overriding.value = false
    reason.value = ''
    problem.value = ''
  },
)

const decide = useMutation({
  mutationFn: (accept: boolean) =>
    agentApi.decide(run.value!.guid, accept, accept ? null : reason.value.trim()),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: (_data, accept) => {
    const recommended = run.value

    toasts.success(t('caseDetail.agent.recorded'))
    void client.invalidateQueries({ queryKey: queryKeys.service('CaseAgentRun') })

    if (accept && recommended && recommended.recommendedOutcomeId !== 0)
      emit('accepted', acceptedNote(recommended.recommendedOutcomeId, recommended.rationale))
    else emit('close')
  },
  onError: (error) => {
    problem.value =
      describeApiError(error, {
        failed: t('caseDetail.decide.refused'),
        refused: t('caseDetail.decide.refused'),
      })[0] ?? ''
  },
})

function startOverride(): void {
  overriding.value = true
  void nextTick(() => reasonField.value?.focus())
}

function back(): void {
  overriding.value = false
  reason.value = ''
  problem.value = ''
}

function submit(): void {
  if (decide.isPending.value || reason.value.trim() === '') return

  decide.mutate(false)
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('caseDetail.agent.title')"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="dirty"
    :loading="runs.isPending.value"
    :icon="Bot"
    testid="case-triage-dialog"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('caseDetail.agent.hint') }}</p>
    <form
      v-if="run"
      id="case-agent-form"
      key="run"
      class="flex min-w-0 flex-col"
      data-testid="case-agent"
      @submit.prevent="submit"
    >
      <PanelCard compact class="min-w-0" :title="t('caseDetail.agent.title')">
        <p class="text-sm font-semibold" data-testid="case-agent-outcome">{{ outcomeText }}</p>
        <p class="text-sm whitespace-pre-line" dir="auto" data-testid="case-agent-rationale">
          {{ run.rationale }}
        </p>
        <ul v-if="run.evidence.length > 0" class="list-disc ps-5 text-sm text-base-content/80">
          <li v-for="item in run.evidence" :key="item" dir="auto">{{ item }}</li>
        </ul>

        <p
          v-if="run.stateId === acceptedState"
          class="text-sm text-base-content/70"
          data-testid="case-agent-accepted"
        >
          {{ t('caseDetail.agent.acceptedBy', { user: run.decidedUser ?? '' }) }}
        </p>
        <p
          v-else-if="run.stateId === overriddenState"
          class="text-sm text-base-content/70"
          data-testid="case-agent-overridden"
        >
          {{
            t('caseDetail.agent.overriddenBy', {
              user: run.decidedUser ?? '',
              reason: run.overrideReason ?? '',
            })
          }}
        </p>

        <input
          v-if="pending && overriding"
          key="reason"
          ref="reasonField"
          v-model="reason"
          type="text"
          class="input input-sm w-full"
          dir="auto"
          :maxlength="maximumOverrideReason"
          :placeholder="t('caseDetail.agent.reason')"
          :aria-label="t('caseDetail.agent.reason')"
          data-testid="case-agent-reason"
        />

        <p v-if="run.modelName" class="text-xs text-base-content/70">
          <bdi>{{ run.modelName }}</bdi>
        </p>
      </PanelCard>
    </form>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-agent-cancel" @click="dismiss">
        {{ pending ? t('caseDetail.decide.cancel') : t('caseDetail.decide.done') }}
      </button>
      <template v-if="pending && !overriding">
        <button
          key="override"
          type="button"
          class="btn btn-sm"
          data-testid="case-agent-override"
          @click="startOverride"
        >
          {{ t('caseDetail.agent.override') }}
        </button>
        <button
          key="accept"
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="decide.isPending.value"
          data-testid="case-agent-accept"
          @click="decide.mutate(true)"
        >
          {{ t('caseDetail.agent.accept') }}
        </button>
      </template>
      <template v-else-if="pending">
        <button
          key="back"
          type="button"
          class="btn btn-sm"
          data-testid="case-agent-back"
          @click="back"
        >
          {{ t('caseDetail.agent.back') }}
        </button>
        <button
          key="confirm"
          type="submit"
          form="case-agent-form"
          class="btn btn-sm btn-primary"
          :disabled="reason.trim().length === 0 || decide.isPending.value"
          data-testid="case-agent-confirm-override"
        >
          {{ t('caseDetail.agent.confirmOverride') }}
        </button>
      </template>
    </template>
  </DecideDialog>
</template>
