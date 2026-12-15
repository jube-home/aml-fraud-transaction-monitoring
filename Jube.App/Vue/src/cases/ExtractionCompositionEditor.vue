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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { Info, Plus, X } from 'lucide-vue-next'
import ExtractionCasesEditor from './ExtractionCasesEditor.vue'
import ExtractionFieldSelect from './ExtractionFieldSelect.vue'
import ExtractionStepRow from './ExtractionStepRow.vue'
import {
  kind,
  maximumParts,
  newStep,
  reconcile,
  stepsFor,
  takesInputs,
  takesSteps,
  typeBefore,
  type Composition,
  type CompositionStep,
  type ValueType,
} from './extractionComposition'
import type { SourceField } from './extractionSourceApi'

const props = defineProps<{
  kindId: number
  composition: Composition
  fields: SourceField[]
  disabled?: boolean
}>()

const emit = defineEmits<{ change: [composition: Composition] }>()

const { t } = useI18n()

const removed = ref<{ count: number; type: ValueType }>()

const maximumInputs = computed(() => (props.kindId === kind.calculate ? 1 : maximumParts))

const inputs = computed(() => {
  const list = props.composition.inputs.slice(0, maximumInputs.value)

  return list.length ? list : [{ id: '' }]
})

const chosen = computed(() =>
  inputs.value.map((input) => props.fields.find((field) => field.id === input.id)),
)

const unsettled = computed(() => props.kindId === kind.calculate && !inputs.value[0]?.id)

const result = computed(() =>
  typeBefore(props.kindId, props.composition, props.fields, props.composition.steps.length),
)

const nextSteps = computed(() => stepsFor(result.value))

function dataType(id: number): string {
  return t(`extractionSource.dataTypes.${id}`)
}

function update(patch: Partial<Composition>): void {
  emit('change', { ...props.composition, ...patch })
}

function shape(patch: Partial<Composition>): void {
  const next = { ...props.composition, ...patch }

  if (!props.fields.length) {
    emit('change', next)

    return
  }

  const settled = reconcile(props.kindId, next, props.fields)

  removed.value = settled.removed ? { count: settled.removed, type: settled.type } : undefined
  emit('change', settled.composition)
}

function setInput(index: number, id: string): void {
  shape({ inputs: inputs.value.map((input, at) => (at === index ? { id } : input)) })
}

function removeInput(index: number): void {
  shape({ inputs: inputs.value.filter((_, at) => at !== index) })
}

function setStep(index: number, step: CompositionStep): void {
  shape({ steps: props.composition.steps.map((item, at) => (at === index ? step : item)) })
}

function removeStep(index: number): void {
  shape({ steps: props.composition.steps.filter((_, at) => at !== index) })
}

function moved(index: number, by: number): CompositionStep[] | undefined {
  const steps = [...props.composition.steps]
  const from = steps[index]
  const to = steps[index + by]

  if (!from || !to) return undefined

  steps[index] = to
  steps[index + by] = from

  return reconcile(props.kindId, { ...props.composition, steps }, props.fields).removed
    ? undefined
    : steps
}

function moveStep(index: number, by: number): void {
  const steps = moved(index, by)

  if (steps) shape({ steps })
}

function others(index: number): string[] {
  return inputs.value.filter((input, at) => at !== index && input.id).map((input) => input.id)
}

function addStep(): void {
  const definition = nextSteps.value[0]

  if (definition) shape({ steps: [...props.composition.steps, newStep(definition)] })
}

