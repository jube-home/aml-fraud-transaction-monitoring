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
import DurationField from './DurationField.vue'
import {
  formGuidOf,
  formGuidPattern,
  formKeyOf,
  formVariableIssue,
  maximumFormVariables,
  maximumOutcomes,
  outcomeIssue,
  parseFormVariables,
  parseOutcomes,
  serialiseFormVariables,
  serialiseOutcomes,
  suggestKey,
  type FormVariable,
  type Outcome,
} from './outcomes'
import {
  readAttr,
  readDocumentation,
  readProperties,
  writeAttrs,
  writeDocumentation,
  writeProperties,
  type ElementLike,
  type Services,
} from './moddleAccess'

const props = defineProps<{ services: Services; element: ElementLike; revision: number; roles: string[] }>()

const {t} = useI18n()

const groupPattern = /^[A-Za-z0-9 _.,-]{1,200}$/

const properties = computed(() => {
  void props.revision

  return readProperties(props.element)
})

const instruction = ref(readDocumentation(props.element))
const who = ref(readAttr(props.element.businessObject, 'candidateGroups'))
const guid = ref(formGuidOf(readAttr(props.element.businessObject, 'formKey')))
const outcomes = ref<Outcome[]>(parseOutcomes(properties.value['jube.outcomes'], properties.value['jube.outcomeNeedsReason']))
const variables = ref<FormVariable[]>(parseFormVariables(properties.value['jube.formVariables']))

watch(
  () => [props.element.id, props.revision] as const,
  () => {
    instruction.value = readDocumentation(props.element)
    who.value = readAttr(props.element.businessObject, 'candidateGroups')
    guid.value = formGuidOf(readAttr(props.element.businessObject, 'formKey'))

    const stored = serialiseOutcomes(validOutcomes())

    if (
      stored.outcomes !== (properties.value['jube.outcomes'] ?? null) ||
      stored.needsReason !== (properties.value['jube.outcomeNeedsReason'] ?? null)
    ) {
      outcomes.value = parseOutcomes(properties.value['jube.outcomes'], properties.value['jube.outcomeNeedsReason'])
    }

    if (serialiseFormVariables(validVariables()) !== (properties.value['jube.formVariables'] ?? null)) {
      variables.value = parseFormVariables(properties.value['jube.formVariables'])
    }
  },
)

function validOutcomes(): Outcome[] {
  return outcomes.value.filter((_outcome, index) => outcomeIssue(outcomes.value, index) === null)
}

function validVariables(): FormVariable[] {
  return variables.value.filter((_row, index) => formVariableIssue(variables.value, index) === null)
}

const missingInstruction = computed(() => instruction.value.trim() === '')
const whoInvalid = computed(() => who.value.trim() !== '' && !groupPattern.test(who.value.trim()))
const guidInvalid = computed(() => guid.value.trim() !== '' && !formGuidPattern.test(guid.value.trim()))

function commitInstruction(): void {
  writeDocumentation(props.services, props.element, instruction.value)
}

function commitWho(): void {
  if (whoInvalid.value) return

  writeAttrs(props.services, props.element, {candidateGroups: who.value.trim() === '' ? null : who.value.trim()})
}

function commitDue(iso: string | null): void {
  writeProperties(props.services, props.element, {'jube.due': iso})
}

function commitDifferent(event: Event): void {
  writeProperties(props.services, props.element, {
    'jube.differentPerson': (event.target as HTMLInputElement).checked ? 'true' : null,
  })
}

function commitOutcomes(): void {
  const serialised = serialiseOutcomes(validOutcomes())

  writeProperties(props.services, props.element, {
    'jube.outcomes': serialised.outcomes,
    'jube.outcomeNeedsReason': serialised.needsReason,
  })
}

function addOutcome(): void {
  outcomes.value = [...outcomes.value, {key: '', label: '', needsReason: false}]
}

