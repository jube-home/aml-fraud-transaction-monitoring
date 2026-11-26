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
import { useQuery } from '@tanstack/vue-query'
import type { FormField, RecordValues } from '../formModel/types'
import { eventsKey, hookApi, toMapping, toRows, type MappingRow } from './hookApi'

const props = defineProps<{ field: FormField; values: RecordValues; disabled?: boolean }>()
const emit = defineEmits<{ change: [name: string, value: unknown] }>()

const { t } = useI18n()

const events = useQuery({ queryKey: eventsKey, queryFn: () => hookApi.events(), retry: false })

function mappingOf(value: unknown): Record<string, string> {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, string>)
    : {}
}

const rows = ref<MappingRow[]>(toRows(mappingOf(props.values[props.field.name])))

const exposed = computed(
  () =>
    events.data.value?.find((event) => event.kind === Number(props.values.eventKind))?.variables ??
    [],
)

watch(
  () => props.values[props.field.name],
  (next) => {
    const incoming = mappingOf(next)

    if (JSON.stringify(incoming) !== JSON.stringify(toMapping(rows.value)))
      rows.value = toRows(incoming)
  },
)

function publish(): void {
  emit('change', props.field.name, toMapping(rows.value))
}

function add(): void {
  rows.value.push({ target: '', source: exposed.value[0] ?? '' })
  publish()
}

function setTarget(index: number, event: Event): void {
  rows.value[index]!.target = (event.target as HTMLInputElement).value
  publish()
}

function setSource(index: number, event: Event): void {
  rows.value[index]!.source = (event.target as HTMLSelectElement).value
  publish()
}

function remove(index: number): void {
  rows.value.splice(index, 1)
  publish()
}
</script>

<template>
  <div class="flex flex-col gap-2" :data-testid="`field-${field.name}`">
    <p class="text-xs text-secondary">
      {{ t('processHooks.mappingNote', { variables: exposed.join(', ') }) }}
    </p>
    <div
      v-for="(row, index) in rows"
      :key="index"
      class="flex gap-2"
      data-testid="hook-mapping-row"
    >
      <input
        type="text"
        :value="row.target"
        class="input input-sm"
        maxlength="64"
        :placeholder="t('processHooks.target')"
        :aria-label="t('processHooks.target')"
        :disabled="disabled"
        data-testid="hook-mapping-target"
        @input="setTarget(index, $event)"
      />
      <select
        class="select select-sm"
        :value="row.source"
        :aria-label="t('processHooks.source')"
        :disabled="disabled"
        data-testid="hook-mapping-source"
        @change="setSource(index, $event)"
      >
        <option v-for="name in exposed" :key="name" :value="name" :selected="name === row.source">
          {{ name }}
        </option>
      </select>
      <button
        type="button"
        class="btn btn-xs"
        :disabled="disabled"
        data-testid="hook-mapping-remove"
        @click="remove(index)"
      >
        {{ t('processHooks.remove') }}
      </button>
    </div>
    <div>
      <button
        type="button"
        class="btn btn-xs"
        :disabled="disabled"
        data-testid="hook-add-mapping"
        @click="add"
      >
        {{ t('processHooks.addMapping') }}
      </button>
    </div>
  </div>
</template>