function text(event: Event): string {
  return (event.target as HTMLInputElement).value
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="extraction-composition">
    <section
      v-if="takesInputs(kindId)"
      class="card card-border card-sm border-base-300 bg-base-100 min-w-0"
    >
      <div class="card-body">
        <h4 class="heading-title text-sm">
          {{ t('extractionSource.composition.inputs') }}
          <span v-if="maximumInputs > 1" class="badge badge-ghost badge-xs tabular-nums">
            {{
              t('extractionSource.of', {
                count: composition.inputs.filter((input) => input.id).length,
                total: maximumInputs,
              })
            }}
          </span>
        </h4>
        <ol class="flex flex-col gap-2">
          <li
            v-for="(input, index) in inputs"
            :key="index"
            class="flex flex-wrap items-center gap-2"
            data-testid="extraction-input"
          >
            <span
              v-if="maximumInputs > 1"
              class="badge badge-ghost badge-sm tabular-nums"
              aria-hidden="true"
            >
              {{ index + 1 }}
            </span>
            <ExtractionFieldSelect
              :fields="fields"
              :model-value="input.id"
              :label="t('extractionSource.composition.input', { number: index + 1 })"
              :placeholder="t('extractionSource.choose')"
              :disabled="disabled"
              :taken="others(index)"
              @update:model-value="setInput(index, $event)"
            />
            <template v-if="chosen[index]">
              <span class="badge badge-ghost badge-sm">
                {{ dataType(chosen[index].dataTypeId) }}
              </span>
              <span v-if="chosen[index].archiveKey" class="badge badge-primary badge-soft badge-sm">
                {{ t('extractionSource.archiveKey') }}
              </span>
            </template>
            <button
              v-if="inputs.length > 1"
              type="button"
              class="btn btn-ghost btn-sm btn-square"
              :disabled="disabled"
              :aria-label="t('extractionSource.composition.removeInput', { number: index + 1 })"
              :title="t('extractionSource.composition.remove')"
              @click="removeInput(index)"
            >
              <X aria-hidden="true" class="size-4" />
            </button>
          </li>
        </ol>
        <button
          v-if="maximumInputs > 1"
          type="button"
          class="btn btn-sm self-start"
          :disabled="
            disabled || inputs.length >= maximumInputs || inputs.some((input) => !input.id)
          "
          data-testid="extraction-add-input"
          @click="update({ inputs: [...inputs, { id: '' }] })"
        >
          <Plus aria-hidden="true" class="size-4" />
          {{ t('extractionSource.composition.addInput') }}
        </button>

        <label v-if="kindId === kind.join" class="input input-sm w-56">
          <span class="label">{{ t('extractionSource.composition.separator') }}</span>
          <input
            class="font-mono"
            maxlength="16"
            :value="composition.separator"
            :disabled="disabled"
            @input="update({ separator: text($event) })"
          />
        </label>
      </div>
    </section>

    <section
      v-if="takesSteps(kindId)"
      class="card card-border card-sm border-base-300 bg-base-100 min-w-0"
    >
      <div class="card-body">
        <h4 class="heading-title text-sm">
          {{ t('extractionSource.composition.steps') }}
          <span class="badge badge-ghost badge-xs tabular-nums">
            {{ t('extractionSource.of', { count: composition.steps.length, total: maximumParts }) }}
          </span>
        </h4>
        <div
          v-if="removed"
          role="status"
          class="alert alert-info alert-soft text-sm"
          data-testid="extraction-steps-removed"
        >
          <Info aria-hidden="true" class="size-4" />
          <span>
            {{
              t('extractionSource.composition.stepsRemoved', {
                count: removed.count,
                type: t(`extractionSource.valueTypes.${removed.type}`),
              })
            }}
          </span>
          <button
            type="button"
            class="btn btn-ghost btn-xs btn-square"
            :aria-label="t('extractionSource.composition.dismiss')"
            @click="removed = undefined"
          >
            <X aria-hidden="true" class="size-4" />
          </button>
        </div>
        <ol v-if="composition.steps.length" class="flex flex-col gap-2">
          <ExtractionStepRow
            v-for="(item, index) in composition.steps"
            :key="index"
            :step="item"
            :number="index + 1"
            :type="typeBefore(kindId, composition, fields, index)"
            :fields="fields"
            :disabled="disabled"
            :can-rise="!!moved(index, -1)"
            :can-fall="!!moved(index, 1)"
            @change="setStep(index, $event)"
            @move="moveStep(index, $event)"
            @remove="removeStep(index)"
          />
        </ol>
        <div class="flex flex-wrap items-center gap-3">
          <button
            type="button"
            class="btn btn-sm"
            :disabled="
              disabled || unsettled || composition.steps.length >= maximumParts || !nextSteps.length
            "
            data-testid="extraction-add-step"
            @click="addStep"
          >
            <Plus aria-hidden="true" class="size-4" />
            {{ t('extractionSource.composition.addStep') }}
          </button>
          <span
            v-if="!unsettled"
            class="text-xs text-secondary"
            data-testid="extraction-result-type"
          >
            {{
              t('extractionSource.composition.gives', {
                type: t(`extractionSource.valueTypes.${result}`),
              })
            }}
          </span>
        </div>
      </div>
    </section>

    <section
      v-if="kindId === kind.cases"
      class="card card-border card-sm border-base-300 bg-base-100 min-w-0"
    >
      <div class="card-body">
        <ExtractionCasesEditor
          :cases="composition.cases"
          :fields="fields"
          :disabled="disabled"
          @change="update({ cases: $event })"
        />
        <div class="flex flex-col gap-1">
          <label class="input input-sm w-full">
            <span class="label">{{ t('extractionSource.composition.otherwise') }}</span>
            <input
              maxlength="256"
              :value="composition.otherwise"
              :disabled="disabled"
              dir="auto"
              @input="update({ otherwise: text($event) })"
            />
          </label>
          <p class="text-xs text-secondary">
            {{ t('extractionSource.composition.otherwiseHelp') }}
          </p>
        </div>
      </div>
    </section>
  </div>
</template>
