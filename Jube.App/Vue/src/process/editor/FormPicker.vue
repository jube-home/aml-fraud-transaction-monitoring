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
import { formGuidPattern } from './outcomes'
import type { ProcessCaseForm } from '../processApi'

const props = defineProps<{ forms: ProcessCaseForm[]; guid: string; testid: string }>()
const emit = defineEmits<{ change: [guid: string] }>()

const { t } = useI18n()

const current = computed(() => props.guid.trim())

const known = computed(() =>
  props.forms.some((form) => form.formGuid.toLowerCase() === current.value.toLowerCase()),
)
const unknown = computed(() => current.value !== '' && !known.value)
const malformed = computed(() => unknown.value && !formGuidPattern.test(current.value))

function choose(event: Event): void {
  emit('change', (event.target as HTMLSelectElement).value)
}
</script>

<template>
  <div class="flex flex-col gap-1">
    <select
      class="select select-sm w-full"
      :value="unknown ? '' : current"
      :aria-label="t('editor.form')"
      :data-testid="testid"
      @change="choose"
    >
      <option value="">{{ unknown ? t('editor.formReplace') : t('editor.formNone') }}</option>
      <option v-for="form in forms" :key="form.formGuid" :value="form.formGuid">
        {{ form.name }} ({{ form.workflowName }})
      </option>
    </select>
    <template v-if="unknown">
      <input
        type="text"
        readonly
        class="input input-sm w-full"
        :value="current"
        :aria-label="t('editor.formGuid')"
        :data-testid="`${testid}-unknown`"
      />
      <p
        role="alert"
        class="alert alert-warning alert-soft text-sm"
        :data-testid="`${testid}-warning`"
      >
        {{ malformed ? t('editor.formInvalid') : t('editor.formUnknown') }}
      </p>
    </template>
  </div>
</template>