function removeOutcome(index: number): void {
  outcomes.value = outcomes.value.filter((_outcome, position) => position !== index)
  commitOutcomes()
}

function changeLabel(index: number, label: string): void {
  const row = outcomes.value[index]

  if (row === undefined) return

  if (row.key === '' || row.key === suggestKey(row.label)) row.key = suggestKey(label)

  row.label = label
  commitOutcomes()
}

function changeKey(index: number, key: string): void {
  const row = outcomes.value[index]

  if (row === undefined) return

  row.key = key.trim()
  commitOutcomes()
}

function changeReason(index: number, needsReason: boolean): void {
  const row = outcomes.value[index]

  if (row === undefined) return

  row.needsReason = needsReason
  commitOutcomes()
}

function commitGuid(): void {
  if (guidInvalid.value) return

  writeAttrs(props.services, props.element, {formKey: formKeyOf(guid.value)})
}

function commitVariables(): void {
  writeProperties(props.services, props.element, {
    'jube.formVariables': serialiseFormVariables(validVariables()),
  })
}

function addVariable(): void {
  variables.value = [...variables.value, {variable: '', field: ''}]
}

function removeVariable(index: number): void {
  variables.value = variables.value.filter((_row, position) => position !== index)
  commitVariables()
}

function changeVariable(index: number, patch: Partial<FormVariable>): void {
  const row = variables.value[index]

  if (row === undefined) return

  Object.assign(row, patch)
  commitVariables()
}
</script>

