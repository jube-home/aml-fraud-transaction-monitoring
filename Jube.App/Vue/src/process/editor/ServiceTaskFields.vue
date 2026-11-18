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
import {computed, ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {
  agentNamePattern,
  agentPrefix,
  agentTopic,
  inputNamePattern,
  maximumInputs,
  needsErrorBoundary,
  stepChoices,
  stepInputSuggestions,
  stepSelection,
} from './jubeSteps'
import {
  attachBoundary,
  hasErrorBoundary,
  readInputs,
  readStep,
  writeInputs,
  writeStep,
  type ElementLike,
  type NameValue,
  type Services,
} from './moddleAccess'

const props = defineProps<{ services: Services; element: ElementLike; revision: number }>()

const {t} = useI18n()

const agentChoice = '__agent__'
const choices = stepChoices()

const topic = computed(() => {
  void props.revision

  return readStep(props.element)
})

const selection = computed(() => stepSelection(topic.value))
const agentMode = ref(selection.value.kind === 'agent')
const agentName = ref(selection.value.agentName)
const prompt = ref('')
const rows = ref<NameValue[]>([])

function storedInputs(): NameValue[] {
  return readInputs(props.element)
}

function loadInputs(): void {
  const stored = storedInputs()

  prompt.value = stored.find((row) => row.name === 'prompt')?.value ?? ''
  rows.value = stored.filter((row) => !(isAgent.value && row.name === 'prompt'))
}

const isAgent = computed(() => agentMode.value || selection.value.kind === 'agent')

loadInputs()

watch(
  () => [props.element.id, props.revision] as const,
  () => {
    if (selection.value.kind === 'agent') {
      agentMode.value = true
      agentName.value = selection.value.agentName
    } else if (selection.value.kind !== 'none') {
      agentMode.value = false
    }

    const combined = merged()
    const stored = storedInputs()

    if (JSON.stringify(combined) !== JSON.stringify(stored)) loadInputs()
  },
)

function capitalise(text: string): string {
  return text.charAt(0).toLocaleUpperCase() + text.slice(1)
}

const selectValue = computed(() => (isAgent.value ? agentChoice : selection.value.topic))

function chooseStep(event: Event): void {
  const value = (event.target as HTMLSelectElement).value

  if (value === agentChoice) {
    agentMode.value = true

    const named = agentTopic(agentName.value)

    if (named !== null) writeStep(props.services, props.element, named)

    return
  }

  agentMode.value = false
  writeStep(props.services, props.element, value === '' ? null : value)
}

function commitAgent(): void {
  const named = agentTopic(agentName.value)

  if (named !== null) writeStep(props.services, props.element, named)
}

const agentInvalid = computed(() => agentName.value.trim() !== '' && !agentNamePattern.test(agentName.value.trim()))

function merged(): NameValue[] {
  const named = rows.value.filter((row) => row.name.trim() !== '')

  return isAgent.value && prompt.value.trim() !== '' ? [{name: 'prompt', value: prompt.value}, ...named] : named
}

function commitInputs(): void {
  writeInputs(props.services, props.element, merged())
}

function addInput(): void {
  rows.value = [...rows.value, {name: '', value: ''}]
}

function removeInput(index: number): void {
  rows.value = rows.value.filter((_row, position) => position !== index)
  commitInputs()
}

function changeInput(index: number, patch: Partial<NameValue>): void {
  const row = rows.value[index]

  if (row === undefined) return

  Object.assign(row, patch)
  commitInputs()
}

function inputInvalid(row: NameValue): boolean {
  return row.name.trim() !== '' && !inputNamePattern.test(row.name.trim())
}

const suggestions = computed(() => stepInputSuggestions(isAgent.value ? `${agentPrefix}x` : topic.value))

const missingBoundary = computed(() => {
  void props.revision

  return needsErrorBoundary(topic.value) && !hasErrorBoundary(props.element)
})

function addErrorPath(): void {
  attachBoundary(props.services, props.element, 'error')
}
</script>

<template>
  <div class="flex flex-col gap-3" data-testid="editor-service-task">
    <label class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.whatJubeDoes') }}</span>
      <select class="select select-sm w-full" :value="selectValue" data-testid="editor-step" @change="chooseStep">
        <option value="">{{ t('editor.chooseStep') }}</option>
        <option v-for="choice in choices" :key="choice.topic" :value="choice.topic">
          {{ capitalise(t(choice.messageKey)) }}
        </option>
        <option :value="agentChoice">{{ t('editor.askAgent') }}</option>
        <option v-if="selection.kind === 'other'" :value="selection.topic">{{ selection.topic }}</option>
      </select>
    </label>

    <label v-if="isAgent" class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.agentName') }}</span>
      <input v-model="agentName" type="text" maxlength="100" class="input input-sm w-full"
             :aria-invalid="agentInvalid" data-testid="editor-agent-name" @change="commitAgent"/>
      <span v-if="agentInvalid" role="alert" class="text-error text-xs">{{ t('editor.agentInvalid') }}</span>
    </label>

    <label v-if="isAgent" class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.agentPrompt') }}</span>
      <textarea v-model="prompt" class="textarea textarea-sm w-full" rows="4" data-testid="editor-agent-prompt"
                @change="commitInputs"></textarea>
      <span class="text-base-content/70 text-xs">{{ t('editor.agentPromptHint') }}</span>
    </label>

    <fieldset class="fieldset" data-testid="editor-inputs">
      <legend class="fieldset-legend">{{ t('editor.stepInputs') }}</legend>
      <p class="text-base-content/70 text-xs">{{ t('editor.stepInputsHint') }}</p>
      <datalist id="editor-input-names">
        <option v-for="name in suggestions" :key="name" :value="name"></option>
      </datalist>
      <div v-for="(row, index) in rows" :key="index" class="flex flex-wrap items-center gap-1">
        <input :value="row.name" type="text" list="editor-input-names" maxlength="64" class="input input-xs w-28"
               :aria-label="t('editor.inputName')" :placeholder="t('editor.inputName')"
               :aria-invalid="inputInvalid(row)" :data-testid="`editor-input-name-${index}`"
               @change="changeInput(index, {name: ($event.target as HTMLInputElement).value})"/>
        <input :value="row.value" type="text" class="input input-xs w-40" :aria-label="t('editor.inputValue')"
               :placeholder="t('editor.inputValue')" :data-testid="`editor-input-value-${index}`"
               @change="changeInput(index, {value: ($event.target as HTMLInputElement).value})"/>
        <button type="button" class="btn btn-ghost btn-xs" :aria-label="t('editor.remove')"
                :data-testid="`editor-input-remove-${index}`" @click="removeInput(index)">{{ t('editor.remove') }}
        </button>
      </div>
      <div>
        <button type="button" class="btn btn-xs" :disabled="rows.length >= maximumInputs"
                data-testid="editor-input-add" @click="addInput">{{ t('editor.addInput') }}
        </button>
      </div>
    </fieldset>

    <div v-if="missingBoundary" role="status" class="alert alert-warning alert-soft flex-col items-start text-sm"
         data-testid="editor-boundary-warning">
      <p>{{ t('editor.errorPathMissing') }}</p>
      <button type="button" class="btn btn-xs" data-testid="editor-add-error-path" @click="addErrorPath">
        {{ t('editor.addErrorPath') }}
      </button>
    </div>
  </div>
</template>
