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
import { useId } from 'vue'
import { useI18n } from 'vue-i18n'

defineProps<{ modelValue: string; label?: string; testid?: string }>()

const emit = defineEmits<{ 'update:modelValue': [value: string] }>()

const { t } = useI18n()
const id = useId()
</script>

<template>
  <label class="flex flex-col gap-1" :for="id">
    <span class="label text-xs">{{ label ?? t('grid.filter') }}</span>
    <input
      :id="id"
      type="search"
      class="input input-sm w-full max-w-sm"
      :value="modelValue"
      :data-testid="testid ?? 'grid-filter'"
      @input="emit('update:modelValue', ($event.target as HTMLInputElement).value)"
    />
  </label>
</template>
