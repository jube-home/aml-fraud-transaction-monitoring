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
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ApiError } from '../api/useApi'
import { operationsApi } from '../cases/detail/operationsApi'
import { useDebounced } from '../composables/useDebounced'
import TemplateForm from '../datasource/TemplateForm.vue'
import { merge, type FieldValues } from '../datasource/templateForm'
import { useToasts } from '../stores/toasts'
import { instanceKey } from './instanceApi'
import TaskOutcomeChoice from './TaskOutcomeChoice.vue'
import {
  heldByOther,
  needsForm,
  submissionFor,
  taskApi,
  taskKey,
  type ProcessTask,
} from './taskApi'
import { queryKeys } from '../api/queryKeys'

const props = defineProps<{ task: ProcessTask; cancellable?: boolean }>()
const emit = defineEmits<{ done: []; cancel: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const values = ref<FieldValues>({})
const errors = ref<Record<string, string>>({})
const reasonText = ref('')
const outcomeKey = ref('')
const settled = useDebounced(values, 300)

watch(
  () => props.task.taskId,
  () => {
    values.value = {}
    errors.value = {}
    reasonText.value = ''
    outcomeKey.value = ''
  },
)

const rendered = useQuery({
  queryKey: computed(
    () =>
      [
        'service',
        'ProcessTask',
        'form',
        props.task.caseId,
        props.task.caseWorkflowFormId,
        settled.value,
      ] as const,
  ),
  queryFn: ({ signal }) =>
    operationsApi.renderForm(
      props.task.caseId as number,
      props.task.caseWorkflowFormId as number,
      settled.value as Record<string, string>,
      signal,
    ),
  enabled: computed(() => needsForm(props.task)),
  placeholderData: keepPreviousData,
  retry: false,
})

const outcomes = computed(() => props.task.outcomes ?? [])
const hasOutcomes = computed(() => outcomes.value.length > 0)

const outcomeValid = computed(() => {
  if (!hasOutcomes.value) return true

  const chosen = outcomes.value.find((outcome) => outcome.key === outcomeKey.value)

  return chosen !== undefined && (!chosen.needsReason || reasonText.value.trim() !== '')
})

function submitForm(): void {
  complete.mutate(hasOutcomes.value ? outcomeKey.value : undefined)
}

const complete = useMutation({
  mutationFn: (outcome?: string) =>
    taskApi.complete(
      props.task.taskId,
      submissionFor(props.task, values.value as Record<string, string>),
      outcome,
      reasonText.value,
    ),
  onSuccess: () => {
    toasts.success(t('processTasks.completed'))
    reasonText.value = ''
    outcomeKey.value = ''
    void client.invalidateQueries({ queryKey: taskKey })
    void client.invalidateQueries({ queryKey: instanceKey })
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    emit('done')
  },
  onError: (error) => {
    if (error instanceof ApiError && error.kind === 'validation') {
      const found: Record<string, string> = {}

      for (const [key, messages] of Object.entries(error.fieldErrors)) {
        found[key.startsWith('Payload.') ? key.slice('Payload.'.length) : key] = messages[0] ?? ''
      }

      errors.value = found
    } else toasts.apiError(error)
  },
})

function update(next: FieldValues): void {
  values.value = merge(values.value, next)
  errors.value = {}
}
</script>

<template>
  <form
    v-if="needsForm(task)"
    class="flex flex-col gap-4"
    data-testid="task-form"
    @submit.prevent="submitForm"
  >
    <div v-if="rendered.isPending.value" class="skeleton h-40 w-full"></div>
    <p v-else-if="rendered.isError.value" role="alert" class="text-sm">
      {{ t('processTasks.formFailed') }}
    </p>
    <TemplateForm
      v-else
      :html="rendered.data.value?.html ?? ''"
      :visible-fields="rendered.data.value?.visibleFields"
      :values="values"
      :errors="errors"
      :label="task.formName ?? task.name"
      @update:values="update"
    />
    <TaskOutcomeChoice
      v-if="hasOutcomes"
      v-model="outcomeKey"
      v-model:reason="reasonText"
      :outcomes="outcomes"
    />
    <div class="flex gap-2">
      <button
        type="submit"
        class="btn btn-sm btn-primary"
        :disabled="complete.isPending.value || heldByOther(task) || !outcomeValid"
        data-testid="task-submit"
      >
        {{ t('processTasks.submit') }}
      </button>
      <button v-if="cancellable" type="button" class="btn btn-sm" @click="emit('cancel')">
        {{ t('processTasks.cancel') }}
      </button>
    </div>
  </form>

  <form
    v-else-if="hasOutcomes"
    class="flex flex-col gap-3"
    data-testid="task-choice"
    @submit.prevent="complete.mutate(outcomeKey)"
  >
    <TaskOutcomeChoice v-model="outcomeKey" v-model:reason="reasonText" :outcomes="outcomes" />
    <div class="flex gap-2">
      <button
        type="submit"
        class="btn btn-sm btn-primary"
        :disabled="complete.isPending.value || heldByOther(task) || !outcomeValid"
        data-testid="task-done"
      >
        {{ t('processTasks.done') }}
      </button>
      <button v-if="cancellable" type="button" class="btn btn-sm" @click="emit('cancel')">
        {{ t('processTasks.cancel') }}
      </button>
    </div>
  </form>

  <div v-else-if="task.offersOutcome" class="flex flex-col gap-2" data-testid="task-decision">
    <p v-if="task.decisionRequestId !== null" class="text-sm">
      {{
        t('processTasks.decisionFor', {
          action: t(`caseDetail.decision.kinds.${task.decisionKind}`),
          id: task.caseId ?? '',
        })
      }}
    </p>
    <p v-else class="text-sm" data-testid="task-approval-subject">
      {{ t('processTasks.approvalFor', { subject: task.subject ?? task.businessKey }) }}
    </p>
    <input
      v-model="reasonText"
      type="text"
      maxlength="1000"
      class="input input-sm w-96 max-w-full"
      :placeholder="t('processTasks.decisionReason')"
      :aria-label="t('processTasks.decisionReason')"
      data-testid="task-reason"
    />
    <div class="flex gap-2">
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="complete.isPending.value || heldByOther(task)"
        data-testid="task-approve"
        @click="complete.mutate('approve')"
      >
        {{ t('processTasks.approve') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-error"
        :disabled="complete.isPending.value || heldByOther(task)"
        data-testid="task-reject"
        @click="complete.mutate('reject')"
      >
        {{ t('processTasks.reject') }}
      </button>
      <button v-if="cancellable" type="button" class="btn btn-sm" @click="emit('cancel')">
        {{ t('processTasks.cancel') }}
      </button>
    </div>
  </div>

  <div v-else class="flex gap-2">
    <button
      type="button"
      class="btn btn-sm btn-primary"
      :disabled="complete.isPending.value || heldByOther(task)"
      data-testid="task-complete"
      @click="complete.mutate(undefined)"
    >
      {{ t('processTasks.done') }}
    </button>
    <button v-if="cancellable" type="button" class="btn btn-sm" @click="emit('cancel')">
      {{ t('processTasks.cancel') }}
    </button>
  </div>
</template>
