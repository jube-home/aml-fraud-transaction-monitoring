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
import { isVariableName } from './conditionGrammar'
import { parseVariables, serialiseVariables, variablesProperty } from './processVariables'
import {
  readProcessProperties,
  writeProcessProperties,
  type ElementLike,
  type Services,
} from './moddleAccess'

const props = defineProps<{
  services: Services
  element: ElementLike
  revision: number
}>()

const { t } = useI18n()

const stored = computed(() => {
  void props.revision

  return parseVariables(readProcessProperties(props.element)[variablesProperty]).join(', ')
})

const entered = ref(stored.value)

watch(stored, (value) => (entered.value = value))

const invalid = computed(() =>
  parseVariables(entered.value).some(
    (name) => !isVariableName(name) || name.toLowerCase().startsWith('jube'),
  ),
)

function commit(): void {
  if (invalid.value) return

  writeProcessProperties(props.services, props.element, {
    [variablesProperty]: serialiseVariables(parseVariables(entered.value)),
  })
}
</script>

<template>
  <label class="flex flex-col gap-1 text-sm" data-testid="editor-process-variables">
    <span class="font-semibold">{{ t('editor.processVariables') }}</span>
    <input
      v-model="entered"
      type="text"
      class="input input-sm w-full font-mono"
      :aria-invalid="invalid"
      data-testid="editor-process-variables-input"
      @change="commit"
    />
    <span class="text-base-content/70 text-xs">{{ t('editor.processVariablesHint') }}</span>
    <span v-if="invalid" role="alert" class="text-error text-xs">{{
      t('editor.processVariablesInvalid')
    }}</span>
  </label>
</template>
