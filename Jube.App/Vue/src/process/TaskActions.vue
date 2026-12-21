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
import { computed, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ApiError } from '../api/useApi'
import { operationsApi } from '../cases/detail/operationsApi'
import { refusalText } from '../cases/detail/refusalText'
import { useDebounced } from '../composables/useDebounced'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import TemplateForm from '../datasource/TemplateForm.vue'
import { clean, collect, merge, type FieldValues } from '../datasource/templateForm'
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

const props = defineProps<{
  task: ProcessTask
  cancellable?: boolean
  actionsTo?: HTMLElement | null
}>()
const emit = defineEmits<{ done: []; cancel: []; refused: [text: string] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const values = ref<FieldValues>({})
const errors = ref<Record<string, string>>({})
const reasonText = ref('')
const outcomeKey = ref('')
const settled = useDebounced(values, 300)
const formId = useId()
const defaults = ref<FieldValues>({})
const discard = useDiscardAsk()
const touched = ref(false)

watch(
  () => props.task.taskId,
  () => {
    values.value = {}
    errors.value = {}
    reasonText.value = ''
    outcomeKey.value = ''
    defaults.value = {}
    touched.value = false
  },
)

function entered(value: string | undefined): string {
  return value === undefined || value === 'false' ? '' : value
}

const dirty = computed(
  () =>
    reasonText.value.trim() !== '' ||
    outcomeKey.value !== '' ||
    (touched.value &&
      Object.keys({ ...defaults.value, ...values.value }).some(
        (name) => entered(values.value[name]) !== entered(defaults.value[name]),
      )),
)

useDirtyGuard(
  computed(() => props.actionsTo === undefined && dirty.value),
  () => t('crud.leave'),
)

async function cancel(): Promise<void> {
  if (dirty.value && !(await discard())) return

  emit('cancel')
}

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

watch(
  () => rendered.data.value?.html,
  (html) => {
    if (html === undefined || touched.value) return

    const parsed = new DOMParser().parseFromString(html, 'text/html')

    clean(parsed.body)
    defaults.value = collect(parsed.body)
  },
  { immediate: true },
)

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
    values.value = {}
    touched.value = false
    reasonText.value = ''
    outcomeKey.value = ''
    void client.invalidateQueries({ queryKey: taskKey })
    void client.invalidateQueries({ queryKey: instanceKey })
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    emit('done')
  },
  onError: (error) => {
    if (error instanceof ApiError && error.kind === 'validation') {
      const drawn = new Set(needsForm(props.task) ? rendered.data.value?.visibleFields : [])
      const found: Record<string, string> = {}
      const rest: string[] = []

      for (const [key, messages] of Object.entries(error.fieldErrors)) {
        const name = key.startsWith('Payload.') ? key.slice('Payload.'.length) : key

        found[name] = messages[0] ?? ''
        if (!drawn.has(name)) rest.push(...messages)
      }

      errors.value = found

      if (rest.length > 0) emit('refused', rest.join(' '))
      else if (Object.keys(found).length === 0) {
        emit('refused', refusalText(error, t('caseDetail.decide.refused')))
      }
    } else {
      toasts.apiError(error)
      emit('refused', refusalText(error, t('caseDetail.decide.refused')))
    }
  },
  onMutate: () => emit('refused', ''),
})

const blockedReason = computed(() => {
  if (heldByOther(props.task)) {
    return t('processTasks.heldByOther', { name: props.task.assignee ?? '' })
  }

  return undefined
})

const submitReason = computed(
  () => blockedReason.value ?? (outcomeValid.value ? undefined : t('processTasks.outcomeMissing')),
)

function update(next: FieldValues): void {
  values.value = merge(values.value, next)
  touched.value = true
  errors.value = {}
}
</script>

