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
import { computed, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { keepPreviousData, useQuery } from '@tanstack/vue-query'
import { GitBranch } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import { useDebounced } from '../../composables/useDebounced'
import TemplateForm from '../../datasource/TemplateForm.vue'
import { merge, type FieldValues } from '../../datasource/templateForm'
import { definitionLabel } from '../../process/definitionName'
import type { OfferedProcess } from '../../process/offerApi'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import { operationsApi } from './operationsApi'
import { refusalText } from './refusalText'
import { useProcessStart } from './useProcessStart'

const props = defineProps<{
  open: boolean
  caseId: number
  caseKey?: string | null
  caseKeyValue?: string | null
  startable: OfferedProcess[]
  initialKey?: string
}>()

const emit = defineEmits<{ close: []; choose: [key: string] }>()

const { t } = useI18n()
const formElementId = useId()
const choiceId = useId()
const values = ref<FieldValues>({})
const errors = ref<Record<string, string>>({})
const problem = ref('')
const settled = useDebounced(values, 300)

const picked = computed(
  () => props.startable.find((definition) => definition.definitionKey === props.initialKey) ?? null,
)
const needsForm = computed(() => picked.value?.startFormGuid != null)
const formId = computed(() => picked.value?.startFormId ?? null)
const formMissing = computed(() => needsForm.value && formId.value === null)
const subtitle = computed(() =>
  caseSubtitle(props.caseId, props.caseKey ?? null, props.caseKeyValue ?? null),
)

const { start, renew } = useProcessStart({
  caseId: () => props.caseId,
  onStarted: () => emit('close'),
  onStarting: () => {
    problem.value = ''
  },
  onRefused: (error) => {
    problem.value = refusalText(error, t('caseDetail.decide.refused'))
  },
  onInvalid: (fieldErrors) => {
    const found: Record<string, string> = {}

    for (const [key, messages] of Object.entries(fieldErrors)) {
      found[key.startsWith('Payload.') ? key.slice('Payload.'.length) : key] = messages[0] ?? ''
    }

    errors.value = found
  },
})

watch(
  () => [props.open, props.initialKey] as const,
  ([open]) => {
    if (!open) return

    renew()
    values.value = {}
    errors.value = {}
    problem.value = ''
  },
)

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

function submit(): void {
  if (picked.value === null) return

  start.mutate({
    definitionKey: picked.value.definitionKey,
    entry:
      formId.value === null
        ? null
        : {
            caseWorkflowFormId: formId.value,
            caseId: props.caseId,
            caseKey: props.caseKey ?? '',
            caseKeyValue: props.caseKeyValue ?? '',
            payload: values.value as Record<string, string>,
          },
  })
}

const discard = useDiscardAsk()
const dirty = computed(() => Object.keys(values.value).length > 0)

async function choose(event: Event): Promise<void> {
  const select = event.target as HTMLSelectElement
  const next = select.value

  if (dirty.value) {
    select.value = props.initialKey ?? ''

    if (!(await discard())) return
  }

  emit('choose', next)
}

function update(next: FieldValues): void {
  values.value = merge(values.value, next)
  errors.value = {}
}
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('processInstances.startTitle')"
    :subtitle="subtitle"
    :problem="problem"
    :icon="GitBranch"
    size="md"
    testid="case-process-start-dialog"
    :dirty="dirty"
    @close="emit('close')"
  >
    <PanelCard compact class="min-w-0" :title="t('caseDetail.decide.startCard.process')">
      <div class="flex min-w-0 flex-col gap-1">
        <label class="text-xs text-base-content/70" :for="choiceId">
          {{ t('processInstances.startPlaceholder') }}
        </label>
        <select
          :id="choiceId"
          :value="initialKey ?? ''"
          class="select select-sm w-full min-w-0"
          :disabled="start.isPending.value"
          data-testid="case-process-choice"
          @change="choose"
        >
          <option value="" disabled>{{ t('processInstances.startPlaceholder') }}</option>
          <option
            v-for="definition in startable"
            :key="definition.definitionKey"
            :value="definition.definitionKey"
            :title="definition.definitionKey"
            dir="auto"
          >
            {{ definitionLabel(definition.definitionName, definition.definitionKey) }}
          </option>
        </select>
      </div>
    </PanelCard>

    <PanelCard
      v-if="picked !== null"
      key="chosen"
      compact
      class="min-w-0"
      :title="picked.startFormName ?? definitionLabel(picked.definitionName, picked.definitionKey)"
    >
      <form
        :id="formElementId"
        class="flex min-w-0 flex-col gap-4"
        data-testid="case-process-start-form"
        @submit.prevent="submit()"
      >
        <p
          v-if="formMissing"
          key="missing"
          role="alert"
          class="alert alert-warning alert-soft text-sm"
          data-testid="case-process-start-form-missing"
        >
          {{ t('processInstances.startFormMissing') }}
        </p>
        <template v-else-if="needsForm">
          <div v-if="rendered.isPending.value" key="loading" class="skeleton h-32 w-full"></div>
          <p
            v-else-if="rendered.isError.value"
            key="failed"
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
            :label="picked.startFormName ?? picked.definitionName ?? ''"
            @update:values="update"
          />
        </template>
        <p v-else key="ready" class="text-sm text-base-content/70" data-testid="case-process-ready">
          {{ t('caseDetail.decide.startCard.processReady') }}
        </p>
      </form>
    </PanelCard>
    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        type="submit"
        :form="formElementId"
        class="btn btn-sm btn-primary"
        :disabled="picked === null || formMissing || start.isPending.value"
        data-testid="case-process-start-button"
      >
        {{ t('processInstances.startAction') }}
      </button>
    </template>
  </DecideDialog>
</template>
