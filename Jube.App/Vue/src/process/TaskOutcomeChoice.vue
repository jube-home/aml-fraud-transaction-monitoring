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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { TaskOutcome } from './taskApi'

const props = defineProps<{ outcomes: TaskOutcome[]; modelValue: string; reason: string }>()
const emit = defineEmits<{
  'update:modelValue': [value: string]
  'update:reason': [value: string]
}>()

const { t } = useI18n()

const radios = computed(() => props.outcomes.length <= 3)
const chosen = computed(() => props.outcomes.find((outcome) => outcome.key === props.modelValue))
const reasonRequired = computed(() => chosen.value?.needsReason === true)

const value = computed({
  get: () => props.modelValue,
  set: (next: string) => emit('update:modelValue', next),
})

const reasonValue = computed({
  get: () => props.reason,
  set: (next: string) => emit('update:reason', next),
})
</script>

<template>
  <div class="flex flex-col gap-2" data-testid="task-outcomes">
    <fieldset v-if="radios" class="fieldset" data-testid="task-outcome-radios">
      <legend class="fieldset-legend">{{ t('processTasks.outcomeLabel') }}</legend>
      <label v-for="outcome in outcomes" :key="outcome.key" class="flex items-center gap-2 text-sm">
        <input
          v-model="value"
          type="radio"
          class="radio radio-sm"
          name="task-outcome"
          :value="outcome.key"
          :data-testid="`task-outcome-${outcome.key}`"
        />
        {{ outcome.label }}
      </label>
    </fieldset>
    <fieldset v-else class="fieldset">
      <label class="label" for="task-outcome-select">{{ t('processTasks.outcomeLabel') }}</label>
      <select
        id="task-outcome-select"
        v-model="value"
        class="select select-sm w-96 max-w-full"
        data-testid="task-outcome-select"
      >
        <option value="" disabled>{{ t('processTasks.outcomeChoose') }}</option>
        <option v-for="outcome in outcomes" :key="outcome.key" :value="outcome.key">
          {{ outcome.label }}
        </option>
      </select>
    </fieldset>
    <input
      v-model="reasonValue"
      type="text"
      maxlength="1000"
      class="input input-sm w-96 max-w-full"
      :required="reasonRequired"
      :placeholder="
        reasonRequired ? t('processTasks.outcomeReasonRequired') : t('processTasks.outcomeReason')
      "
      :aria-label="
        reasonRequired ? t('processTasks.outcomeReasonRequired') : t('processTasks.outcomeReason')
      "
      data-testid="task-outcome-reason"
    />
  </div>
</template>
