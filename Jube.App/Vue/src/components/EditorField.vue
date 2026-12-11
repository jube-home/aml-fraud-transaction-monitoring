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
import { computed, inject, onBeforeUnmount, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { exhaustiveSourceKey } from '../filterBuilder/api'
import {
  parameterMapOf,
  parameterSetOf,
  prunedFor,
  sameMap,
  type ParameterMap,
} from '../formModel/aggregationParameters'
import { editorSettleKey, editorValidityKey } from '../formModel/editorValidityKey'
import {
  caseFilterChanges,
  caseFilterInitial,
  datasetChanges,
  datasourceChanges,
  datasourceInitial,
  datasetLocked,
  datasetReference,
  datasetShown,
  exhaustiveFilterChanges,
  exhaustiveFilterInitial,
  exhaustiveSource,
  firstClaimed,
  outcomeChanges,
  outcomeOf,
  type Outcome,
  ruleEditorChanges,
  ruleEditorInitial,
} from '../formModel/editors'
import type { FormEditor, FormModel, RecordValues } from '../formModel/types'
import type { BuilderCoderValue } from '../ruleBuilder/types'
import AggregationParameters from './AggregationParameters.vue'
import BuilderCoder from './BuilderCoder.vue'
import CaseSqlEditor from './CaseSqlEditor.vue'
import CaseFilterBuilder from './CaseFilterBuilder.vue'
import CaseTemplateEditor from './CaseTemplateEditor.vue'
import type { CaseFilterValue } from './caseFilterValue'
import DatasetUpload from '../dataset/DatasetUpload.vue'
import DatasourceBuilder from '../datasource/DatasourceBuilder.vue'
import type { DatasourceValue } from '../datasource/types'
import ExhaustiveFilterBuilder from './ExhaustiveFilterBuilder.vue'
import type { ExhaustiveFilterValue } from './exhaustiveFilterValue'

const props = defineProps<{
  model: FormModel
  editor: FormEditor
  values: RecordValues
  parentId?: number | string
  locked?: boolean
  disabled?: boolean
  errors?: Record<string, string[]>
}>()

const emit = defineEmits<{ change: [name: string, value: unknown] }>()

const { t } = useI18n()

const outcomes: Outcome[] = ['none', 'decline', 'hold']
const chosenOutcome = computed(() => outcomeOf(props.editor, props.values))

function outcomeLabel(outcome: Outcome): string {
  if (outcome === 'none') return t('crud.outcomeNone')

  const name = props.editor.roles[outcome]

  return props.model.fields.find((field) => field.name === name)?.label ?? outcome
}

function outcomePicked(outcome: Outcome): void {
  write(outcomeChanges(props.editor, outcome))
}

const recordKey = computed(() => String(props.values[props.model.keys.id] ?? 'new'))
const parentValue = computed(() => {
  const key = props.model.keys.parent

  return Number((key ? props.values[key] : undefined) ?? props.parentId)
})
const frozen = computed(() => props.locked === true || props.disabled === true)
const selectable = computed(() =>
  ['ruleBuilder', 'datasource', 'caseSql', 'caseTemplate'].includes(props.editor.kind),
)

const ruleInitial = computed(() => ruleEditorInitial(props.editor, props.values))
const filterInitial = computed(() => caseFilterInitial(props.editor, props.values))

const parameterSet = computed(() =>
  props.editor.kind === 'aggregationParameters'
    ? parameterSetOf(props.editor, props.values)
    : undefined,
)
const parameterMap = computed(() => parameterMapOf(props.editor, props.values))

const shown = computed(() => {
  if (props.editor.kind === 'exhaustiveDataset') return datasetShown(props.editor, props.values)
  if (props.editor.kind === 'aggregationParameters') return parameterSet.value !== undefined

  return true
})
const datasetValue = computed(() => datasetReference(props.editor, props.values))
const datasetFrozen = computed(() => frozen.value || datasetLocked(props.editor, props.values))
const filterSource = computed(() => exhaustiveSource(props.editor, props.values, parentValue.value))
const datasourceStart = computed(() =>
  props.editor.kind === 'datasource' ? datasourceInitial(props.editor, props.values) : undefined,
)
const exhaustiveInitial = computed(() => exhaustiveFilterInitial(props.editor, props.values))

function write(changes: [string, unknown][]): void {
  for (const [name, value] of changes) {
    if (String(props.values[name] ?? '') !== String(value ?? '')) emit('change', name, value)
  }
}

const sqlValue = computed(() => String(props.values[props.editor.roles.sql ?? ''] ?? ''))

const htmlValue = computed(() => String(props.values[props.editor.roles.html ?? ''] ?? ''))
const htmlPlaceholder = computed(
  () =>
    props.model.fields.find((field) => field.name === props.editor.roles.html)?.placeholder ??
    undefined,
)

function htmlChanged(value: string): void {
  write([[props.editor.roles.html ?? '', value]])
}

function parametersChanged(next: ParameterMap | null): void {
  const stored = Object.keys(parameterMap.value).length === 0 ? null : parameterMap.value

  if (!sameMap(stored, next)) emit('change', props.editor.roles.parameters ?? '', next)
}

watch(
  () =>
    props.editor.kind === 'aggregationParameters'
      ? props.values[props.editor.reads.function ?? '']
      : undefined,
  (selected, previous) => {
    if (previous === undefined || selected === previous) return

    parametersChanged(prunedFor(parameterMap.value, parameterSet.value))
  },
)

function sqlChanged(value: string): void {
  write([[props.editor.roles.sql ?? '', value]])
}

function ruleChanged(value: BuilderCoderValue): void {
  write(ruleEditorChanges(props.editor, value))
}

const settle = inject(editorSettleKey, undefined)

function settleChanges(next: [string, unknown][]): void {
  const changes = next.filter(
    ([name, next]) => String(props.values[name] ?? '') !== String(next ?? ''),
  )

  if (changes.length === 0) return

  if (settle) settle(changes)
  else write(changes)
}

function ruleSettled(value: BuilderCoderValue): void {
  settleChanges(ruleEditorChanges(props.editor, value))
}

function filterSettled(value: CaseFilterValue): void {
  settleChanges(caseFilterChanges(props.editor, value))
}

function exhaustiveFilterSettled(value: ExhaustiveFilterValue): void {
  settleChanges(exhaustiveFilterChanges(props.editor, value))
}

const claimedId = computed(() => firstClaimed(props.editor, props.model))
const editorErrors = computed(() =>
  Object.values(props.editor.roles).flatMap((name) => props.errors?.[name] ?? []),
)

function datasetPicked(picked: string): void {
  write(datasetChanges(props.editor, picked))
}

function exhaustiveFilterChanged(value: ExhaustiveFilterValue): void {
  write(exhaustiveFilterChanges(props.editor, value))
}

const reportValidity = inject(editorValidityKey, undefined)

onBeforeUnmount(() => reportValidity?.(props.editor.kind, true))

function datasourceChanged(value: DatasourceValue): void {
  reportValidity?.(props.editor.kind, value.valid)

  for (const [name, next] of datasourceChanges(props.editor, value, props.values))
    emit('change', name, next)
}

function filterChanged(value: CaseFilterValue): void {
  write(caseFilterChanges(props.editor, value))
}
</script>

<template>
  <div
    v-if="shown"
    :id="claimedId"
    class="sm:col-span-2"
    tabindex="-1"
    :inert="(frozen && !selectable) || undefined"
    :data-testid="`editor-${editor.kind}`"
  >
    <BuilderCoder
      v-if="editor.kind === 'ruleBuilder' && editor.parseType !== null"
      :key="`rule:${recordKey}`"
      :parse-type="editor.parseType"
      :entity-analysis-model-id="parentValue"
      :initial-value="ruleInitial"
      :frozen="frozen"
      @change="ruleChanged"
      @settle="ruleSettled"
    />
    <CaseFilterBuilder
      v-else-if="editor.kind === 'caseFilter'"
      :key="`case:${recordKey}`"
      :case-workflow="{ kind: 'id', value: parentValue }"
      :initial-value="filterInitial"
      @change="filterChanged"
      @settle="filterSettled"
    />
    <DatasetUpload
      v-else-if="editor.kind === 'exhaustiveDataset'"
      :key="`dataset:${recordKey}`"
      :model-value="datasetValue"
      :locked="datasetFrozen"
      @update:model-value="datasetPicked"
    />
    <DatasourceBuilder
      v-else-if="editor.kind === 'datasource' && parentValue > 0"
      :key="`datasource:${recordKey}`"
      :registry-id="parentValue"
      :initial-value="datasourceStart"
      :locked="frozen"
      @change="datasourceChanged"
    />
    <CaseSqlEditor
      v-else-if="editor.kind === 'caseSql'"
      :key="`case-sql:${recordKey}`"
      :model-value="sqlValue"
      :locked="frozen"
      @update:model-value="sqlChanged"
    />
    <CaseTemplateEditor
      v-else-if="editor.kind === 'caseTemplate'"
      :key="`case-template:${recordKey}`"
      :model-value="htmlValue"
      :locked="frozen"
      :placeholder="htmlPlaceholder"
      @update:model-value="htmlChanged"
    />
    <AggregationParameters
      v-else-if="editor.kind === 'aggregationParameters' && parameterSet"
      :key="`parameters:${recordKey}:${parameterSet.value}`"
      :set="parameterSet"
      :model-value="parameterMap"
      :disabled="frozen"
      @update:model-value="parametersChanged"
    />
    <div
      v-else-if="editor.kind === 'outcome'"
      class="join"
      role="radiogroup"
      :aria-label="t('crud.outcomeLabel')"
    >
      <input
        v-for="outcome in outcomes"
        :key="outcome"
        type="radio"
        class="join-item btn btn-sm"
        :name="`outcome:${recordKey}`"
        :aria-label="outcomeLabel(outcome)"
        :checked="chosenOutcome === outcome"
        :disabled="frozen"
        :data-testid="`outcome-${outcome}`"
        @change="outcomePicked(outcome)"
      />
    </div>
    <ExhaustiveFilterBuilder
      v-else-if="editor.kind === 'exhaustiveFilter'"
      :key="`exhaustive:${recordKey}:${exhaustiveSourceKey(filterSource)}`"
      :source="filterSource"
      :initial-value="exhaustiveInitial"
      @change="exhaustiveFilterChanged"
      @settle="exhaustiveFilterSettled"
    />
    <p
      v-for="message in editorErrors"
      :key="message"
      class="text-sm text-error"
      role="alert"
      data-testid="editor-errors"
    >
      {{ message }}
    </p>
  </div>
</template>
