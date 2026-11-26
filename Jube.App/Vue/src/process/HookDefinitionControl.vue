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
import type { FormField, RecordValues } from '../formModel/types'
import ProcessPicker from './ProcessPicker.vue'

const props = defineProps<{ field: FormField; values: RecordValues; disabled?: boolean }>()
const emit = defineEmits<{ change: [name: string, value: unknown] }>()
</script>

<template>
  <ProcessPicker
    :id="field.name"
    :model-value="String(values[field.name] ?? '')"
    :label="field.label"
    :disabled="disabled"
    :aria-required="true"
    :data-testid="`field-${field.name}`"
    @update:model-value="(next: string) => emit('change', props.field.name, next)"
  />
</template>
