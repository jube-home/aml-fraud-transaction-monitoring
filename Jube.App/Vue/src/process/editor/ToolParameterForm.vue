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
import type {ProcessTool, ToolParameter} from '../toolApi'
import type {NameValue} from './moddleAccess'
import {
  bindingsFrom,
  inputsFor,
  inputOf,
  isBlank,
  resultVariable,
  variablePattern,
  type ParameterBinding,
  type ParameterSource,
} from './toolSteps'

const props = defineProps<{
  tool: ProcessTool
  inputs: NameValue[]
  output: string
  stepId: string
  choices: { id: string; name: string }[]
}>()

const emit = defineEmits<{ inputs: [rows: NameValue[]]; output: [name: string] }>()

const {t} = useI18n()

const bindings = ref<Record<string, ParameterBinding>>(bindingsFrom(props.tool, props.inputs))
const result = ref(props.output)

watch(
  () => [props.tool.name, props.inputs] as const,
  () => {
    const next = bindingsFrom(props.tool, props.inputs)

    if (
      JSON.stringify(inputsFor(props.tool, next)) !==
      JSON.stringify(inputsFor(props.tool, bindings.value))
    ) {
      bindings.value = next
    }
  },
)

watch(
  () => props.output,
  (value) => (result.value = value),
)

const sources: ParameterSource[] = ['value', 'variable', 'case', 'choice']

function binding(parameter: ToolParameter): ParameterBinding {
  return bindings.value[parameter.name] ?? {source: 'value', value: ''}
}

function commit(): void {
  emit('inputs', inputsFor(props.tool, bindings.value))
}

function setSource(parameter: ToolParameter, event: Event): void {
  const source = (event.target as HTMLSelectElement).value as ParameterSource

  bindings.value = {...bindings.value, [parameter.name]: {source, value: ''}}
  commit()
}

function setValue(parameter: ToolParameter, value: string): void {
  bindings.value = {
    ...bindings.value,
    [parameter.name]: {source: binding(parameter).source, value},
  }
  commit()
}

function typeText(parameter: ToolParameter): string {
  const known = ['integer', 'number', 'boolean', 'string', 'object', 'array']

  return t(
    `editor.tools.types.${known.includes(parameter.jsonType) ? parameter.jsonType : 'string'}`,
  )
}

function variableInvalid(parameter: ToolParameter): boolean {
  const current = binding(parameter)

  return (
    current.source === 'variable' &&
    current.value.trim() !== '' &&
    !variablePattern.test(current.value.trim())
  )
}

function missing(parameter: ToolParameter): boolean {
  return parameter.required && isBlank(inputOf(parameter.name, binding(parameter)))
}

const resultInvalid = computed(
  () => result.value.trim() !== '' && !variablePattern.test(result.value.trim()),
)
const defaultName = computed(() => resultVariable(props.stepId))

function commitOutput(): void {
  if (resultInvalid.value) return

  emit('output', result.value.trim())
}

const booleanChoices = ['true', 'false']
</script>

