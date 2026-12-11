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
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation } from '@tanstack/vue-query'
import { FlaskConical } from 'lucide-vue-next'
import { useToasts } from '../../stores/toasts'
import PanelCard from '../../components/PanelCard.vue'
import { workflowTestApi, type SqlTestResult } from './api'
import CaseTestResult from './CaseTestResult.vue'
import CaseKeyFields from './CaseKeyFields.vue'

const props = defineProps<{ itemId: number; caseWorkflowId: number }>()

const { t } = useI18n()
const toasts = useToasts()

const conditionId = ref('1')
const caseKey = ref('')
const caseKeyValue = ref('')
const result = ref<SqlTestResult | null>(null)

const test = useMutation({
  mutationFn: () =>
    workflowTestApi.checklistItem(
      props.itemId,
      Number(conditionId.value),
      caseKey.value.trim(),
      caseKeyValue.value,
    ),
  onSuccess: (outcome) => {
    result.value = outcome
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <PanelCard :title="t('caseTest.item.title')" data-testid="item-test">
    <template #icon>
      <FlaskConical class="size-4" />
    </template>
    <div class="flex flex-col gap-3">
      <p class="max-w-prose text-xs text-secondary">{{ t('caseTest.item.hint') }}</p>
      <div class="flex flex-wrap items-end gap-3">
        <label class="flex flex-col gap-1 text-sm">
          <span class="label">{{ t('caseTest.item.condition') }}</span>
          <select
            v-model="conditionId"
            class="select select-sm w-48"
            data-testid="item-test-condition"
          >
            <option value="1">{{ t('caseTest.item.show') }}</option>
            <option value="2">{{ t('caseTest.item.validate') }}</option>
          </select>
        </label>
        <CaseKeyFields
          v-model:case-key="caseKey"
          v-model:case-key-value="caseKeyValue"
          :case-workflow-id="caseWorkflowId"
          testid-prefix="item-test"
        />
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="test.isPending.value"
          data-testid="item-test-run"
          @click="test.mutate()"
        >
          {{ t('caseTest.run') }}
        </button>
      </div>
      <CaseTestResult v-if="result" key="result" :result="result" />
    </div>
  </PanelCard>
</template>