<template>
  <div class="flex flex-col gap-3" data-testid="editor-user-task">
    <label class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.instruction') }}</span>
      <textarea
        v-model="instruction"
        class="textarea textarea-sm w-full"
        rows="5"
        maxlength="600"
        :aria-invalid="missingInstruction"
        :placeholder="t('editor.instructionExample')"
        data-testid="editor-instruction"
        @change="commitInstruction"
      ></textarea>
      <span class="text-base-content/70 text-xs">{{ t('editor.instructionHint') }}</span>
    </label>
    <p v-if="missingInstruction" role="status" class="alert alert-warning alert-soft text-sm"
       data-testid="editor-instruction-warning">{{ t('editor.instructionMissing') }}</p>

    <label class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.who') }}</span>
      <input
        v-model="who"
        type="text"
        list="editor-roles"
        maxlength="200"
        class="input input-sm w-full"
        :aria-invalid="whoInvalid"
        data-testid="editor-who"
        @change="commitWho"
      />
      <datalist id="editor-roles">
        <option v-for="role in roles" :key="role" :value="role"></option>
      </datalist>
      <span class="text-base-content/70 text-xs">{{ t('editor.whoHint') }}</span>
      <span v-if="whoInvalid" role="alert" class="text-error text-xs">{{ t('editor.whoInvalid') }}</span>
    </label>

    <DurationField :iso="properties['jube.due'] ?? ''" :label="t('editor.dueAfter')" testid="editor-due"
                   @change="commitDue"/>

    <label class="flex items-center gap-2 text-sm">
      <input type="checkbox" class="toggle toggle-sm" :checked="properties['jube.differentPerson'] === 'true'"
             data-testid="editor-different" @change="commitDifferent"/>
      {{ t('editor.differentPerson') }}
    </label>

    <fieldset class="fieldset" data-testid="editor-outcomes">
      <legend class="fieldset-legend">{{ t('editor.choices') }}</legend>
      <p class="text-base-content/70 text-xs">{{ t('editor.choicesHint') }}</p>
      <div v-for="(outcome, index) in outcomes" :key="index" class="flex flex-col gap-1 rounded border p-2">
        <div class="flex flex-wrap items-center gap-1">
          <input
            :value="outcome.label"
            type="text"
            maxlength="100"
            class="input input-xs w-44"
            :aria-label="t('editor.choiceLabel')"
            :placeholder="t('editor.choiceLabel')"
            :data-testid="`editor-outcome-label-${index}`"
            @change="changeLabel(index, ($event.target as HTMLInputElement).value)"
          />
          <input
            :value="outcome.key"
            type="text"
            maxlength="32"
            class="input input-xs w-28"
            :aria-label="t('editor.choiceKey')"
            :placeholder="t('editor.choiceKey')"
            :data-testid="`editor-outcome-key-${index}`"
            @change="changeKey(index, ($event.target as HTMLInputElement).value)"
          />
          <label class="flex items-center gap-1 text-xs">
            <input type="checkbox" class="checkbox checkbox-xs" :checked="outcome.needsReason"
                   :data-testid="`editor-outcome-reason-${index}`"
                   @change="changeReason(index, ($event.target as HTMLInputElement).checked)"/>
            {{ t('editor.choiceNeedsReason') }}
          </label>
          <button type="button" class="btn btn-ghost btn-xs" :aria-label="t('editor.remove')"
                  :data-testid="`editor-outcome-remove-${index}`" @click="removeOutcome(index)">
            {{ t('editor.remove') }}
          </button>
        </div>
        <p v-if="outcomeIssue(outcomes, index) !== null" role="alert" class="text-error text-xs">
          {{ t(`editor.outcomeIssue.${outcomeIssue(outcomes, index)}`) }}
        </p>
      </div>
      <div>
        <button type="button" class="btn btn-xs" :disabled="outcomes.length >= maximumOutcomes"
                data-testid="editor-outcome-add" @click="addOutcome">{{ t('editor.addChoice') }}
        </button>
      </div>
    </fieldset>

    <fieldset class="fieldset" data-testid="editor-form">
      <legend class="fieldset-legend">{{ t('editor.form') }}</legend>
      <input
        v-model="guid"
        type="text"
        maxlength="36"
        class="input input-sm w-full"
        :aria-label="t('editor.formGuid')"
        :placeholder="t('editor.formGuid')"
        :aria-invalid="guidInvalid"
        data-testid="editor-form-guid"
        @change="commitGuid"
      />
      <p class="text-base-content/70 text-xs">{{ t('editor.formHint') }}</p>
      <p v-if="guidInvalid" role="alert" class="text-error text-xs">{{ t('editor.formInvalid') }}</p>
      <p class="text-sm font-semibold">{{ t('editor.formVariables') }}</p>
      <div v-for="(row, index) in variables" :key="index" class="flex flex-col gap-1">
        <div class="flex flex-wrap items-center gap-1">
          <input
            :value="row.variable"
            type="text"
            maxlength="64"
            class="input input-xs w-32"
            :aria-label="t('editor.variableName')"
            :placeholder="t('editor.variableName')"
            :data-testid="`editor-variable-name-${index}`"
            @change="changeVariable(index, {variable: ($event.target as HTMLInputElement).value})"
          />
          <input
            :value="row.field"
            type="text"
            maxlength="100"
            class="input input-xs w-40"
            :aria-label="t('editor.variableField')"
            :placeholder="t('editor.variableField')"
            :data-testid="`editor-variable-field-${index}`"
            @change="changeVariable(index, {field: ($event.target as HTMLInputElement).value})"
          />
          <button type="button" class="btn btn-ghost btn-xs" :aria-label="t('editor.remove')"
                  :data-testid="`editor-variable-remove-${index}`" @click="removeVariable(index)">
            {{ t('editor.remove') }}
          </button>
        </div>
        <p v-if="formVariableIssue(variables, index) !== null" role="alert" class="text-error text-xs">
          {{ t(`editor.variableIssue.${formVariableIssue(variables, index)}`) }}
        </p>
      </div>
      <div>
        <button type="button" class="btn btn-xs" :disabled="variables.length >= maximumFormVariables"
                data-testid="editor-variable-add" @click="addVariable">{{ t('editor.addVariable') }}
        </button>
      </div>
    </fieldset>
  </div>
</template>
