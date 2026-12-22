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
import { computed, onBeforeUnmount, ref, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { Plus, X } from 'lucide-vue-next'
import RuleBuilderIsland from '../components/RuleBuilderIsland.vue'
import { ruleBuilderApi } from '../ruleBuilder/api'
import { filtersFromCompletions } from '../ruleBuilder/filters'
import type { BuilderGroup } from '../ruleBuilder/types'
import {
  conditionCompletions,
  maximumParts,
  operatorsForConditions,
  type CompositionCase,
} from './extractionComposition'
import type { SourceField } from './extractionSourceApi'

const props = defineProps<{
  cases: CompositionCase[]
  fields: SourceField[]
  disabled?: boolean
}>()

const emit = defineEmits<{ change: [cases: CompositionCase[]] }>()

const { t } = useI18n()

let next = 0

const rows = ref(props.cases.map((item) => ({ key: next++, initial: item.when, failed: false })))

const islands = useTemplateRef<{ getRules: (lenient?: boolean) => BuilderGroup | null }[]>('island')

const timers = new Map<number, ReturnType<typeof setTimeout>>()

const operators = useQuery({
  queryKey: ['lookup', 'builderOperators'] as const,
  queryFn: () => ruleBuilderApi.operators(),
  retry: false,
})

const conditions = computed(() => operatorsForConditions(operators.data.value ?? []))

const built = computed(() =>
  filtersFromCompletions(conditionCompletions(props.fields), conditions.value, {
    yes: t('filterBuilder.yes'),
    no: t('filterBuilder.no'),
  }),
)

function read(key: number): void {
  clearTimeout(timers.get(key))
  timers.set(
    key,
    setTimeout(() => {
      const index = rows.value.findIndex((row) => row.key === key)
      const rules = islands.value?.[index]?.getRules(true)

      if (!rules || !props.cases[index]) return

      emit(
        'change',
        props.cases.map((item, at) => (at === index ? { ...item, when: rules } : item)),
      )
    }, 250),
  )
}

function setLabel(index: number, event: Event): void {
  const label = (event.target as HTMLInputElement).value

  emit(
    'change',
    props.cases.map((item, at) => (at === index ? { ...item, label } : item)),
  )
}

function add(): void {
  const when: BuilderGroup = { condition: 'AND', rules: [] }

  rows.value = [...rows.value, { key: next++, initial: when, failed: false }]
  emit('change', [...props.cases, { when, label: '' }])
}

function remove(index: number): void {
  const key = rows.value[index]?.key

  if (key !== undefined) {
    clearTimeout(timers.get(key))
    timers.delete(key)
  }

  rows.value = rows.value.filter((_, at) => at !== index)
  emit(
    'change',
    props.cases.filter((_, at) => at !== index),
  )
}

onBeforeUnmount(() => timers.forEach((timer) => clearTimeout(timer)))
</script>

<template>
  <div class="flex min-w-0 flex-col gap-2">
    <h4 class="flex items-center gap-2 text-sm heading-title">
      {{ t('extractionSource.composition.cases') }}
      <span class="badge badge-ghost badge-xs tabular-nums">
        {{ t('extractionSource.of', { count: rows.length, total: maximumParts }) }}
      </span>
    </h4>
    <p v-if="operators.isError.value" class="text-sm text-error" role="alert">
      {{ t('extractionSource.composition.builderFailed') }}
    </p>
    <template v-else-if="operators.data.value && built.filters.length">
      <fieldset
        v-for="(row, index) in rows"
        :key="row.key"
        class="fieldset rounded-box border-base-300 min-w-0 border p-3"
        data-testid="extraction-case"
      >
        <legend class="fieldset-legend">
          {{ t('extractionSource.composition.case', { number: index + 1 }) }}
        </legend>
        <RuleBuilderIsland
          ref="island"
          :filters="built.filters"
          :operators="conditions"
          :context="built.context"
          :initial-rules="row.initial"
          :readonly="disabled"
          @change="read(row.key)"
          @restore-failed="row.failed = true"
        />
        <p
          v-if="row.failed"
          role="status"
          class="alert alert-warning text-sm"
          data-testid="extraction-case-restore-failed"
        >
          {{ t('filterBuilder.restoreFailed') }}
        </p>
        <div class="flex flex-wrap items-center gap-2">
          <label
            class="input input-sm min-w-0 flex-1"
            :class="cases[index]?.label ? '' : 'input-warning'"
          >
            <span class="label">{{ t('extractionSource.composition.label') }}</span>
            <input
              maxlength="256"
              :value="cases[index]?.label ?? ''"
              :disabled="disabled"
              dir="auto"
              data-testid="extraction-case-label"
              @input="setLabel(index, $event)"
            />
          </label>
          <button
            type="button"
            class="btn btn-ghost btn-sm"
            :disabled="disabled"
            :aria-label="t('extractionSource.composition.removeCase', { number: index + 1 })"
            @click="remove(index)"
          >
            <X aria-hidden="true" class="size-4" />
            {{ t('extractionSource.composition.remove') }}
          </button>
        </div>
      </fieldset>
    </template>
    <button
      type="button"
      class="btn btn-sm self-start"
      :disabled="disabled || rows.length >= maximumParts"
      data-testid="extraction-add-case"
      @click="add"
    >
      <Plus aria-hidden="true" class="size-4" />
      {{ t('extractionSource.composition.addCase') }}
    </button>
  </div>
</template>
