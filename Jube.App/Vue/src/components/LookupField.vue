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
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { useApi } from '../api/useApi'
import { isBlank, lookupChoices, lookupSelected, lookupUrl } from '../formModel/lookups'
import type { FormLookup } from '../formModel/types'

const props = defineProps<{
  id: string
  lookup: FormLookup
  modelValue: unknown
  parentValue?: unknown
  disabled?: boolean
  required?: boolean
  invalid?: boolean
  changed?: boolean
  label: string
}>()

const emit = defineEmits<{ 'update:modelValue': [value: unknown] }>()

const { t } = useI18n()

const url = computed(() => lookupUrl(props.lookup, props.parentValue))

const options = useQuery({
  queryKey: computed(() => queryKeys.formLookup(url.value ?? '')),
  queryFn: () => useApi<unknown>(url.value!),
  enabled: computed(() => url.value !== undefined),
  retry: false,
})

const choices = computed(() => lookupChoices(options.data.value, props.lookup))

const waiting = computed(() => url.value === undefined)
const current = computed(() => lookupSelected(choices.value, props.modelValue))
const gone = computed(
  () =>
    Array.isArray(options.data.value) &&
    !isBlank(props.modelValue) &&
    String(props.modelValue) !== '0' &&
    !choices.value.some((choice) => String(choice.value) === current.value),
)

const range = computed(() =>
  choices.value.find(
    (choice) => choice.upper !== undefined && String(choice.value) === current.value,
  ),
)
const level = computed(() => (range.value ? Number(props.modelValue) : 0))

function setLevel(event: Event): void {
  const input = event.target as HTMLInputElement
  const lowest = Number(range.value!.value)
  const typed = input.value.trim() === '' ? lowest : Math.trunc(Number(input.value))
  const bounded = Math.min(range.value!.upper!, Math.max(lowest, typed))

  input.value = String(bounded)
  emit('update:modelValue', bounded)
}

function change(event: Event): void {
  const text = (event.target as HTMLSelectElement).value
  const match = choices.value.find((choice) => String(choice.value) === text)

  emit('update:modelValue', match ? match.value : null)
}
</script>

<template>
  <div :class="lookup.upperField ? 'flex min-w-0 flex-col gap-1' : 'contents'">
    <select
      :id="id"
      class="select select-sm w-full"
      :class="invalid || gone ? 'select-error' : changed ? 'select-info' : ''"
      :disabled="disabled || waiting || options.isError.value"
      :aria-label="label"
      :aria-required="required || undefined"
      :value="current"
      :data-testid="`field-${id}`"
      @change="change"
    >
      <option value="" :disabled="!lookup.allowEmpty">
        {{ options.isLoading.value ? t('crud.loadingChoices') : t('crud.choose') }}
      </option>
      <option v-if="gone" key="gone" :value="current" selected>
        {{ t('crud.choiceGone', { value: current }) }}
      </option>
      <option
        v-for="choice in choices"
        :key="String(choice.value)"
        :value="String(choice.value)"
        :selected="String(choice.value) === current"
      >
        {{ choice.text }}
      </option>
    </select>
    <label
      v-if="range"
      key="level"
      class="input input-sm w-full"
      :class="invalid ? 'input-error' : changed ? 'input-info' : ''"
    >
      <input
        type="number"
        class="grow"
        step="1"
        :min="Number(range.value)"
        :max="range.upper"
        :value="level"
        :disabled="disabled"
        :aria-label="t('crud.exactLevel', { field: label, min: range.value, max: range.upper })"
        :data-testid="`field-${id}-level`"
        @change="setLevel"
      />
      <span class="label" dir="ltr">{{ range.value }} - {{ range.upper }}</span>
    </label>
  </div>
</template>
