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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import FormPicker from './FormPicker.vue'
import FormVariablesEditor from './FormVariablesEditor.vue'
import type { ProcessCaseForm } from '../processApi'
import {
  readProcessProperties,
  writeProcessProperties,
  type ElementLike,
  type Services,
} from './moddleAccess'
import {
  formVariableIssue,
  parseFormVariables,
  serialiseFormVariables,
  type FormVariable,
} from './outcomes'

const startFormProperty = 'jube.startForm'
const startVariablesProperty = 'jube.startFormVariables'

const props = defineProps<{
  services: Services
  element: ElementLike
  revision: number
  forms?: ProcessCaseForm[]
}>()

const { t } = useI18n()

const stored = computed(() => {
  void props.revision

  return readProcessProperties(props.element)
})

const guid = ref(stored.value[startFormProperty] ?? '')
const variables = ref<FormVariable[]>(parseFormVariables(stored.value[startVariablesProperty]))

const choices = computed(() => props.forms ?? [])

const fields = computed(
  () =>
    choices.value.find((form) => form.formGuid.toLowerCase() === guid.value.trim().toLowerCase())
      ?.fields ?? [],
)

function validVariables(): FormVariable[] {
  return variables.value.filter((_row, index) => formVariableIssue(variables.value, index) === null)
}

watch(
  () => [props.element.id, props.revision] as const,
  () => {
    guid.value = stored.value[startFormProperty] ?? ''

    if (
      serialiseFormVariables(validVariables()) !== (stored.value[startVariablesProperty] ?? null)
    ) {
      variables.value = parseFormVariables(stored.value[startVariablesProperty])
    }
  },
)

function commitForm(next: string): void {
  guid.value = next.trim()

  writeProcessProperties(props.services, props.element, {
    [startFormProperty]: guid.value === '' ? null : guid.value,
    [startVariablesProperty]: guid.value === '' ? null : serialiseFormVariables(validVariables()),
  })

  if (guid.value === '') variables.value = []
}

function changeVariables(next: FormVariable[]): void {
  variables.value = next

  writeProcessProperties(props.services, props.element, {
    [startVariablesProperty]: serialiseFormVariables(validVariables()),
  })
}
</script>

<template>
  <fieldset class="fieldset" data-testid="editor-start-form">
    <legend class="fieldset-legend">{{ t('editor.startForm') }}</legend>
    <p class="text-base-content/70 text-xs">{{ t('editor.startFormHint') }}</p>
    <FormPicker
      :forms="choices"
      :guid="guid"
      testid="editor-start-form-select"
      @change="commitForm"
    />
    <FormVariablesEditor
      v-if="guid !== ''"
      :variables="variables"
      :fields="fields"
      prefix="editor-start-variable"
      list-id="editor-start-form-fields"
      @change="changeVariables"
    />
  </fieldset>
</template>