<template>
  <form
    v-if="needsForm(task)"
    :id="formId"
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
    <Teleport :to="actionsTo ?? 'body'" :disabled="!actionsTo">
      <div class="flex gap-2">
        <button
          v-if="cancellable && actionsTo"
          key="cancel-first"
          type="button"
          class="btn btn-sm"
          @click="cancel"
        >
          {{ t('processTasks.cancel') }}
        </button>
        <button
          type="submit"
          :form="formId"
          class="btn btn-sm btn-primary"
          :disabled="complete.isPending.value || heldByOther(task) || !outcomeValid"
          :title="submitReason"
          data-testid="task-submit"
        >
          {{ t('processTasks.submit') }}
        </button>
        <button
          v-if="cancellable && !actionsTo"
          key="cancel-last"
          type="button"
          class="btn btn-sm"
          @click="cancel"
        >
          {{ t('processTasks.cancel') }}
        </button>
      </div>
    </Teleport>
  </form>

  <form
    v-else-if="hasOutcomes"
    :id="formId"
    class="flex flex-col gap-3"
    data-testid="task-choice"
    @submit.prevent="complete.mutate(outcomeKey)"
  >
    <TaskOutcomeChoice v-model="outcomeKey" v-model:reason="reasonText" :outcomes="outcomes" />
    <Teleport :to="actionsTo ?? 'body'" :disabled="!actionsTo">
      <div class="flex gap-2">
        <button
          v-if="cancellable && actionsTo"
          key="cancel-first"
          type="button"
          class="btn btn-sm"
          @click="cancel"
        >
          {{ t('processTasks.cancel') }}
        </button>
        <button
          type="submit"
          :form="formId"
          class="btn btn-sm btn-primary"
          :disabled="complete.isPending.value || heldByOther(task) || !outcomeValid"
          :title="submitReason"
          data-testid="task-done"
        >
          {{ t('processTasks.done') }}
        </button>
        <button
          v-if="cancellable && !actionsTo"
          key="cancel-last"
          type="button"
          class="btn btn-sm"
          @click="cancel"
        >
          {{ t('processTasks.cancel') }}
        </button>
      </div>
    </Teleport>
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
      :placeholder="
        actionsTo !== undefined
          ? t('processTasks.decisionReasonExample')
          : t('processTasks.decisionReason')
      "
      :aria-label="t('processTasks.decisionReason')"
      data-testid="task-reason"
    />
    <Teleport :to="actionsTo ?? 'body'" :disabled="!actionsTo">
      <div class="flex gap-2">
        <button
          v-if="cancellable && actionsTo"
          key="cancel-first"
          type="button"
          class="btn btn-sm"
          @click="cancel"
        >
          {{ t('processTasks.cancel') }}
        </button>
        <button
          type="button"
          @click="complete.mutate('approve')"
          class="btn btn-sm btn-primary"
          :disabled="complete.isPending.value || heldByOther(task)"
          :title="blockedReason"
          data-testid="task-approve"
        >
          {{ t('processTasks.approve') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-error"
          :class="actionsTo ? 'ms-4' : ''"
          :disabled="complete.isPending.value || heldByOther(task)"
          :title="blockedReason"
          data-testid="task-reject"
          @click="complete.mutate('reject')"
        >
          {{ t('processTasks.reject') }}
        </button>
        <button
          v-if="cancellable && !actionsTo"
          key="cancel-last"
          type="button"
          class="btn btn-sm"
          @click="cancel"
        >
          {{ t('processTasks.cancel') }}
        </button>
      </div>
    </Teleport>
  </div>

  <div v-else class="contents">
    <Teleport :to="actionsTo ?? 'body'" :disabled="!actionsTo">
      <div class="flex gap-2">
        <button
          v-if="cancellable && actionsTo"
          key="cancel-first"
          type="button"
          class="btn btn-sm"
          @click="cancel"
        >
          {{ t('processTasks.cancel') }}
        </button>
        <button
          type="button"
          @click="complete.mutate(undefined)"
          class="btn btn-sm btn-primary"
          :disabled="complete.isPending.value || heldByOther(task)"
          :title="blockedReason"
          data-testid="task-complete"
        >
          {{ t('processTasks.done') }}
        </button>
        <button
          v-if="cancellable && !actionsTo"
          key="cancel-last"
          type="button"
          class="btn btn-sm"
          @click="cancel"
        >
          {{ t('processTasks.cancel') }}
        </button>
      </div>
    </Teleport>
  </div>
</template>
