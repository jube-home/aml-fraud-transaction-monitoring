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
import { conditionFor, decodeChoice, encodeChoice, standardOutcomes, verdicts } from './conditions'
import { conditionProblem } from './conditionGrammar'
import {
  kindOf,
  outgoingFlows,
  readCondition,
  readDefaultFlowId,
  readName,
  readProperties,
  readStep,
  writeCondition,
  writeDefaultFlow,
  type ElementLike,
  type Services,
} from './moddleAccess'
import { parseOutcomes } from './outcomes'

const props = defineProps<{
  services: Services
  element: ElementLike
  revision: number
  elements: ElementLike[]
}>()

const { t } = useI18n()

interface FlowRow {
  flow: ElementLike
  label: string
  condition: string
  isDefault: boolean
}

const exclusive = computed(() => kindOf(props.element) === 'ExclusiveGateway')

const rows = computed<FlowRow[]>(() => {
  void props.revision

  const fallback = readDefaultFlowId(props.element)

  return outgoingFlows(props.element).map((flow) => {
    const target =
      (flow.businessObject.targetRef as { name?: string; id?: string } | undefined) ?? {}

    return {
      flow,
      label: readName(flow) || target.name || target.id || flow.id,
      condition: readCondition(flow),
      isDefault: flow.id === fallback,
    }
  })
})

interface TaskChoices {
  id: string
  name: string
  keys: string[]
}

const tasks = computed<TaskChoices[]>(() => {
  void props.revision

  return props.elements
    .filter((element) => kindOf(element) === 'UserTask')
    .map((element) => {
      const properties = readProperties(element)
      const declared = parseOutcomes(
        properties['jube.outcomes'],
        properties['jube.outcomeNeedsReason'],
      ).map((outcome) => outcome.key)

      return {
        id: element.id,
        name: readName(element) || element.id,
        keys: [...new Set([...standardOutcomes, ...declared])],
      }
    })
})

interface AgentStepChoices {
  id: string
  name: string
}

const agentSteps = computed<AgentStepChoices[]>(() => {
  void props.revision

  return props.elements
    .filter(
      (element) => kindOf(element) === 'ServiceTask' && readStep(element).startsWith('jube.agent.'),
    )
    .map((element) => ({ id: element.id, name: readName(element) || element.id }))
})

function commitCondition(row: FlowRow, event: Event): void {
  writeCondition(props.services, row.flow, (event.target as HTMLInputElement).value)
}

function insert(row: FlowRow, event: Event): void {
  const select = event.target as HTMLSelectElement
  const choice = decodeChoice(select.value)

  select.value = ''

  if (choice !== null) writeCondition(props.services, row.flow, conditionFor(choice))
}

function chooseDefault(row: FlowRow | null): void {
  writeDefaultFlow(props.services, props.element, row === null ? null : row.flow)
}

function problemOf(row: FlowRow): string {
  const code = row.condition.trim() === '' ? null : conditionProblem(row.condition)

  return code === null ? '' : t(`editor.lint.Field${code}`)
}

const noDefault = computed(() => rows.value.every((row) => !row.isDefault))
</script>

<template>
  <div class="flex flex-col gap-3" data-testid="editor-gateway">
    <p v-if="kindOf(element) === 'ParallelGateway'" class="text-base-content/70 text-xs">
      {{ t('editor.parallelHint') }}
    </p>
    <p v-else-if="kindOf(element) === 'EventBasedGateway'" class="text-base-content/70 text-xs">
      {{ t('editor.eventBasedHint') }}
    </p>

    <template v-if="exclusive">
      <p class="text-base-content/70 text-xs">{{ t('editor.gatewayHint') }}</p>
      <p v-if="rows.length === 0" class="text-base-content/70 text-sm">
        {{ t('editor.gatewayNoFlows') }}
      </p>

      <fieldset v-if="rows.length > 0" class="fieldset" data-testid="editor-flows">
        <legend class="fieldset-legend">{{ t('editor.flows') }}</legend>
        <label class="flex items-center gap-2 text-sm">
          <input
            type="radio"
            class="radio radio-xs"
            name="editor-default-flow"
            :checked="noDefault"
            data-testid="editor-default-none"
            @change="chooseDefault(null)"
          />
          {{ t('editor.noDefault') }}
        </label>
        <div
          v-for="(row, index) in rows"
          :key="row.flow.id"
          class="flex flex-col gap-1 rounded border p-2"
        >
          <span class="text-sm font-semibold">{{ t('editor.flowTo', { name: row.label }) }}</span>
          <label class="flex items-center gap-2 text-sm">
            <input
              type="radio"
              class="radio radio-xs"
              name="editor-default-flow"
              :checked="row.isDefault"
              :data-testid="`editor-default-${index}`"
              @change="chooseDefault(row)"
            />
            {{ t('editor.defaultFlow') }}
          </label>
          <label v-if="!row.isDefault" class="flex flex-col gap-1 text-sm">
            <span>{{ t('editor.condition') }}</span>
            <input
              :value="row.condition"
              type="text"
              class="input input-xs w-full font-mono"
              :aria-invalid="problemOf(row) !== ''"
              :data-testid="`editor-condition-${index}`"
              @change="commitCondition(row, $event)"
            />
            <span
              v-if="problemOf(row) !== ''"
              role="alert"
              class="text-error text-xs"
              :data-testid="`editor-condition-problem-${index}`"
              >{{ problemOf(row) }}</span
            >
          </label>
          <label v-if="!row.isDefault" class="flex flex-col gap-1 text-xs">
            <span>{{ t('editor.insertCondition') }}</span>
            <select
              class="select select-xs w-full"
              :data-testid="`editor-insert-${index}`"
              @change="insert(row, $event)"
            >
              <option value="">{{ t('editor.insertNone') }}</option>
              <optgroup
                v-for="task in tasks"
                :key="task.id"
                :label="t('editor.outcomeOf', { name: task.name })"
              >
                <option
                  v-for="key in task.keys"
                  :key="key"
                  :value="encodeChoice({ kind: 'outcome', taskId: task.id, key })"
                >
                  {{ key }}
                </option>
              </optgroup>
              <optgroup
                v-for="step in agentSteps"
                :key="step.id"
                :label="
                  agentSteps.length > 1
                    ? `${t('editor.agentVerdict')}: ${step.name}`
                    : t('editor.agentVerdict')
                "
              >
                <option
                  v-for="verdict in verdicts"
                  :key="verdict"
                  :value="encodeChoice({ kind: 'verdict', stepId: step.id, verdict })"
                >
                  {{ verdict }}
                </option>
              </optgroup>
            </select>
          </label>
        </div>
      </fieldset>
    </template>
  </div>
</template>
