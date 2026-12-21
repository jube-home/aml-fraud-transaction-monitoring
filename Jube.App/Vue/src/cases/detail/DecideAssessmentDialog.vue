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
import { Undo2, UserCheck } from 'lucide-vue-next'
import { queryKeys } from '../../api/queryKeys'
import { describeApiError } from '../../api/problems'
import PanelCard from '../../components/PanelCard.vue'
import { useToasts } from '../../stores/toasts'
import {
  analystLikelihoodKeys,
  assessmentApi,
  assessmentKey,
  canRecord,
  likelihoodChoices,
  maximumReason,
} from './assessmentApi'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import type { CaseDetail } from './types'

const props = defineProps<{ open: boolean; detail: CaseDetail }>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const state = useQuery({
  queryKey: computed(() => assessmentKey(props.detail.id)),
  queryFn: () => assessmentApi.state(props.detail.id),
  staleTime: 30_000,
  retry: false,
})

const likelihood = ref(0)
const reason = ref('')
const problem = ref('')

watch(
  () => props.open,
  (open) => {
    if (!open) return

    likelihood.value = 0
    reason.value = ''
    problem.value = ''
  },
)

const own = computed(() => {
  const current = state.data.value?.current ?? null

  return current?.mine ? current : null
})

const ready = computed(() => canRecord(likelihood.value, reason.value))
const dirty = computed(() => likelihood.value !== 0 || reason.value.trim() !== '')

const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

function refresh(): void {
  void client.invalidateQueries({ queryKey: queryKeys.service('CaseAnalystAssessment') })
}

function refused(error: unknown): void {
  problem.value =
    describeApiError(error, {
      failed: t('caseDetail.decide.refused'),
      refused: t('caseDetail.decide.refused'),
    })[0] ?? ''
}

const record = useMutation({
  mutationFn: () => assessmentApi.record(props.detail.id, likelihood.value, reason.value.trim()),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: () => {
    toasts.success(t('caseDetail.assessment.saved'))
    refresh()
    emit('close')
  },
  onError: refused,
})

const withdraw = useMutation({
  mutationFn: (guid: string) => assessmentApi.withdraw(guid),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: () => {
    toasts.success(t('caseDetail.assessment.withdrawn'))
    refresh()
    emit('close')
  },
  onError: refused,
})
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('caseDetail.assessment.title')"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="dirty"
    :loading="state.isPending.value"
    autofocus="input[type=radio]"
    :icon="UserCheck"
    testid="case-assessment-dialog"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('caseDetail.assessment.hint') }}</p>
    <p
      v-if="own"
      key="own"
      class="flex flex-wrap items-center gap-2 text-sm"
      data-testid="case-assessment-own"
    >
      <span class="badge badge-soft badge-sm font-semibold">
        {{ t(analystLikelihoodKeys[own.likelihoodId] ?? 'caseDetail.assessment.medium') }}
      </span>
      <span class="min-w-0" dir="auto">{{ own.reason }}</span>
    </p>
    <form
      id="case-assessment-form"
      class="flex min-w-0 flex-col"
      @submit.prevent="ready && !record.isPending.value && record.mutate()"
    >
      <PanelCard compact class="min-w-0" :title="t('caseDetail.assessment.choose')">
        <fieldset class="flex min-w-0 flex-col gap-2">
          <div class="join w-full">
            <input
              v-for="id in likelihoodChoices"
              :key="id"
              v-model="likelihood"
              type="radio"
              name="case-assessment-likelihood"
              class="join-item btn btn-sm flex-1"
              :value="id"
              :aria-label="t(analystLikelihoodKeys[id] ?? 'caseDetail.assessment.medium')"
              :data-testid="`case-assessment-choice-${id}`"
            />
          </div>
          <textarea
            v-model="reason"
            class="textarea w-full"
            rows="3"
            dir="auto"
            :maxlength="maximumReason"
            :placeholder="t('caseDetail.assessment.reason')"
            :aria-label="t('caseDetail.assessment.reason')"
            data-testid="case-assessment-reason"
          ></textarea>
        </fieldset>
      </PanelCard>
    </form>

    <template #footer="{ dismiss }">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="case-assessment-cancel"
        @click="dismiss"
      >
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        v-if="own"
        key="withdraw"
        type="button"
        class="btn btn-sm btn-ghost"
        :disabled="withdraw.isPending.value"
        data-testid="case-assessment-withdraw"
        @click="withdraw.mutate(own.guid)"
      >
        <Undo2 class="size-4" aria-hidden="true" />
        {{ t('caseDetail.assessment.withdraw') }}
      </button>
      <button
        type="submit"
        form="case-assessment-form"
        class="btn btn-sm btn-primary"
        :disabled="!ready || record.isPending.value"
        data-testid="case-assessment-save"
      >
        {{ t('caseDetail.assessment.save') }}
      </button>
    </template>
  </DecideDialog>
</template>
