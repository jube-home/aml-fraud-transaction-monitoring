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
import { useFormTemplate } from '../cases/workflowTest/useFormTemplate'
import type { FormField, RecordValues } from './types'

const props = defineProps<{ field: FormField; values: RecordValues; disabled?: boolean }>()

const emit = defineEmits<{ change: [name: string, value: unknown] }>()

const requiredWhen = 2
const compare = 6

const { t } = useI18n()

const { names } = useFormTemplate(computed(() => String(props.values.caseWorkflowFormGuid ?? '')))

const current = computed(() => String(props.values[props.field.name] ?? ''))

const namesAField = computed(() => {
  const kind = Number(props.values.kindId)

  if (props.field.name === 'argument1') return kind === requiredWhen
  if (props.field.name === 'argument2') return kind === compare

  return true
})

const picking = computed(() => namesAField.value && names.value.length > 0)

const matched = computed(() =>
  names.value.find((name) => name.toLowerCase() === current.value.toLowerCase()),
)

function change(event: Event): void {
  emit('change', props.field.name, (event.target as HTMLInputElement | HTMLSelectElement).value)
}
</script>

<template>
  <select
    v-if="picking"
    :id="field.name"
    :key="`select-${names.join('|')}`"
    class="select w-full"
    :value="matched ?? current"
    :disabled="disabled"
    :data-testid="`field-${field.name}`"
    @change="change"
  >
    <option value="" disabled>{{ t('caseTest.chooseField') }}</option>
    <option v-if="current !== '' && !matched" key="missing" :value="current">
      {{ t('caseTest.notInTemplate', { name: current }) }}
    </option>
    <option v-for="name in names" :key="name" :value="name">{{ name }}</option>
  </select>
  <input
    v-else
    :id="field.name"
    key="text"
    type="text"
    class="input w-full"
    :value="current"
    :placeholder="field.placeholder ?? undefined"
    :disabled="disabled"
    :data-testid="`field-${field.name}`"
    @input="change"
  />
</template>
