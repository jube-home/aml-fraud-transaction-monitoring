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
import { topicKeys } from '../diagramExplain'
import { toolKind, type ProcessTool } from '../toolApi'
import ToolBrowser from './ToolBrowser.vue'
import ToolParameterForm from './ToolParameterForm.vue'
import {
  agentNamePattern,
  agentPrefix,
  agentTopic,
  inputNamePattern,
  maximumInputs,
  needsErrorBoundary,
  stepInputSuggestions,
  stepSelection,
} from './jubeSteps'
import {
  attachBoundary,
  hasErrorBoundary,
  kindOf,
  readDocumentation,
  readInputs,
  readOutputs,
  readStep,
  writeDocumentation,
  writeInputs,
  writeOutputs,
  writeStep,
  type ElementLike,
  type NameValue,
  type Services,
} from './moddleAccess'
import { resultVariable, toolNameOf, toolSentence, toolTopic, variablePattern } from './toolSteps'

const props = withDefaults(
  defineProps<{
    services: Services
    element: ElementLike
    revision: number
    tools?: ProcessTool[]
    toolsLoading?: boolean
    toolsFailed?: boolean
    elements?: ElementLike[]
  }>(),
  { tools: () => [], toolsLoading: false, toolsFailed: false, elements: () => [] },
)

const { t } = useI18n()

const topic = computed(() => {
  void props.revision

  return readStep(props.element)
})

const selection = computed(() => stepSelection(topic.value))
const toolName = computed(() => toolNameOf(topic.value))
const tool = computed(() => props.tools.find((candidate) => candidate.name === toolName.value))
const isTool = computed(() => toolName.value !== null)
const agentMode = ref(selection.value.kind === 'agent')
const agentName = ref(selection.value.agentName)
const prompt = ref('')
const rows = ref<NameValue[]>([])
const browsing = ref(false)

const toolInputs = computed(() => {
  void props.revision

  return readInputs(props.element)
})

const toolOutput = computed(() => {
  void props.revision

  return readOutputs(props.element)[0]?.name ?? ''
})

const choices = computed(() =>
  props.elements
    .filter((candidate) => kindOf(candidate) === 'UserTask')
    .map((candidate) => ({
      id: candidate.id,
      name: String(candidate.businessObject.name ?? candidate.id),
    })),
)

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

    const combined = merged().map((row) =>
      row.variable === '' ? { name: row.name, value: row.value } : row,
    )
    const stored = storedInputs()

    if (JSON.stringify(combined) !== JSON.stringify(stored)) loadInputs()
  },
)

function capitalise(text: string): string {
  return text.charAt(0).toLocaleUpperCase() + text.slice(1)
}

const current = computed(() => {
  if (tool.value !== undefined) return tool.value.title

  if (isTool.value) return toolName.value ?? ''

  if (isAgent.value) return t('editor.tools.agentTitle')

  const known = topicKeys[selection.value.topic]

  if (known !== undefined) return capitalise(t(`processDiagram.topics.${known}`))

  return selection.value.kind === 'other' ? selection.value.topic : ''
})

const legacy = computed(() => selection.value.kind === 'known')

function documentWith(sentence: string): void {
  if (sentence !== '' && readDocumentation(props.element).trim() === '') {
    writeDocumentation(props.services, props.element, sentence)
  }
}

function chooseTool(chosen: ProcessTool): void {
  const changed = toolName.value !== chosen.name

  agentMode.value = false
  browsing.value = false
  writeStep(props.services, props.element, toolTopic(chosen.name))

  if (changed) {
    writeInputs(props.services, props.element, [])
    writeOutputs(props.services, props.element, [])
  }

  documentWith(toolSentence(chosen, changed ? [] : readInputs(props.element), ''))
}

function chooseAgent(): void {
  agentMode.value = true
  browsing.value = false

  const named = agentTopic(agentName.value)

  if (named !== null) writeStep(props.services, props.element, named)
}

function changeToolInputs(next: NameValue[]): void {
  writeInputs(props.services, props.element, next)

  if (tool.value !== undefined) documentWith(toolSentence(tool.value, next, toolOutput.value))
}

function changeToolOutput(name: string): void {
  writeOutputs(
    props.services,
    props.element,
    name === '' ? [] : [{ name, value: '', variable: resultVariable(props.element.id) }],
  )
}

function commitAgent(): void {
  const named = agentTopic(agentName.value)

  if (named !== null) writeStep(props.services, props.element, named)
}

const agentInvalid = computed(
  () => agentName.value.trim() !== '' && !agentNamePattern.test(agentName.value.trim()),
)

function merged(): NameValue[] {
  const named = rows.value.filter((row) => row.name.trim() !== '')

  return isAgent.value && prompt.value.trim() !== ''
    ? [{ name: 'prompt', value: prompt.value }, ...named]
    : named
}

function commitInputs(): void {
  writeInputs(props.services, props.element, merged())
}

