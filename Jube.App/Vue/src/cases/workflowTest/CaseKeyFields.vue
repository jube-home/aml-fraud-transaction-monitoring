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
import { toRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { useCaseKeys } from './useFormTemplate'

const props = defineProps<{
  caseWorkflowId: number
  caseKey: string
  caseKeyValue: string
  testidPrefix: string
}>()

const emit = defineEmits<{
  'update:caseKey': [key: string]
  'update:caseKeyValue': [value: string]
}>()

const { t } = useI18n()
const keys = useCaseKeys(toRef(() => props.caseWorkflowId))

const entered = (event: Event) => (event.target as HTMLInputElement | HTMLSelectElement).value
</script>

<template>
  <label class="flex flex-col gap-1 text-sm">
    <span class="label">{{ t('caseTest.caseKey') }}</span>
    <select
      v-if="keys.length > 0"
      key="select"
      class="select select-sm w-48"
      :value="caseKey"
      :data-testid="`${testidPrefix}-key`"
      @change="emit('update:caseKey', entered($event))"
    >
      <option value="">{{ t('caseTest.noCaseKey') }}</option>
      <option v-for="name in keys" :key="name" :value="name">{{ name }}</option>
    </select>
    <input
      v-else
      key="text"
      class="input input-sm w-48"
      :value="caseKey"
      :data-testid="`${testidPrefix}-key`"
      @input="emit('update:caseKey', entered($event))"
    />
  </label>
  <label class="flex flex-col gap-1 text-sm">
    <span class="label">{{ t('caseTest.caseKeyValue') }}</span>
    <input
      class="input input-sm w-64"
      :value="caseKeyValue"
      :data-testid="`${testidPrefix}-key-value`"
      @input="emit('update:caseKeyValue', entered($event))"
    />
  </label>
</template>
