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
import { Pencil, Play, Plus } from 'lucide-vue-next'
import { useBeatContext } from '../story/beatContext'
import ParameterEditor from './ParameterEditor.vue'
import { draftOf, newDraft, type ParameterDraft, type ParameterTarget } from './parameterDraft'
import type { ParameterAudit, ParameterUse } from './parameters'
import {
  parameterType,
  type ParameterDefinition,
  type ParameterValues,
  type TileDefinition,
} from './types'

const props = withDefaults(
  defineProps<{
    definitions: ParameterDefinition[]
    values: ParameterValues
    missing: number[]
    running?: boolean
    editable?: boolean
    audit?: ParameterAudit
    registryId?: number
    tiles?: TileDefinition[]
  }>(),
  { editable: false, audit: undefined, registryId: 0, tiles: () => [] },
)

const emit = defineEmits<{ change: [id: number, value: string]; run: []; details: [id: number] }>()

const { t } = useI18n()

const editor = useBeatContext<{
  open: ParameterTarget | undefined
  draft: ParameterDraft | undefined
  baseline: ParameterDraft | undefined
}>('parameters', () => ({ open: undefined, draft: undefined, baseline: undefined }))

const opened = computed(() =>
  typeof editor.open === 'number'
    ? props.definitions.find((definition) => definition.id === editor.open)
    : undefined,
)
const editing = computed(
  () =>
    props.editable &&
    editor.draft !== undefined &&
    editor.baseline !== undefined &&
    (editor.open === 'new' || opened.value !== undefined),
)

function begin(target: ParameterTarget, draft: ParameterDraft): void {
  editor.open = target
  editor.draft = { ...draft }
  editor.baseline = { ...draft }
}

function edit(definition: ParameterDefinition): void {
  if (editor.open === definition.id) return close()

  begin(definition.id, draftOf(definition))
}

function add(): void {
  begin('new', newDraft())
}

function declare(use: ParameterUse): void {
  begin('new', newDraft(use.name))
}

function close(): void {
  editor.open = undefined
  editor.draft = undefined
  editor.baseline = undefined
}

function used(id: number): number {
  return props.audit?.usage[id] ?? 0
}
</script>

<template>
  <fieldset
    class="fieldset sticky top-0 z-10 rounded-box border border-base-300 bg-base-100 px-3 pb-3 print:hidden"
    data-testid="visualisation-parameters"
  >
    <legend class="fieldset-legend">{{ t('visualisation.edit.params.legend') }}</legend>
    <form class="flex flex-wrap items-start gap-3" novalidate @submit.prevent="emit('run')">
      <div
        v-for="definition in definitions"
        :key="definition.id"
        class="flex flex-col gap-1"
        :data-testid="`parameter-control-${definition.id}`"
      >
        <div class="join">
          <label
            v-if="definition.dataTypeId === parameterType.flag"
            class="label me-2 h-8 gap-2 text-sm text-base-content"
          >
            <input
              type="checkbox"
              class="toggle toggle-sm"
              :checked="values[definition.id] === '1'"
              :data-testid="`parameter-${definition.id}`"
              @change="
                emit(
                  'change',
                  definition.id,
                  ($event.target as HTMLInputElement).checked ? '1' : '0',
                )
              "
            />
            <span dir="auto">{{ definition.name }}</span>
          </label>
          <label v-else class="input input-sm join-item w-60 max-w-full">
            <span class="label" dir="auto">{{ definition.name }}</span>
            <input
              class="grow"
              :class="definition.dataTypeId !== parameterType.text ? 'font-mono' : ''"
              :type="
                definition.dataTypeId === parameterType.dateTime
                  ? 'datetime-local'
                  : definition.dataTypeId === parameterType.text
                    ? 'text'
                    : 'number'
              "
              :step="definition.dataTypeId === parameterType.integer ? 1 : 'any'"
              :value="values[definition.id]"
              :aria-invalid="missing.includes(definition.id) ? 'true' : 'false'"
              :aria-required="definition.required ? 'true' : 'false'"
              :data-testid="`parameter-${definition.id}`"
              @input="emit('change', definition.id, ($event.target as HTMLInputElement).value)"
            />
            <span v-if="definition.required" key="required" class="text-xs text-base-content/70">{{
              t('visualisation.required')
            }}</span>
          </label>
          <button
            v-if="editable"
            key="edit"
            type="button"
            class="btn btn-sm btn-square join-item"
            :class="editor.open === definition.id ? 'btn-active' : ''"
            :aria-label="t('visualisation.edit.params.editOne', { name: definition.name ?? '' })"
            :title="t('visualisation.edit.params.editOne', { name: definition.name ?? '' })"
            :aria-expanded="editor.open === definition.id"
            :data-testid="`param-edit-${definition.id}`"
            @click="edit(definition)"
          >
            <Pencil class="size-4" aria-hidden="true" />
          </button>
        </div>
        <span
          v-if="missing.includes(definition.id)"
          key="missing"
          class="text-sm text-error"
          :data-testid="`parameter-${definition.id}-missing`"
          >{{ t('visualisation.requiredMessage') }}</span
        >
        <span
          v-if="editable && audit"
          key="usage"
          class="badge badge-sm"
          :class="used(definition.id) === 0 ? 'badge-warning' : 'badge-soft'"
          :data-testid="`param-usage-${definition.id}`"
          >{{
            used(definition.id) === 0
              ? t('visualisation.edit.params.unused')
              : t('visualisation.edit.params.usedBy', { count: used(definition.id) })
          }}</span
        >
      </div>

      <template v-if="editable">
        <button
          v-for="use in audit?.undeclared ?? []"
          :key="use.name"
          type="button"
          class="btn btn-sm btn-dash"
          :data-testid="`param-declare-${use.name}`"
          @click="declare(use)"
        >
          <Plus class="size-4" aria-hidden="true" />
          <bdi dir="ltr"
            >{{
              t('visualisation.edit.params.declare', { name: use.name, count: use.tiles.length })
            }}
          </bdi>
        </button>
        <button
          type="button"
          class="btn btn-sm"
          :class="editor.open === 'new' ? 'btn-active' : ''"
          :aria-expanded="editor.open === 'new'"
          data-testid="param-add"
          @click="add"
        >
          <Plus class="size-4" aria-hidden="true" />
          {{ t('visualisation.edit.params.add') }}
        </button>
        <span
          v-if="definitions.length === 0 && (audit?.undeclared.length ?? 0) === 0"
          key="none"
          class="self-center text-sm text-base-content/70"
          data-testid="param-none"
        >
          {{ t('visualisation.edit.params.none') }}
        </span>
      </template>

      <button
        v-if="definitions.length > 0"
        key="run"
        type="submit"
        class="btn btn-sm"
        :class="editing ? '' : 'btn-primary'"
        :disabled="running"
        data-testid="visualisation-run"
      >
        <Play aria-hidden="true" class="size-4" />
        {{ t('visualisation.run') }}
      </button>
    </form>

    <ParameterEditor
      v-if="editing && editor.draft && editor.baseline && editor.open !== undefined"
      :key="String(editor.open)"
      :draft="editor.draft"
      :registry-id="registryId"
      :target="editor.open"
      :definition="opened"
      :baseline="editor.baseline"
      :tiles="tiles"
      :used-by="opened ? used(opened.id) : 0"
      @update:draft="editor.draft = $event"
      @close="close"
      @details="emit('details', $event)"
    />
  </fieldset>
</template>
