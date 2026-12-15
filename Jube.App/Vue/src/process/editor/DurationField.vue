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
import {
  durationUnits,
  fromIsoDuration,
  maximumAmount,
  toIsoDuration,
  type DurationUnit,
} from './durations'

const props = defineProps<{
  iso: string
  label: string
  testid: string
  units?: DurationUnit[]
  max?: number
}>()
const emit = defineEmits<{ change: [iso: string | null] }>()

const { t } = useI18n()

const parsed = computed(() => fromIsoDuration(props.iso))
const unrepresentable = computed(() => props.iso.trim() !== '' && parsed.value === null)

const amount = ref(parsed.value === null ? '' : String(parsed.value.amount))
const unit = ref<DurationUnit>(parsed.value?.unit ?? 'hours')
const choices = computed(() => props.units ?? durationUnits)
const ceiling = computed(() => props.max ?? maximumAmount)

watch(
  () => props.iso,
  () => {
    amount.value = parsed.value === null ? '' : String(parsed.value.amount)

    if (parsed.value !== null) unit.value = parsed.value.unit
  },
)

const invalid = computed(() => {
  const trimmed = String(amount.value ?? '').trim()

  return (
    trimmed !== '' &&
    (toIsoDuration(Number(trimmed), unit.value) === null || Number(trimmed) > ceiling.value)
  )
})

function commit(): void {
  const trimmed = String(amount.value ?? '').trim()

  if (invalid.value) return

  emit('change', trimmed === '' ? null : toIsoDuration(Number(trimmed), unit.value))
}
</script>

<template>
  <fieldset class="fieldset">
    <legend class="fieldset-legend">{{ label }}</legend>
    <div class="flex items-center gap-2">
      <input
        v-model="amount"
        type="number"
        min="1"
        :max="ceiling"
        step="1"
        class="input input-sm w-24"
        :aria-label="label"
        :aria-invalid="invalid"
        :data-testid="`${testid}-amount`"
        @change="commit"
      />
      <select
        v-model="unit"
        class="select select-sm w-32"
        :aria-label="t('editor.unit')"
        :data-testid="`${testid}-unit`"
        @change="commit"
      >
        <option v-for="option in choices" :key="option" :value="option">
          {{ t(`editor.units.${option}`) }}
        </option>
      </select>
    </div>
    <p v-if="unrepresentable" class="text-base-content/70 text-xs" :data-testid="`${testid}-other`">
      {{ t('editor.durationOther', { value: iso }) }}
    </p>
    <p v-if="invalid" role="alert" class="text-error text-xs">
      {{ t('editor.durationInvalid', { max: ceiling }) }}
    </p>
  </fieldset>
</template>