<template>
  <fieldset class="fieldset" data-testid="editor-tool-form">
    <legend class="fieldset-legend">{{ t('editor.tools.parameters') }}</legend>
    <p
      v-if="tool.parameters.length === 0"
      class="text-base-content/70 text-xs"
      data-testid="editor-tool-noparams"
    >
      {{ t('editor.tools.noParameters') }}
    </p>

    <div
      v-for="parameter in tool.parameters"
      :key="parameter.name"
      class="flex flex-col gap-1 pb-2"
      :data-testid="`editor-param-${parameter.name}`"
    >
      <span class="flex flex-wrap items-center gap-1 text-sm font-semibold">
        {{ parameter.name }}
        <span v-if="parameter.required" class="badge badge-xs badge-neutral">{{
            t('editor.tools.required')
          }}</span>
        <span class="text-base-content/60 text-xs font-normal">{{ typeText(parameter) }}</span>
      </span>
      <span v-if="parameter.description !== ''" class="text-base-content/70 text-xs">{{
          parameter.description
        }}</span>

      <div class="flex flex-wrap items-center gap-1">
        <select
          class="select select-xs w-36"
          :value="binding(parameter).source"
          :aria-label="t('editor.tools.source')"
          :data-testid="`editor-param-source-${parameter.name}`"
          @change="setSource(parameter, $event)"
        >
          <option v-for="source in sources" :key="source" :value="source">
            {{ t(`editor.tools.sources.${source}`) }}
          </option>
        </select>

        <template v-if="binding(parameter).source === 'value'">
          <textarea
            v-if="parameter.multiline"
            class="textarea textarea-sm w-full"
            rows="6"
            :value="binding(parameter).value"
            :placeholder="parameter.placeholder ?? ''"
            :aria-label="parameter.name"
            :data-testid="`editor-param-value-${parameter.name}`"
            @change="setValue(parameter, ($event.target as HTMLTextAreaElement).value)"
          ></textarea>
          <select
            v-else-if="parameter.values.length > 0"
            class="select select-xs w-40"
            :value="binding(parameter).value"
            :aria-label="parameter.name"
            :data-testid="`editor-param-value-${parameter.name}`"
            @change="setValue(parameter, ($event.target as HTMLSelectElement).value)"
          >
            <option value="">{{ t('editor.tools.chooseValue') }}</option>
            <option v-for="value in parameter.values" :key="value" :value="value">
              {{ value }}
            </option>
          </select>
          <select
            v-else-if="parameter.jsonType === 'boolean'"
            class="select select-xs w-40"
            :value="binding(parameter).value"
            :aria-label="parameter.name"
            :data-testid="`editor-param-value-${parameter.name}`"
            @change="setValue(parameter, ($event.target as HTMLSelectElement).value)"
          >
            <option value="">{{ t('editor.tools.chooseValue') }}</option>
            <option v-for="choice in booleanChoices" :key="choice" :value="choice">
              {{ choice }}
            </option>
          </select>
          <textarea
            v-else-if="parameter.jsonType === 'object' || parameter.jsonType === 'array'"
            class="textarea textarea-xs w-full font-mono"
            rows="3"
            :value="binding(parameter).value"
            :aria-label="parameter.name"
            :data-testid="`editor-param-value-${parameter.name}`"
            @change="setValue(parameter, ($event.target as HTMLTextAreaElement).value)"
          ></textarea>
          <input
            v-else
            type="text"
            class="input input-xs w-48"
            :value="binding(parameter).value"
            :aria-label="parameter.name"
            :data-testid="`editor-param-value-${parameter.name}`"
            @change="setValue(parameter, ($event.target as HTMLInputElement).value)"
          />
        </template>

        <input
          v-else-if="binding(parameter).source === 'variable'"
          type="text"
          maxlength="64"
          class="input input-xs w-48"
          :value="binding(parameter).value"
          :placeholder="t('editor.tools.variableName')"
          :aria-label="t('editor.tools.variableName')"
          :aria-invalid="variableInvalid(parameter)"
          :data-testid="`editor-param-value-${parameter.name}`"
          @change="setValue(parameter, ($event.target as HTMLInputElement).value)"
        />

        <select
          v-else-if="binding(parameter).source === 'choice'"
          class="select select-xs w-48"
          :value="binding(parameter).value"
          :aria-label="t('editor.tools.choiceStep')"
          :data-testid="`editor-param-value-${parameter.name}`"
          @change="setValue(parameter, ($event.target as HTMLSelectElement).value)"
        >
          <option value="">{{ t('editor.tools.choiceStep') }}</option>
          <option v-for="choice in choices" :key="choice.id" :value="choice.id">
            {{ choice.name }}
          </option>
        </select>

        <span v-else class="text-base-content/70 text-xs">{{
            t('editor.tools.caseExplained')
          }}</span>
      </div>

      <span v-if="variableInvalid(parameter)" role="alert" class="text-error text-xs">{{
          t('editor.tools.variableInvalid')
        }}</span>
      <span
        v-if="missing(parameter)"
        role="status"
        class="text-warning text-xs"
        :data-testid="`editor-param-missing-${parameter.name}`"
      >
        {{ t('editor.tools.missing') }}
      </span>
    </div>

    <label class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.tools.saveResult') }}</span>
      <input
        v-model="result"
        type="text"
        maxlength="64"
        class="input input-sm w-full"
        :placeholder="defaultName"
        :aria-invalid="resultInvalid"
        data-testid="editor-tool-output"
        @change="commitOutput"
      />
      <span class="text-base-content/70 text-xs">{{
          t('editor.tools.saveResultHint', {name: defaultName})
        }}</span>
      <span v-if="resultInvalid" role="alert" class="text-error text-xs">{{
          t('editor.tools.variableInvalid')
        }}</span>
    </label>
    <p class="text-base-content/70 text-xs" data-testid="editor-tool-output-note">
      {{ tool.output }}
    </p>
  </fieldset>
</template>
