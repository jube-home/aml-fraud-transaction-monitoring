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
import { GitBranch } from 'lucide-vue-next'
import { ApiError } from '../../api/useApi'
import { useDebounced } from '../../composables/useDebounced'
import TemplateForm from '../../datasource/TemplateForm.vue'
import { merge, type FieldValues } from '../../datasource/templateForm'
import { definitionLabel } from '../../process/definitionName'
import { instanceApi, instanceKey } from '../../process/instanceApi'
import { offerKey, type OfferedProcess } from '../../process/offerApi'
import { searchKey } from '../../process/searchApi'
import { taskListKey } from '../../process/taskApi'
import { useToasts } from '../../stores/toasts'
import DecideDialog from './DecideDialog.vue'
import { operationsApi } from './operationsApi'
import { queryKeys } from '../../api/queryKeys'

const props = defineProps<{
  open: boolean
  caseId: number
  caseKey?: string | null
  caseKeyValue?: string | null
  startable: OfferedProcess[]
  initialKey?: string
}>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const chosen = ref('')
const requestId = ref(crypto.randomUUID())
const values = ref<FieldValues>({})
const errors = ref<Record<string, string>>({})
const settled = useDebounced(values, 300)

const picked = computed(
  () => props.startable.find((definition) => definition.definitionKey === chosen.value) ?? null,
)
const needsForm = computed(() => picked.value?.startFormGuid != null)
const formId = computed(() => picked.value?.startFormId ?? null)
const formMissing = computed(() => needsForm.value && formId.value === null)

watch(
  () => props.open,
  (open) => {
    if (!open) return

    chosen.value = props.initialKey ?? ''
    requestId.value = crypto.randomUUID()
  },
)

watch(chosen, () => {
  requestId.value = crypto.randomUUID()
  values.value = {}
  errors.value = {}
})

const rendered = useQuery({
  queryKey: computed(
    () =>
      [
        'service',
        'ProcessInstance',
        'startForm',
        props.caseId,
        formId.value,
        settled.value,
      ] as const,
  ),
  queryFn: ({ signal }) =>
    operationsApi.renderForm(
      props.caseId,
      formId.value as number,
      settled.value as Record<string, string>,
      signal,
    ),
  enabled: computed(() => props.open && formId.value !== null),
  placeholderData: keepPreviousData,
  retry: false,
})

const nextStepRefreshDelays = [800, 2500, 6000]

function refreshNextStep(): void {
  void client.invalidateQueries({ queryKey: taskListKey })

  for (const delay of nextStepRefreshDelays) {
    setTimeout(() => {
      void client.invalidateQueries({ queryKey: taskListKey })
      void client.invalidateQueries({ queryKey: searchKey })
      void client.invalidateQueries({ queryKey: instanceKey })
    }, delay)
  }
}

const start = useMutation({
  mutationFn: () =>
    instanceApi.start(
      chosen.value,
      String(props.caseId),
      requestId.value,
      formId.value === null
        ? null
        : {
            caseWorkflowFormId: formId.value,
            caseId: props.caseId,
            caseKey: props.caseKey ?? '',
            caseKeyValue: props.caseKeyValue ?? '',
            payload: values.value as Record<string, string>,
          },
    ),
  onSuccess: () => {
    toasts.success(t('processInstances.startedToast'))
    void client.invalidateQueries({ queryKey: instanceKey })
    void client.invalidateQueries({ queryKey: searchKey })
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    refreshNextStep()
    emit('close')
  },
  onError: (error) => {
    if (error instanceof ApiError && error.kind === 'validation') {
      const found: Record<string, string> = {}

      for (const [key, messages] of Object.entries(error.fieldErrors)) {
        found[key.startsWith('Payload.') ? key.slice('Payload.'.length) : key] = messages[0] ?? ''
      }

      errors.value = found

      return
    }

    toasts.apiError(error)
    void client.invalidateQueries({ queryKey: offerKey })
  },
})

function update(next: FieldValues): void {
  values.value = merge(values.value, next)
  errors.value = {}
}
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('processInstances.startTitle')"
    :icon="GitBranch"
    testid="case-process-start-dialog"
    @close="emit('close')"
  >
    <form
      class="flex flex-col gap-4"
      data-testid="case-process-start"
      @submit.prevent="start.mutate()"
    >
      <fieldset class="fieldset">
        <label class="label" for="case-process-choice">{{
          t('processInstances.startLabel')
        }}</label>
        <select
          id="case-process-choice"
          v-model="chosen"
          class="select select-sm w-full"
          data-testid="case-process-choice"
        >
          <option value="" disabled>{{ t('processInstances.startPlaceholder') }}</option>
          <option
            v-for="definition in startable"
            :key="definition.definitionKey"
            :value="definition.definitionKey"
            :title="definition.definitionKey"
          >
            {{ definitionLabel(definition.definitionName, definition.definitionKey) }}
          </option>
        </select>
      </fieldset>
      <p
        v-if="formMissing"
        role="alert"
        class="alert alert-warning alert-soft text-sm"
        data-testid="case-process-start-form-missing"
      >
        {{ t('processInstances.startFormMissing') }}
      </p>
      <template v-else-if="needsForm">
        <div v-if="rendered.isPending.value" class="skeleton h-32 w-full"></div>
        <p
          v-else-if="rendered.isError.value"
          role="alert"
          class="text-sm"
          data-testid="case-process-start-form-failed"
        >
          {{ t('processInstances.startFormFailed') }}
        </p>
        <TemplateForm
          v-else
          :html="rendered.data.value?.html ?? ''"
          :visible-fields="rendered.data.value?.visibleFields"
          :values="values"
          :errors="errors"
          :label="picked?.startFormName ?? picked?.definitionName ?? ''"
          @update:values="update"
        />
      </template>
      <div class="flex justify-end gap-2">
        <button type="button" class="btn btn-sm" @click="emit('close')">
          {{ t('caseDetail.decide.cancel') }}
        </button>
        <button
          type="submit"
          class="btn btn-sm btn-primary"
          :disabled="chosen === '' || formMissing || start.isPending.value"
          data-testid="case-process-start-button"
        >
          {{ t('processInstances.startAction') }}
        </button>
      </div>
    </form>
  </DecideDialog>
</template>
