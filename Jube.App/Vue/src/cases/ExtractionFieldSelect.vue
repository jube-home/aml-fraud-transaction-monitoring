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
import type { SourceField } from './extractionSourceApi'

const props = defineProps<{
  fields: SourceField[]
  modelValue: string
  label: string
  placeholder: string
  taken?: string[]
  disabled?: boolean
}>()

const emit = defineEmits<{ 'update:modelValue': [value: string] }>()

const groups = computed(() => [...new Set(props.fields.map((field) => field.group))].sort())

const unknown = computed(
  () => !!props.modelValue && !props.fields.some((field) => field.id === props.modelValue),
)

function choose(event: Event): void {
  emit('update:modelValue', (event.target as HTMLSelectElement).value)
}
</script>

<template>
  <select
    class="select select-sm min-w-0 flex-1"
    :value="modelValue"
    :aria-label="label"
    :disabled="disabled"
    @change="choose"
  >
    <option value="" :selected="!modelValue">{{ placeholder }}</option>
    <option v-if="unknown" :value="modelValue" selected>{{ modelValue }}</option>
    <optgroup v-for="group in groups" :key="group" :label="group">
      <option
        v-for="field in fields.filter((item) => item.group === group)"
        :key="field.id"
        :value="field.id"
        :selected="field.id === modelValue"
        :disabled="field.id !== modelValue && taken?.includes(field.id)"
      >
        {{ field.id }}
      </option>
    </optgroup>
  </select>
</template>
