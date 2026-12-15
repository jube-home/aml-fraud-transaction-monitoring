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
import { useQuery } from '@tanstack/vue-query'
import { definitionLabel } from './definitionName'
import { caseType } from './editor/processType'
import { processApi } from './processApi'
import { queryKeys } from '../api/queryKeys'

const props = defineProps<{ modelValue: string; label: string; exclude?: string[] }>()
const emit = defineEmits<{ 'update:modelValue': [value: string] }>()

const { t } = useI18n()

const definitions = useQuery({
  queryKey: [...queryKeys.service('ProcessDefinition'), 'startable'],
  queryFn: () => processApi.list(),
  staleTime: 60_000,
  retry: false,
})

const options = computed(() => {
  const approved = (Array.isArray(definitions.data.value) ? definitions.data.value : [])
    .filter(
      (definition) =>
        definition.kind === 1 &&
        definition.approvedVersionNumber !== null &&
        (definition.processTypeId ?? caseType) === caseType &&
        !(props.exclude ?? []).includes(definition.definitionKey),
    )
    .map((definition) => ({
      key: definition.definitionKey,
      label: definitionLabel(definition.name, definition.definitionKey),
    }))

  const saved = props.modelValue.trim()

  if (saved !== '' && !approved.some((option) => option.key === saved)) {
    approved.unshift({ key: saved, label: saved })
  }

  return approved
})

const value = computed({
  get: () => props.modelValue,
  set: (next: string) => emit('update:modelValue', next),
})
</script>

<template>
  <select v-model="value" class="select select-sm" :aria-label="label">
    <option value="" disabled>{{ t('processBinding.choose') }}</option>
    <option v-for="option in options" :key="option.key" :value="option.key" :title="option.key">
      {{ option.label }}
    </option>
  </select>
</template>
