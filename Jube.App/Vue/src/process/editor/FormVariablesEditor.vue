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
import { useI18n } from 'vue-i18n'
import { formVariableIssue, maximumFormVariables, type FormVariable } from './outcomes'

const props = defineProps<{
  variables: FormVariable[]
  fields: string[]
  prefix: string
  listId: string
}>()
const emit = defineEmits<{ change: [variables: FormVariable[]] }>()

const { t } = useI18n()

function add(): void {
  emit('change', [...props.variables, { variable: '', field: '' }])
}

function remove(index: number): void {
  emit(
    'change',
    props.variables.filter((_row, position) => position !== index),
  )
}

function patch(index: number, change: Partial<FormVariable>): void {
  emit(
    'change',
    props.variables.map((row, position) => (position === index ? { ...row, ...change } : row)),
  )
}
</script>

<template>
  <div class="flex flex-col gap-1">
    <p class="text-sm font-semibold">{{ t('editor.formVariables') }}</p>
    <datalist :id="listId">
      <option v-for="field in fields" :key="field" :value="field"></option>
    </datalist>
    <div v-for="(row, index) in variables" :key="index" class="flex flex-col gap-1">
      <div class="flex flex-wrap items-center gap-1">
        <input
          :value="row.variable"
          type="text"
          maxlength="64"
          class="input input-xs w-32"
          :aria-label="t('editor.variableName')"
          :placeholder="t('editor.variableName')"
          :data-testid="`${prefix}-name-${index}`"
          @change="patch(index, { variable: ($event.target as HTMLInputElement).value })"
        />
        <input
          :value="row.field"
          type="text"
          :list="listId"
          maxlength="100"
          class="input input-xs w-40"
          :aria-label="t('editor.variableField')"
          :placeholder="t('editor.variableField')"
          :data-testid="`${prefix}-field-${index}`"
          @change="patch(index, { field: ($event.target as HTMLInputElement).value })"
        />
        <button
          type="button"
          class="btn btn-ghost btn-xs"
          :aria-label="t('editor.remove')"
          :data-testid="`${prefix}-remove-${index}`"
          @click="remove(index)"
        >
          {{ t('editor.remove') }}
        </button>
      </div>
      <p
        v-if="formVariableIssue(variables, index) !== null"
        role="alert"
        class="text-error text-xs"
      >
        {{ t(`editor.variableIssue.${formVariableIssue(variables, index)}`) }}
      </p>
    </div>
    <div>
      <button
        type="button"
        class="btn btn-xs"
        :disabled="variables.length >= maximumFormVariables"
        :data-testid="`${prefix}-add`"
        @click="add"
      >
        {{ t('editor.addVariable') }}
      </button>
    </div>
  </div>
</template>
