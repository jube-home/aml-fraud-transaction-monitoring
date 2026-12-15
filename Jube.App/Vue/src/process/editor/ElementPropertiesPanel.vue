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
import DurationField from './DurationField.vue'
import GatewayFields from './GatewayFields.vue'
import ProcessDocFields from './ProcessDocFields.vue'
import ProcessVariablesField from './ProcessVariablesField.vue'
import ServiceTaskFields from './ServiceTaskFields.vue'
import StartFormFields from './StartFormFields.vue'
import TriggersPanel from './TriggersPanel.vue'
import UserTaskFields from './UserTaskFields.vue'
import { allowsCaseForms, allowsTriggers } from './processType'
import type { ProcessCaseForm } from '../processApi'
import type { ProcessTool } from '../toolApi'
import {
  kindOf,
  processBoOf,
  readAttr,
  readCalled,
  readDocumentation,
  readMessageName,
  readName,
  readTimer,
  writeAttrs,
  writeCalled,
  writeDocumentation,
  writeMessageName,
  writeName,
  writeProcessProps,
  writeTimer,
  type ElementLike,
  type Services,
} from './moddleAccess'

interface Choice {
  key: string
  name: string
}

const props = withDefaults(
  defineProps<{
    services: Services
    element: ElementLike
    revision: number
    roles: string[]
    processes: Choice[]
    decisions: Choice[]
    elements: ElementLike[]
    forms?: ProcessCaseForm[]
    tools?: ProcessTool[]
    toolsLoading?: boolean
    toolsFailed?: boolean
    definitionKey?: string
    saved?: boolean
    canAddTriggers?: boolean
    processType?: number | null
  }>(),
  {
    forms: () => [],
    tools: () => [],
    toolsLoading: false,
    toolsFailed: false,
    definitionKey: '',
    saved: false,
    canAddTriggers: false,
    processType: null,
  },
)

const { t } = useI18n()

const kind = computed(() => kindOf(props.element))

function eventKind(): string {
  const definitions = props.element.businessObject.eventDefinitions

  const first = Array.isArray(definitions)
    ? (definitions[0] as { $type?: string } | undefined)
    : undefined

  return (first?.$type ?? '').replace(/^bpmn:|EventDefinition$/g, '')
}

const kindKeys = new Set([
  'StartEvent',
  'TimerStart',
  'MessageStart',
  'EndEvent',
  'TimerWait',
  'MessageWait',
  'TimerBoundary',
  'MessageBoundary',
  'ErrorBoundary',
  'UserTask',
  'ServiceTask',
  'BusinessRuleTask',
  'CallActivity',
  'SubProcess',
  'ExclusiveGateway',
  'ParallelGateway',
  'EventBasedGateway',
  'SequenceFlow',
  'Process',
  'Collaboration',
  'Participant',
])

const headingKey = computed(() => {
  void props.revision

  const event = eventKind()

  const candidate =
    kind.value === 'IntermediateCatchEvent'
      ? `${event}Wait`
      : kind.value === 'BoundaryEvent'
        ? `${event}Boundary`
        : kind.value === 'StartEvent' && event !== ''
          ? `${event}Start`
          : kind.value

  return `editor.kinds.${kindKeys.has(candidate) ? candidate : 'Other'}`
})

const isProcess = computed(() => ['Process', 'Collaboration', 'Participant'].includes(kind.value))
const isGateway = computed(() => kind.value.endsWith('Gateway'))
const isEvent = computed(() => kind.value.endsWith('Event'))

const name = ref(readName(props.element))
const note = ref(readDocumentation(props.element))
const history = ref('')
const message = ref(readMessageName(props.element))
const result = ref(readAttr(props.element.businessObject, 'resultVariable'))

watch(
  () => [props.element.id, props.revision] as const,
  () => {
    name.value = readName(props.element)
    note.value = readDocumentation(props.element)
    message.value = readMessageName(props.element)
    result.value = readAttr(props.element.businessObject, 'resultVariable')
  },
)

const historyStored = computed(() => {
  void props.revision

  const process = processBoOf(props.element)

  return process === undefined ? '' : readAttr(process, 'historyTimeToLive')
})

watch(historyStored, (value) => (history.value = value), { immediate: true })

const historyText = computed(() => String(history.value ?? '').trim())

const historyInvalid = computed(() => {
  const days = Number(historyText.value)

  return historyText.value !== '' && (!Number.isInteger(days) || days < 1 || days > 3650)
})

function commitNote(): void {
  writeDocumentation(props.services, props.element, note.value)
}

function commitName(): void {
  writeName(props.services, props.element, name.value)
}

function commitHistory(): void {
  if (historyInvalid.value) return

  writeProcessProps(props.services, props.element, {
    'camunda:historyTimeToLive': historyText.value === '' ? undefined : historyText.value,
  })
}

const timer = computed(() => {
  void props.revision

  return readTimer(props.element)
})

const hasTimer = computed(() => isEvent.value && eventKind() === 'Timer')
const hasMessage = computed(() => isEvent.value && eventKind() === 'Message')

function commitTimer(iso: string | null): void {
  writeTimer(props.services, props.element, iso)
}

function commitMessage(): void {
  writeMessageName(props.services, props.element, message.value)
}

const called = computed(() => {
  void props.revision

  return readCalled(props.element)
})

function chooseCalled(event: Event): void {
  writeCalled(props.services, props.element, (event.target as HTMLSelectElement).value)
}

const decision = computed(() => {
  void props.revision

  return readAttr(props.element.businessObject, 'decisionRef')
})

function chooseDecision(event: Event): void {
  writeAttrs(props.services, props.element, {
    decisionRef: (event.target as HTMLSelectElement).value,
    decisionRefBinding: null,
  })
}