function addInput(): void {
  rows.value = [...rows.value, { name: '', value: '' }]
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

function changeSource(index: number, source: string): void {
  const row = rows.value[index]

  if (row === undefined) return

  row.value = ''

  if (source === 'variable') row.variable = ''
  else delete row.variable

  commitInputs()
}

function inputInvalid(row: NameValue): boolean {
  return row.name.trim() !== '' && !inputNamePattern.test(row.name.trim())
}

const suggestions = computed(() =>
  stepInputSuggestions(isAgent.value ? `${agentPrefix}x` : topic.value),
)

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
    <div class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.whatJubeDoes') }}</span>
      <p
        v-if="current !== ''"
        class="flex flex-wrap items-center gap-1"
        data-testid="editor-step-current"
      >
        {{ current }}
        <span
          v-if="tool !== undefined"
          class="badge badge-xs"
          :class="tool.kindId === toolKind.write ? 'badge-warning' : 'badge-info'"
        >
          {{ tool.kindId === toolKind.write ? t('editor.tools.write') : t('editor.tools.read') }}
        </span>
        <span v-if="legacy" class="badge badge-xs badge-ghost">{{ t('editor.tools.legacy') }}</span>
      </p>
      <p v-else class="text-base-content/70" data-testid="editor-step-none">
        {{ t('editor.tools.none') }}
      </p>
      <p
        v-if="tool !== undefined"
        class="text-base-content/70 text-xs"
        data-testid="editor-step-description"
      >
        {{ tool.description }}
      </p>
      <p
        v-if="isTool && tool === undefined && !toolsLoading && !toolsFailed"
        role="alert"
        class="text-warning text-xs"
        data-testid="editor-tool-unknown"
      >
        {{ t('editor.tools.unknown') }}
      </p>
      <div>
        <button
          type="button"
          class="btn btn-sm"
          data-testid="editor-tool-browse"
          @click="browsing = !browsing"
        >
          {{ current === '' ? t('editor.tools.browse') : t('editor.tools.change') }}
        </button>
      </div>
    </div>

    <ToolBrowser
      v-if="browsing"
      :tools="tools"
      :current="toolName"
      :loading="toolsLoading"
      :failed="toolsFailed"
      @choose="chooseTool"
      @agent="chooseAgent"
      @close="browsing = false"
    />

    <ToolParameterForm
      v-if="tool !== undefined"
      :tool="tool"
      :inputs="toolInputs"
      :output="toolOutput"
      :step-id="element.id"
      :choices="choices"
      @inputs="changeToolInputs"
      @output="changeToolOutput"
    />

    <label v-if="isAgent" class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.agentName') }}</span>
      <input
        v-model="agentName"
        type="text"
        maxlength="100"
        class="input input-sm w-full"
        :aria-invalid="agentInvalid"
        data-testid="editor-agent-name"
        @change="commitAgent"
      />
      <span v-if="agentInvalid" role="alert" class="text-error text-xs">{{
        t('editor.agentInvalid')
      }}</span>
    </label>

    <label v-if="isAgent" class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t('editor.agentPrompt') }}</span>
      <textarea
        v-model="prompt"
        class="textarea textarea-sm w-full"
        rows="4"
        data-testid="editor-agent-prompt"
        @change="commitInputs"
      ></textarea>
      <span class="text-base-content/70 text-xs">{{ t('editor.agentPromptHint') }}</span>
    </label>

    <fieldset v-if="!isTool" class="fieldset" data-testid="editor-inputs">
      <legend class="fieldset-legend">{{ t('editor.stepInputs') }}</legend>
      <p class="text-base-content/70 text-xs">{{ t('editor.stepInputsHint') }}</p>
      <datalist id="editor-input-names">
        <option v-for="name in suggestions" :key="name" :value="name"></option>
      </datalist>
      <div v-for="(row, index) in rows" :key="index" class="flex flex-wrap items-center gap-1">
        <input
          :value="row.name"
          type="text"
          list="editor-input-names"
          maxlength="64"
          class="input input-xs w-28"
          :aria-label="t('editor.inputName')"
          :placeholder="t('editor.inputName')"
          :aria-invalid="inputInvalid(row)"
          :data-testid="`editor-input-name-${index}`"
          @change="changeInput(index, { name: ($event.target as HTMLInputElement).value })"
        />
        <select
          class="select select-xs w-28"
          :value="row.variable === undefined ? 'value' : 'variable'"
          :aria-label="t('editor.tools.source')"
          :data-testid="`editor-input-source-${index}`"
          @change="changeSource(index, ($event.target as HTMLSelectElement).value)"
        >
          <option value="value">{{ t('editor.tools.sources.value') }}</option>
          <option value="variable">{{ t('editor.tools.sources.variable') }}</option>
        </select>
        <input
          v-if="row.variable === undefined"
          :value="row.value"
          type="text"
          class="input input-xs w-40"
          :aria-label="t('editor.inputValue')"
          :placeholder="t('editor.inputValue')"
          :data-testid="`editor-input-value-${index}`"
          @change="changeInput(index, { value: ($event.target as HTMLInputElement).value })"
        />
        <input
          v-else
          :value="row.variable"
          type="text"
          maxlength="64"
          class="input input-xs w-40 font-mono"
          :aria-label="t('editor.tools.sources.variable')"
          :placeholder="t('editor.tools.sources.variable')"
          :aria-invalid="row.variable !== '' && !variablePattern.test(row.variable)"
          :data-testid="`editor-input-variable-${index}`"
          @change="
            changeInput(index, { variable: ($event.target as HTMLInputElement).value.trim() })
          "
        />
        <button
          type="button"
          class="btn btn-ghost btn-xs"
          :aria-label="t('editor.remove')"
          :data-testid="`editor-input-remove-${index}`"
          @click="removeInput(index)"
        >
          {{ t('editor.remove') }}
        </button>
      </div>
      <div>
        <button
          type="button"
          class="btn btn-xs"
          :disabled="rows.length >= maximumInputs"
          data-testid="editor-input-add"
          @click="addInput"
        >
          {{ t('editor.addInput') }}
        </button>
      </div>
    </fieldset>

    <div
      v-if="missingBoundary"
      role="status"
      class="alert alert-warning alert-soft flex-col items-start text-sm"
      data-testid="editor-boundary-warning"
    >
      <p>{{ t('editor.errorPathMissing') }}</p>
      <button
        type="button"
        class="btn btn-xs"
        data-testid="editor-add-error-path"
        @click="addErrorPath"
      >
        {{ t('editor.addErrorPath') }}
      </button>
    </div>
  </div>
</template>
