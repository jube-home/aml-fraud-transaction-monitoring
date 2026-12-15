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
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { FileText } from 'lucide-vue-next'
import { ApiError } from '../../api/useApi'
import PanelCard from '../../components/PanelCard.vue'
import { useDebounced } from '../../composables/useDebounced'
import TemplateForm from '../../datasource/TemplateForm.vue'
import { merge, type FieldValues } from '../../datasource/templateForm'
import { useToasts } from '../../stores/toasts'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import { noteDecision, noteGateRefusal } from './decisionApi'
import { operationsApi, type Choice } from './operationsApi'
import { refusalText } from './refusalText'
import type { CaseDetail } from './types'
import { queryKeys } from '../../api/queryKeys'

const props = defineProps<{ open: boolean; detail: CaseDetail; formId: number; forms: Choice[] }>()

const emit = defineEmits<{ close: []; choose: [id: number] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const choiceId = useId()
const values = ref<FieldValues>({})
const errors = ref<Record<string, string>>({})
const problem = ref('')
const settled = useDebounced(values, 300)

watch(
  () => [props.open, props.formId],
  () => {
    values.value = {}
    errors.value = {}
    problem.value = ''
  },
)

const rendered = useQuery({
  queryKey: computed(
    () => ['service', 'Case', 'form', props.detail.id, props.formId, settled.value] as const,
  ),
  queryFn: ({ signal }) =>
    operationsApi.renderForm(props.detail.id, props.formId, settled.value, signal),
  enabled: computed(() => props.open && props.formId !== 0),
  placeholderData: keepPreviousData,
  retry: false,
})

const submit = useMutation({
  mutationFn: () =>
    operationsApi.submitForm({
      caseWorkflowFormId: props.formId,
      caseId: props.detail.id,
      caseKey: props.detail.caseKey ?? '',
      caseKeyValue: props.detail.caseKeyValue ?? '',
      payload: values.value,
    }),
  onSuccess: (result) => {
    if (noteDecision(result, toasts, t, client, props.detail.id)) {
      emit('close')

      return
    }

    toasts.success(t('caseDetail.forms.submitted'))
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

    if (noteGateRefusal(error, notices, t)) return

    if (error instanceof ApiError && error.kind === 'validation') {
      const drawn = new Set(rendered.data.value?.visibleFields ?? [])
      const found: Record<string, string> = {}
      const rest: string[] = []

      for (const [key, messages] of Object.entries(error.fieldErrors)) {
        const name = key.startsWith('Payload.') ? key.slice('Payload.'.length) : key

        found[name] = messages[0] ?? ''
        if (!drawn.has(name)) rest.push(...messages)
      }

      errors.value = found
      problem.value =
        Object.keys(found).length > 0
          ? rest.join(' ')
          : refusalText(error, t('caseDetail.decide.refused'))
    } else {
      toasts.apiError(error)
      problem.value = refusalText(error, t('caseDetail.decide.refused'))
    }
  },
})

const chosen = computed(() => props.forms.find((choice) => choice.id === props.formId) ?? null)
const formName = computed(() => chosen.value?.name ?? '')

const discard = useDiscardAsk()
const dirty = computed(() => Object.keys(values.value).length > 0)

async function choose(event: Event): Promise<void> {
  const select = event.target as HTMLSelectElement
  const next = Number(select.value)

  if (dirty.value) {
    select.value = String(props.formId)

    if (!(await discard())) return
  }

  emit('choose', next)
}

function update(next: FieldValues): void {
  values.value = merge(values.value, next)
  errors.value = {}
}

const drawn = computed(() => !rendered.isPending.value && !rendered.isError.value)

const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)
</script>

<template>
  <DecideDialog
    :open="open"
    size="lg"
    :title="t('caseDetail.decide.tile.openForm.label')"
    :subtitle="subtitle"
    :problem="problem"
    :icon="FileText"
    testid="case-forms-dialog"
    :dirty="dirty"
    @close="emit('close')"
  >
    <PanelCard compact class="min-w-0" :title="t('caseDetail.decide.startCard.form')">
      <div class="flex min-w-0 flex-col gap-1">
        <label class="text-xs text-base-content/70" :for="choiceId">
          {{ t('caseDetail.decide.startCard.chooseForm') }}
        </label>
        <select
          :id="choiceId"
          :value="formId"
          class="select select-sm w-full min-w-0"
          :disabled="submit.isPending.value"
          data-testid="case-form-choice"
          @change="choose"
        >
          <option :value="0" disabled>{{ t('caseDetail.decide.startCard.chooseForm') }}</option>
          <option v-for="choice in forms" :key="choice.id" :value="choice.id" dir="auto">
            {{ choice.name }}
          </option>
        </select>
      </div>
    </PanelCard>

    <PanelCard v-if="chosen !== null" key="chosen" compact class="min-w-0" :title="formName">
      <div v-if="rendered.isPending.value" key="drawing" class="skeleton h-40 w-full"></div>
      <div v-else-if="rendered.isError.value" key="failed" role="alert" class="alert alert-error">
        <span>{{ t('caseDetail.forms.drawFailed') }}</span>
      </div>
      <form
        v-else
        id="case-form-entry"
        key="form"
        class="flex flex-col gap-4"
        data-testid="case-form"
        @submit.prevent="submit.mutate()"
      >
        <TemplateForm
          :html="rendered.data.value?.html ?? ''"
          :visible-fields="rendered.data.value?.visibleFields"
          :values="values"
          :errors="errors"
          :label="formName"
          @update:values="update"
        />
      </form>
    </PanelCard>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        type="submit"
        form="case-form-entry"
        class="btn btn-sm btn-primary"
        :disabled="chosen === null || !drawn || submit.isPending.value"
        :title="rendered.isError.value ? t('caseDetail.forms.drawFailed') : undefined"
        data-testid="case-form-submit"
      >
        {{ t('caseDetail.forms.submit') }}
      </button>
    </template>
  </DecideDialog>
</template>
