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
import { Plus, Trash2 } from 'lucide-vue-next'
import type { FormField, RecordValues } from '../formModel/types'
import { eventsKey, hookApi, toMapping, toRows, type MappingRow } from './hookApi'
import TablePort from '../components/TablePort.vue'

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
  <div
    class="flex min-w-0 flex-col gap-3 rounded-box border border-base-300 p-3"
    :data-testid="`field-${field.name}`"
  >
    <div class="flex flex-wrap items-center gap-3">
      <p class="min-w-0 flex-1 text-xs text-secondary">
        {{ t('processHooks.mappingNote', { variables: exposed.join(', ') }) }}
      </p>
      <span
        class="inline-flex"
        :title="exposed.length === 0 ? t('processHooks.noVariables') : undefined"
      >
        <button
          type="button"
          class="btn btn-sm"
          :disabled="disabled || exposed.length === 0"
          data-testid="hook-add-mapping"
          @click="add"
        >
          <Plus aria-hidden="true" class="size-4" />
          {{ t('processHooks.addMapping') }}
        </button>
      </span>
    </div>

    <p
      v-if="rows.length === 0"
      key="empty"
      class="text-sm text-secondary"
      data-testid="hook-mapping-empty"
    >
      {{ t('processHooks.mappingEmpty') }}
    </p>
    <TablePort v-else key="rows">
      <table class="table table-sm table-zebra table-pin-rows jube-table">
        <thead>
          <tr>
            <th>{{ t('processHooks.source') }}</th>
            <th>{{ t('processHooks.target') }}</th>
            <th class="w-px">{{ t('crud.actions') }}</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="(row, index) in rows" :key="index" data-testid="hook-mapping-row">
            <td>
              <select
                class="select select-sm w-full min-w-40"
                :value="row.source"
                :aria-label="t('processHooks.source')"
                :disabled="disabled"
                data-testid="hook-mapping-source"
                @change="setSource(index, $event)"
              >
                <option
                  v-for="name in exposed"
                  :key="name"
                  :value="name"
                  :selected="name === row.source"
                >
                  {{ name }}
                </option>
              </select>
            </td>
            <td>
              <input
                type="text"
                :value="row.target"
                class="input input-sm w-full min-w-40 font-mono"
                maxlength="64"
                :placeholder="t('processHooks.targetExample')"
                :aria-label="t('processHooks.target')"
                :disabled="disabled"
                data-testid="hook-mapping-target"
                @input="setTarget(index, $event)"
              />
            </td>
            <td>
              <button
                type="button"
                class="btn btn-sm btn-error btn-outline"
                :disabled="disabled"
                data-testid="hook-mapping-remove"
                @click="remove(index)"
              >
                <Trash2 aria-hidden="true" class="size-4" />
                {{ t('processHooks.remove') }}
              </button>
            </td>
          </tr>
        </tbody>
      </table>
    </TablePort>
  </div>
</template>
