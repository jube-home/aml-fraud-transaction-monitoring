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
import { ArrowDown, ArrowRight, ArrowUp, X } from 'lucide-vue-next'
import ExtractionFieldSelect from './ExtractionFieldSelect.vue'
import {
  newStep,
  operandProblem,
  stepsFor,
  valueType,
  type CompositionStep,
  type ValueType,
} from './extractionComposition'
import type { SourceField } from './extractionSourceApi'

const props = defineProps<{
  step: CompositionStep
  number: number
  type: ValueType
  fields: SourceField[]
  canRise?: boolean
  canFall?: boolean
  disabled?: boolean
}>()

const emit = defineEmits<{ change: [step: CompositionStep]; move: [by: number]; remove: [] }>()

const { t } = useI18n()

const options = computed(() => stepsFor(props.type))

const definition = computed(() =>
  options.value.find((item) => item.operator === props.step.operator),
)

const operandFields = computed(() =>
  props.fields.filter((field) => valueType(field.dataTypeId) === props.type),
)

const pair = computed(() => (Array.isArray(props.step.value) ? props.step.value : ['', '']))

const invalid = computed(() => operandProblem(props.step))

const numeric = computed(
  () => definition.value?.input === 'number' || definition.value?.operand !== 'operand',
)

const digits = computed(() => (props.step.operator === 'from_minor_units' ? 6 : 10))

function text(event: Event): string {
  return (event.target as HTMLInputElement).value
}

function typed(value: string): unknown {
  return numeric.value && value !== '' && !Number.isNaN(Number(value)) ? Number(value) : value
}

function choose(event: Event): void {
  const chosen = options.value.find((item) => item.operator === text(event))

  if (chosen) emit('change', newStep(chosen))
}

function setValue(event: Event): void {
  emit('change', { operator: props.step.operator, value: typed(text(event)) })
}

function setField(field: string): void {
  emit('change', field ? { operator: props.step.operator, field } : newStep(definition.value!))
}

function setPair(index: number, event: Event): void {
  const value = [...pair.value]
  value[index] = definition.value?.operand === 'range' ? typed(text(event)) : text(event)
  emit('change', { operator: props.step.operator, value })
}
</script>

<template>
  <li class="flex flex-wrap items-center gap-2" data-testid="extraction-step">
    <span class="badge badge-ghost badge-sm tabular-nums" aria-hidden="true">{{ number }}</span>
    <label class="contents">
      <span class="sr-only">{{ t('extractionSource.composition.step') }} {{ number }}</span>
      <select
        class="select select-sm w-48"
        :class="definition ? '' : 'select-error'"
        :value="step.operator"
        :aria-invalid="!definition || undefined"
        :disabled="disabled"
        @change="choose"
      >
        <option v-if="!definition" :value="step.operator" selected>{{ step.operator }}</option>
        <option
          v-for="item in options"
          :key="item.operator"
          :value="item.operator"
          :selected="item.operator === step.operator"
        >
          {{ t(`extractionSource.composition.operators.${item.operator}`) }}
        </option>
      </select>
    </label>

    <template v-if="definition?.operand === 'operand'">
      <ExtractionFieldSelect
        class="max-w-xs"
        :fields="operandFields"
        :model-value="step.field ?? ''"
        :label="t('extractionSource.composition.operandField')"
        :placeholder="t('extractionSource.composition.fixedValue')"
        :disabled="disabled"
        @update:model-value="setField"
      />
      <label v-if="!step.field" class="input input-sm w-56" :class="invalid ? 'input-error' : ''">
        <span class="label">{{ t('extractionSource.composition.value') }}</span>
        <input
          :type="type === 'number' ? 'number' : type === 'date' ? 'datetime-local' : 'text'"
          step="any"
          :value="step.value ?? ''"
          :aria-invalid="invalid || undefined"
          :disabled="disabled"
          dir="ltr"
          @input="setValue"
        />
      </label>
    </template>
    <label
      v-else-if="definition?.operand === 'digits' || definition?.operand === 'length'"
      class="input input-sm w-44"
      :class="invalid ? 'input-error' : ''"
    >
      <span class="label">
        {{
          t(
            definition.operand === 'digits'
              ? 'extractionSource.composition.places'
              : 'extractionSource.composition.characters',
          )
        }}
      </span>
      <input
        type="number"
        min="0"
        :max="definition.operand === 'digits' ? digits : 1000"
        step="1"
        :value="step.value ?? ''"
        :aria-invalid="invalid || undefined"
        :disabled="disabled"
        @input="setValue"
      />
    </label>
    <template v-else-if="definition?.operand === 'range' || definition?.operand === 'replacement'">
      <label class="input input-sm w-44" :class="invalid ? 'input-error' : ''">
        <span class="label">
          {{
            t(
              definition.operand === 'range'
                ? 'extractionSource.composition.low'
                : 'extractionSource.composition.find',
            )
          }}
        </span>
        <input
          :type="definition.operand === 'range' ? 'number' : 'text'"
          step="any"
          :value="pair[0]"
          :aria-invalid="invalid || undefined"
          :disabled="disabled"
          @input="setPair(0, $event)"
        />
      </label>
      <label
        class="input input-sm w-52"
        :class="invalid && definition.operand === 'range' ? 'input-error' : ''"
      >
        <span class="label">
          {{
            t(
              definition.operand === 'range'
                ? 'extractionSource.composition.high'
                : 'extractionSource.composition.replaceWith',
            )
          }}
        </span>
        <input
          :type="definition.operand === 'range' ? 'number' : 'text'"
          step="any"
          :value="pair[1]"
          :disabled="disabled"
          @input="setPair(1, $event)"
        />
      </label>
    </template>

    <span
      v-if="definition && definition.output !== definition.input"
      class="flex items-center gap-1 text-xs text-secondary"
    >
      <ArrowRight aria-hidden="true" class="size-3 rtl:rotate-180" />
      {{ t(`extractionSource.valueTypes.${definition.output}`) }}
    </span>

    <span class="ms-auto flex items-center">
      <button
        type="button"
        class="btn btn-ghost btn-sm btn-square"
        :disabled="disabled || !canRise"
        :aria-label="t('extractionSource.composition.moveUp', { number })"
        :title="t('extractionSource.composition.moveUp', { number })"
        data-testid="extraction-step-up"
        @click="emit('move', -1)"
      >
        <ArrowUp aria-hidden="true" class="size-4" />
      </button>
      <button
        type="button"
        class="btn btn-ghost btn-sm btn-square"
        :disabled="disabled || !canFall"
        :aria-label="t('extractionSource.composition.moveDown', { number })"
        :title="t('extractionSource.composition.moveDown', { number })"
        data-testid="extraction-step-down"
        @click="emit('move', 1)"
      >
        <ArrowDown aria-hidden="true" class="size-4" />
      </button>
      <button
        type="button"
        class="btn btn-ghost btn-sm btn-square"
        :disabled="disabled"
        :aria-label="t('extractionSource.composition.removeStep', { number })"
        :title="t('extractionSource.composition.remove')"
        @click="emit('remove')"
      >
        <X aria-hidden="true" class="size-4" />
      </button>
    </span>
  </li>
</template>
