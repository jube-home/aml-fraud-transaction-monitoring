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
import { X } from 'lucide-vue-next'
import { useI18n } from 'vue-i18n'
import type { Pair } from './tryItApi'

const props = defineProps<{ modelValue: Pair[]; testid: string; heading: string }>()
const emit = defineEmits<{ 'update:modelValue': [rows: Pair[]] }>()

const { t } = useI18n()

function change(index: number, field: 'name' | 'value', event: Event): void {
  const next = props.modelValue.map((row) => ({ ...row }))

  next[index]![field] = (event.target as HTMLInputElement).value
  emit('update:modelValue', next)
}

function add(): void {
  emit('update:modelValue', [...props.modelValue, { name: '', value: '' }])
}

function remove(index: number): void {
  emit(
    'update:modelValue',
    props.modelValue.filter((_, position) => position !== index),
  )
}
</script>

<template>
  <fieldset class="fieldset" :data-testid="testid">
    <legend class="fieldset-legend">{{ heading }}</legend>
    <div
      v-for="(row, index) in modelValue"
      :key="index"
      class="flex flex-wrap items-center gap-1"
      :data-testid="`${testid}-row-${index}`"
    >
      <input
        type="text"
        class="input input-sm w-40 font-mono"
        maxlength="64"
        :value="row.name"
        :placeholder="t('editor.tryIt.variableName')"
        :aria-label="t('editor.tryIt.variableName')"
        :data-testid="`${testid}-name-${index}`"
        @input="change(index, 'name', $event)"
      />
      <input
        type="text"
        class="input input-sm min-w-0 flex-1"
        maxlength="1000"
        :value="row.value"
        :placeholder="t('editor.tryIt.variableValue')"
        :aria-label="t('editor.tryIt.variableValue')"
        :data-testid="`${testid}-value-${index}`"
        @input="change(index, 'value', $event)"
      />
      <button
        type="button"
        class="btn btn-ghost btn-xs"
        :aria-label="t('editor.tryIt.removeVariable', { name: row.name })"
        :data-testid="`${testid}-remove-${index}`"
        @click="remove(index)"
      >
        <X class="size-4" aria-hidden="true" />
      </button>
    </div>
    <div>
      <button type="button" class="btn btn-xs" :data-testid="`${testid}-add`" @click="add">
        {{ t('editor.tryIt.addVariable') }}
      </button>
    </div>
  </fieldset>
</template>