function commitResult(): void {
  writeAttrs(props.services, props.element, {
    resultVariable: result.value.trim() === '' ? null : result.value.trim(),
  })
}

const resultInvalid = computed(
  () => result.value.trim() !== '' && !/^[A-Za-z_][A-Za-z0-9_]{0,63}$/.test(result.value.trim()),
)
</script>

<template>
  <section
    class="flex min-w-0 flex-col gap-3"
    :aria-label="t('editor.panel')"
    data-testid="editor-panel"
  >
    <h2 class="text-base heading-title" data-testid="editor-panel-kind">{{ t(headingKey) }}</h2>

    <template v-if="isProcess">
      <p class="text-base-content/70 text-sm">{{ t('editor.processHint') }}</p>
      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.historyDays') }}</span>
        <input
          v-model="history"
          type="number"
          min="1"
          max="3650"
          step="1"
          class="input input-sm w-32"
          :aria-invalid="historyInvalid"
          data-testid="editor-history"
          @change="commitHistory"
        />
        <span class="text-base-content/70 text-xs">{{ t('editor.historyHint') }}</span>
        <span v-if="historyInvalid" role="alert" class="text-error text-xs">{{
          t('editor.historyInvalid')
        }}</span>
      </label>
      <StartFormFields
        v-if="allowsCaseForms(processType)"
        :services="services"
        :element="element"
        :revision="revision"
        :forms="forms"
      />
      <ProcessVariablesField :services="services" :element="element" :revision="revision" />
      <ProcessDocFields
        :services="services"
        :element="element"
        :revision="revision"
        :elements="elements"
        :tools="tools"
      />
      <TriggersPanel
        v-if="allowsTriggers(processType)"
        :definition-key="definitionKey"
        :saved="saved"
        :can-add="canAddTriggers"
      />
    </template>

    <template v-else>
      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{
          kind === 'SequenceFlow' ? t('editor.flowName') : t('editor.name')
        }}</span>
        <input
          v-model="name"
          type="text"
          maxlength="100"
          class="input input-sm w-full"
          :placeholder="kind === 'EndEvent' ? t('editor.endExample') : ''"
          data-testid="editor-element-name"
          @change="commitName"
        />
        <span v-if="kind === 'EndEvent'" class="text-base-content/70 text-xs">{{
          t('editor.endHint')
        }}</span>
      </label>

      <label v-if="kind !== 'UserTask'" class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.docs.note') }}</span>
        <textarea
          v-model="note"
          class="textarea textarea-sm w-full"
          rows="2"
          data-testid="editor-note"
          @change="commitNote"
        ></textarea>
        <span class="text-base-content/70 text-xs">{{ t('editor.docs.noteHint') }}</span>
      </label>

      <UserTaskFields
        v-if="kind === 'UserTask'"
        :services="services"
        :element="element"
        :revision="revision"
        :roles="roles"
        :forms="forms"
        :allow-forms="allowsCaseForms(processType)"
      />
      <ServiceTaskFields
        v-else-if="kind === 'ServiceTask'"
        :services="services"
        :element="element"
        :revision="revision"
        :tools="tools"
        :tools-loading="toolsLoading"
        :tools-failed="toolsFailed"
        :elements="elements"
      />
      <GatewayFields
        v-else-if="isGateway"
        :services="services"
        :element="element"
        :revision="revision"
        :elements="elements"
      />

      <DurationField
        v-if="hasTimer"
        :iso="timer"
        :label="t('editor.wait')"
        testid="editor-timer"
        @change="commitTimer"
      />

      <label v-if="hasMessage" class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.messageName') }}</span>
        <input
          v-model="message"
          type="text"
          maxlength="100"
          class="input input-sm w-full"
          data-testid="editor-message"
          @change="commitMessage"
        />
        <span class="text-base-content/70 text-xs">{{ t('editor.messageHint') }}</span>
      </label>

      <label v-if="kind === 'CallActivity'" class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.callProcess') }}</span>
        <select
          class="select select-sm w-full"
          :value="called"
          data-testid="editor-called"
          @change="chooseCalled"
        >
          <option value="">{{ t('editor.chooseProcess') }}</option>
          <option v-for="process in processes" :key="process.key" :value="process.key">
            {{ process.name }}
          </option>
          <option
            v-if="called !== '' && !processes.some((process) => process.key === called)"
            :value="called"
          >
            {{ called }}
          </option>
        </select>
        <span class="text-base-content/70 text-xs">{{ t('editor.callHint') }}</span>
      </label>

      <template v-if="kind === 'BusinessRuleTask'">
        <label class="flex flex-col gap-1 text-sm">
          <span class="font-semibold">{{ t('editor.decisionTable') }}</span>
          <select
            class="select select-sm w-full"
            :value="decision"
            data-testid="editor-decision"
            @change="chooseDecision"
          >
            <option value="">{{ t('editor.chooseDecision') }}</option>
            <option v-for="choice in decisions" :key="choice.key" :value="choice.key">
              {{ choice.name }}
            </option>
            <option
              v-if="decision !== '' && !decisions.some((choice) => choice.key === decision)"
              :value="decision"
            >
              {{ decision }}
            </option>
          </select>
        </label>
        <label class="flex flex-col gap-1 text-sm">
          <span class="font-semibold">{{ t('editor.resultVariable') }}</span>
          <input
            v-model="result"
            type="text"
            maxlength="64"
            class="input input-sm w-full"
            :aria-invalid="resultInvalid"
            data-testid="editor-result"
            @change="commitResult"
          />
          <span class="text-base-content/70 text-xs">{{ t('editor.resultHint') }}</span>
        </label>
      </template>
    </template>
  </section>
</template>
