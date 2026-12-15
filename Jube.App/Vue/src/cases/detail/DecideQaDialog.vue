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
import { ClipboardCheck } from 'lucide-vue-next'
import { describeApiError } from '../../api/problems'
import { queryKeys } from '../../api/queryKeys'
import PanelCard from '../../components/PanelCard.vue'
import { useToasts } from '../../stores/toasts'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import { maximumComment, qaApi, qaKey, verdictKeys } from './qaApi'
import type { CaseDetail } from './types'

const props = defineProps<{ open: boolean; detail: CaseDetail }>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const state = useQuery({
  queryKey: computed(() => qaKey(props.detail.id)),
  queryFn: () => qaApi.state(props.detail.id),
  staleTime: 30_000,
  retry: false,
})

const analyst = ref(1)
const agent = ref(0)
const comment = ref('')
const problem = ref('')

const reviews = computed(() => state.data.value?.reviews ?? [])
const eligible = computed(() => state.data.value?.eligible === true)
const hasRecommendation = computed(() => state.data.value?.hasRecommendation === true)
const dirty = computed(
  () => analyst.value !== 1 || agent.value !== 0 || comment.value.trim() !== '',
)
const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

watch(
  () => props.open,
  (open) => {
    if (!open) return

    analyst.value = 1
    agent.value = 0
    comment.value = ''
    problem.value = ''
  },
)

const submit = useMutation({
  mutationFn: () =>
    qaApi.submit(
      props.detail.id,
      analyst.value,
      agent.value === 0 ? null : agent.value,
      comment.value.trim() === '' ? null : comment.value.trim(),
    ),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: () => {
    toasts.success(t('caseDetail.qa.recorded'))
    void client.invalidateQueries({ queryKey: queryKeys.service('CaseQaReview') })
    emit('close')
  },
  onError: (error) => {
    problem.value =
      describeApiError(error, {
        failed: t('caseDetail.decide.refused'),
        refused: t('caseDetail.decide.refused'),
      })[0] ?? ''
  },
})

function verdict(id: number | null): string {
  return id === null ? '' : t(verdictKeys[id] ?? 'caseDetail.qa.notApplicable')
}

function send(): void {
  if (eligible.value && !submit.isPending.value) submit.mutate()
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('caseDetail.qa.title')"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="dirty"
    :loading="state.isPending.value"
    :icon="ClipboardCheck"
    testid="case-qa-dialog"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('caseDetail.qa.hint') }}</p>
    <div class="flex min-w-0 flex-col gap-4" data-testid="case-qa">
      <PanelCard
        v-if="reviews.length > 0"
        key="reviews"
        compact
        class="min-w-0"
        :title="t('caseDetail.decide.tile.qa.reviews')"
      >
        <ul class="flex min-w-0 flex-col gap-1 text-sm" data-testid="case-qa-reviews">
          <li v-for="(review, index) in reviews" :key="index" class="min-w-0">
            <bdi
              >{{
                t('caseDetail.qa.reviewLine', {
                  user: review.reviewerUser,
                  analyst: verdict(review.analystVerdictId),
                })
              }}
            </bdi>
            <span v-if="review.agentVerdictId !== null">
              -
              {{ t('caseDetail.qa.agentLine', { agent: verdict(review.agentVerdictId) }) }}
            </span>
            <span v-if="review.comment" class="text-base-content/70" dir="auto">
              - {{ review.comment }}
            </span>
          </li>
        </ul>
      </PanelCard>

      <form
        v-if="eligible"
        id="case-qa-form"
        key="form"
        class="flex min-w-0 flex-col"
        @submit.prevent="send"
      >
        <PanelCard compact class="min-w-0" :title="t('caseDetail.qa.title')">
          <fieldset class="fieldset">
            <label class="label" for="case-qa-analyst">{{
              t('caseDetail.qa.analystVerdict')
            }}</label>
            <select
              id="case-qa-analyst"
              v-model="analyst"
              class="select select-sm w-full"
              data-testid="case-qa-analyst"
            >
              <option v-for="id in [1, 2, 3]" :key="id" :value="id">
                {{ verdict(id) }}
              </option>
            </select>
          </fieldset>
          <fieldset v-if="hasRecommendation" key="agent" class="fieldset">
            <label class="label" for="case-qa-agent">{{ t('caseDetail.qa.agentVerdict') }}</label>
            <select
              id="case-qa-agent"
              v-model="agent"
              class="select select-sm w-full"
              data-testid="case-qa-agent"
            >
              <option :value="0">{{ t('caseDetail.qa.noAgentVerdict') }}</option>
              <option v-for="id in [1, 2, 3]" :key="id" :value="id">
                {{ verdict(id) }}
              </option>
            </select>
          </fieldset>
          <fieldset class="fieldset">
            <label class="label" for="case-qa-comment">{{ t('caseDetail.qa.comment') }}</label>
            <input
              id="case-qa-comment"
              v-model="comment"
              type="text"
              class="input input-sm w-full"
              dir="auto"
              :maxlength="maximumComment"
              data-testid="case-qa-comment"
            />
          </fieldset>
        </PanelCard>
      </form>
    </div>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-qa-cancel" @click="dismiss">
        {{ eligible ? t('caseDetail.decide.cancel') : t('caseDetail.decide.done') }}
      </button>
      <button
        v-if="eligible"
        key="submit"
        type="submit"
        form="case-qa-form"
        class="btn btn-sm btn-primary"
        :disabled="submit.isPending.value"
        data-testid="case-qa-submit"
      >
        {{ t('caseDetail.qa.submit') }}
      </button>
    </template>
  </DecideDialog>
</template>
