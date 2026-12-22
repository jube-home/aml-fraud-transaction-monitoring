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
import { computed, ref, toRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation } from '@tanstack/vue-query'
import { FlaskConical, Plus } from 'lucide-vue-next'
import { useToasts } from '../../stores/toasts'
import PanelCard from '../../components/PanelCard.vue'
import { valuesOf, workflowTestApi, type SqlTestResult } from './api'
import CaseTestResult from './CaseTestResult.vue'
import CaseKeyFields from './CaseKeyFields.vue'
import { useFormTemplate } from './useFormTemplate'

const props = defineProps<{
  validatorId: number
  fieldName: string
  formGuid: string
  caseWorkflowId: number
}>()

const { t } = useI18n()
const toasts = useToasts()

const { names } = useFormTemplate(toRef(() => props.formGuid))

const caseKey = ref('')
const caseKeyValue = ref('')
const rows = ref([{ name: props.fieldName, value: '' }])
const result = ref<SqlTestResult | null>(null)

const choices = computed(() => {
  const current = props.fieldName.toLowerCase()

  return names.value.some((name) => name.toLowerCase() === current)
    ? names.value.map((name) => (name.toLowerCase() === current ? props.fieldName : name))
    : [props.fieldName, ...names.value]
})

const test = useMutation({
  mutationFn: () =>
    workflowTestApi.validator(
      props.validatorId,
      caseKey.value.trim(),
      caseKeyValue.value,
      valuesOf(rows.value),
    ),
  onSuccess: (outcome) => {
    result.value = outcome
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <PanelCard :title="t('caseTest.validator.title')" data-testid="validator-test">
    <template #icon>
      <FlaskConical class="size-4" />
    </template>
    <div class="flex flex-col gap-3">
      <p class="max-w-prose text-xs text-secondary">{{ t('caseTest.validator.hint') }}</p>
      <div v-for="(row, index) in rows" :key="index" class="flex flex-wrap items-end gap-2">
        <label class="flex flex-col gap-1 text-sm">
          <span class="label">{{ t('caseTest.name') }}</span>
          <select
            v-if="names.length > 0"
            :key="`select-${choices.join('|')}`"
            v-model="row.name"
            class="select select-sm w-48"
            :data-testid="`validator-test-name-${index}`"
          >
            <option value="" disabled>{{ t('caseTest.chooseField') }}</option>
            <option v-for="name in choices" :key="name" :value="name">{{ name }}</option>
          </select>
          <input
            v-else
            key="text"
            v-model="row.name"
            class="input input-sm w-48"
            :data-testid="`validator-test-name-${index}`"
          />
        </label>
        <label class="flex flex-col gap-1 text-sm">
          <span class="label">{{ t('caseTest.value') }}</span>
          <input
            v-model="row.value"
            class="input input-sm w-64"
            :data-testid="`validator-test-value-${index}`"
          />
        </label>
      </div>
      <div class="flex flex-wrap items-end gap-3">
        <button
          type="button"
          class="btn btn-sm"
          data-testid="validator-test-add"
          @click="rows.push({ name: '', value: '' })"
        >
          <Plus aria-hidden="true" class="size-4" />
          {{ t('caseTest.addValue') }}
        </button>
        <CaseKeyFields
          v-model:case-key="caseKey"
          v-model:case-key-value="caseKeyValue"
          :case-workflow-id="caseWorkflowId"
          testid-prefix="validator-test"
        />
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="test.isPending.value"
          data-testid="validator-test-run"
          @click="test.mutate()"
        >
          {{ t('caseTest.run') }}
        </button>
      </div>
      <CaseTestResult v-if="result" key="result" :result="result" />
    </div>
  </PanelCard>
</template>
