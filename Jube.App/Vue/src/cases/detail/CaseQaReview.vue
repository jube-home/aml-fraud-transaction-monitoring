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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ClipboardCheck } from 'lucide-vue-next'
import DecideCard from './DecideCard.vue'
import { useToasts } from '../../stores/toasts'
import { maximumComment, qaApi, qaKey, verdictKeys } from './qaApi'
import { queryKeys } from '../../api/queryKeys'

const props = defineProps<{ caseId: number }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const state = useQuery({
  queryKey: computed(() => qaKey(props.caseId)),
  queryFn: () => qaApi.state(props.caseId),
  staleTime: 30_000,
  retry: false,
})

const analyst = ref(1)
const agent = ref(0)
const comment = ref('')

const submit = useMutation({
  mutationFn: () =>
    qaApi.submit(
      props.caseId,
      analyst.value,
      agent.value === 0 ? null : agent.value,
      comment.value.trim() === '' ? null : comment.value.trim(),
    ),
  onSuccess: () => {
    comment.value = ''
    agent.value = 0
    toasts.success(t('caseDetail.qa.recorded'))
    void client.invalidateQueries({ queryKey: queryKeys.service('CaseQaReview') })
  },
  onError: (error) => toasts.apiError(error),
})

const reviews = computed(() => state.data.value?.reviews ?? [])
const eligible = computed(() => state.data.value?.eligible === true)
const hasRecommendation = computed(() => state.data.value?.hasRecommendation === true)
const visible = computed(() => eligible.value || reviews.value.length > 0)

function verdict(id: number | null): string {
  return id === null ? '' : t(verdictKeys[id] ?? 'caseDetail.qa.notApplicable')
}
</script>

<template>
  <DecideCard
    v-if="visible"
    :title="t('caseDetail.qa.title')"
    :help="t('caseDetail.qa.hint')"
    testid="case-qa"
  >
    <template #icon>
      <ClipboardCheck class="size-5" />
    </template>

    <ul v-if="reviews.length > 0" class="flex flex-col gap-1 text-sm">
      <li v-for="(review, index) in reviews" :key="index">
        {{
          t('caseDetail.qa.reviewLine', {
            user: review.reviewerUser,
            analyst: verdict(review.analystVerdictId),
          })
        }}
        <span v-if="review.agentVerdictId !== null">
          -
          {{ t('caseDetail.qa.agentLine', { agent: verdict(review.agentVerdictId) }) }}
        </span>
        <span v-if="review.comment" class="text-base-content/70"> - {{ review.comment }}</span>
      </li>
    </ul>

    <div v-if="eligible" class="flex flex-col gap-2">
      <label class="flex flex-col gap-1 text-sm">
        <span class="text-xs text-base-content/70">{{ t('caseDetail.qa.analystVerdict') }}</span>
        <select v-model="analyst" class="select select-sm w-full" data-testid="case-qa-analyst">
          <option v-for="id in [1, 2, 3]" :key="id" :value="id">
            {{ verdict(id) }}
          </option>
        </select>
      </label>
      <label v-if="hasRecommendation" class="flex flex-col gap-1 text-sm">
        <span class="text-xs text-base-content/70">{{ t('caseDetail.qa.agentVerdict') }}</span>
        <select v-model="agent" class="select select-sm w-full" data-testid="case-qa-agent">
          <option :value="0">{{ t('caseDetail.qa.noAgentVerdict') }}</option>
          <option v-for="id in [1, 2, 3]" :key="id" :value="id">
            {{ verdict(id) }}
          </option>
        </select>
      </label>
      <input
        v-model="comment"
        type="text"
        class="input input-sm w-full"
        :maxlength="maximumComment"
        :placeholder="t('caseDetail.qa.comment')"
        :aria-label="t('caseDetail.qa.comment')"
        data-testid="case-qa-comment"
      />
      <button
        type="button"
        class="btn btn-sm btn-primary self-start"
        :disabled="submit.isPending.value"
        data-testid="case-qa-submit"
        @click="submit.mutate()"
      >
        {{ t('caseDetail.qa.submit') }}
      </button>
    </div>
  </DecideCard>
</template>
