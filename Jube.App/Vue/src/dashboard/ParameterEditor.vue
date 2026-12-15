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
import { computed, ref, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { splitFieldErrors } from '../cases/detail/fieldErrors'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { dashboardApi } from './api'
import {
  createBody,
  isRename,
  lockedTileUsing,
  retype,
  sameDraft,
  updateBody,
  type ParameterDraft,
  type ParameterTarget,
} from './parameterDraft'
import { parameterType } from './types'
import { savedAs } from '../naming/tokenName'
import type { ParameterDefinition, TileDefinition } from './types'

const props = defineProps<{
  registryId: number
  target: ParameterTarget
  definition?: ParameterDefinition
  baseline: ParameterDraft
  tiles: TileDefinition[]
  usedBy: number
}>()

const draft = defineModel<ParameterDraft>('draft', { required: true })

const emit = defineEmits<{ close: []; details: [id: number] }>()

const { t } = useI18n()
const queryClient = useQueryClient()

const fields = ['name', 'dataTypeId', 'defaultValue', 'required'] as const
const types = [
  parameterType.text,
  parameterType.integer,
  parameterType.decimal,
  parameterType.dateTime,
  parameterType.flag,
]

const id = useId()
const nameId = `param-name-${id}`

const busy = ref(false)
const confirming = ref(false)
const errors = ref<Record<string, string>>({})
const general = ref<string[]>([])

const readOnly = computed(() => props.definition?.locked === true)
const lockedTile = computed(() =>
  props.definition ? lockedTileUsing(props.definition, props.tiles) : undefined,
)
const dirty = computed(() => !readOnly.value && !sameDraft(draft.value, props.baseline))
const hint = computed(() => savedAs(draft.value.name))
const renaming = computed(
  () =>
    props.definition !== undefined &&
    draft.value.name.trim() !== '' &&
    isRename(props.definition, draft.value),
)

useDirtyGuard(dirty, () => t('crud.leave'))

function typeName(dataTypeId: number): string {
  switch (dataTypeId) {
    case parameterType.integer:
      return t('visualisation.edit.params.type.2')
    case parameterType.decimal:
      return t('visualisation.edit.params.type.3')
    case parameterType.dateTime:
      return t('visualisation.edit.params.type.4')
    case parameterType.flag:
      return t('visualisation.edit.params.type.5')
    default:
      return t('visualisation.edit.params.type.1')
  }
}

function set<K extends keyof ParameterDraft>(key: K, value: ParameterDraft[K]): void {
  draft.value = { ...draft.value, [key]: value }
}

function changeType(event: Event): void {
  draft.value = retype(draft.value, Number((event.target as HTMLSelectElement).value))
}

async function persist(work: () => Promise<unknown>): Promise<void> {
  busy.value = true
  errors.value = {}
  general.value = []

  try {
    await work()
    await queryClient.invalidateQueries({
      queryKey: queryKeys.visualisationParameters(props.registryId),
    })
    await queryClient.invalidateQueries({
      queryKey: queryKeys.visualisationTiles(props.registryId),
    })
    emit('close')
  } catch (error) {
    const split = splitFieldErrors(error, fields)

    errors.value = split.fields
    general.value =
      split.rest.length > 0
        ? split.rest
        : Object.keys(split.fields).length > 0
          ? []
          : [t('visualisation.edit.params.failed')]
  } finally {
    busy.value = false
  }
}

function save(): Promise<void> {
  const definition = props.definition

  return persist(() =>
    definition
      ? dashboardApi.updateParameter(updateBody(definition, draft.value))
      : dashboardApi.createParameter(createBody(props.registryId, draft.value)),
  )
}

function remove(): Promise<void> {
  confirming.value = false

  const definition = props.definition

  return definition ? persist(() => dashboardApi.deleteParameter(definition.id)) : Promise.resolve()
}
</script>

<template>
  <div
    class="flex flex-col gap-3 rounded-box border border-base-300 p-3"
    role="group"
    :aria-label="
      definition
        ? t('visualisation.edit.params.editOne', { name: definition.name ?? '' })
        : t('visualisation.edit.params.add')
    "
    :data-testid="`param-editor-${target}`"
  >
    <div class="flex flex-wrap items-start gap-3">
      <div class="flex w-60 max-w-full flex-col gap-1">
        <label class="flex flex-col gap-1">
          <span class="label text-sm">{{ t('visualisation.edit.params.name') }}</span>
          <input
            type="text"
            class="input input-sm w-full font-mono"
            required
            maxlength="256"
            :value="draft.name"
            :disabled="readOnly || lockedTile !== undefined"
            :aria-invalid="errors.name ? 'true' : 'false'"
            :aria-describedby="`${nameId}-notes`"
            data-testid="param-name"
            @input="set('name', ($event.target as HTMLInputElement).value)"
          />
        </label>
        <div :id="`${nameId}-notes`" class="flex flex-col gap-1 text-xs">
          <p
            v-if="lockedTile"
            key="locked"
            class="text-base-content/70"
            data-testid="param-name-locked"
          >
            {{ t('visualisation.edit.params.nameLocked', { tile: lockedTile.name ?? '' }) }}
          </p>
          <p v-if="hint" key="saved-as" class="text-base-content/70" data-testid="param-saved-as">
            <bdi dir="ltr" class="font-mono"
              >{{ t('visualisation.edit.params.savedAs', { name: hint }) }}
            </bdi>
          </p>
          <p
            v-if="renaming"
            key="rename"
            class="text-base-content/70"
            data-testid="param-rename-effect"
          >
            {{ t('visualisation.edit.params.renameEffect', { count: usedBy }) }}
          </p>
          <p v-if="errors.name" key="error" class="text-error" data-testid="param-name-error">
            {{ errors.name }}
          </p>
        </div>
      </div>

      <div class="flex flex-col gap-1">
        <label class="flex flex-col gap-1">
          <span class="label text-sm">{{ t('visualisation.edit.params.dataType') }}</span>
          <select
            class="select select-sm w-40"
            :value="draft.dataTypeId"
            :disabled="readOnly"
            :aria-invalid="errors.dataTypeId ? 'true' : 'false'"
            data-testid="param-type"
            @change="changeType"
          >
            <option v-for="option in types" :key="option" :value="option">
              {{ typeName(option) }}
            </option>
          </select>
        </label>
        <p v-if="errors.dataTypeId" class="text-xs text-error" data-testid="param-type-error">
          {{ errors.dataTypeId }}
        </p>
      </div>

      <div class="flex flex-col gap-1">
        <label class="flex flex-col gap-1">
          <span class="label text-sm">{{
            draft.dataTypeId === parameterType.dateTime
              ? t('visualisation.edit.params.daysBefore')
              : t('visualisation.edit.params.default')
          }}</span>
          <input
            v-if="draft.dataTypeId === parameterType.flag"
            key="flag"
            type="checkbox"
            class="toggle toggle-sm my-1.5"
            :checked="draft.defaultValue === '1'"
            :disabled="readOnly"
            data-testid="param-default"
            @change="set('defaultValue', ($event.target as HTMLInputElement).checked ? '1' : '0')"
          />
          <input
            v-else
            key="value"
            class="input input-sm w-44"
            :class="draft.dataTypeId === parameterType.text ? '' : 'font-mono'"
            :type="draft.dataTypeId === parameterType.text ? 'text' : 'number'"
            :step="draft.dataTypeId === parameterType.decimal ? 'any' : 1"
            :required="draft.dataTypeId !== parameterType.text"
            maxlength="256"
            :value="draft.defaultValue"
            :disabled="readOnly"
            :aria-invalid="errors.defaultValue ? 'true' : 'false'"
            data-testid="param-default"
            @input="set('defaultValue', ($event.target as HTMLInputElement).value)"
          />
        </label>
        <p v-if="errors.defaultValue" class="text-xs text-error" data-testid="param-default-error">
          {{ errors.defaultValue }}
        </p>
      </div>

      <label class="flex flex-col gap-1">
        <span class="label text-sm">{{ t('visualisation.edit.params.required') }}</span>
        <input
          type="checkbox"
          class="toggle toggle-sm my-1.5"
          :checked="draft.required"
          :disabled="readOnly"
          data-testid="param-required"
          @change="set('required', ($event.target as HTMLInputElement).checked)"
        />
      </label>
    </div>

    <p
      v-for="message in general"
      :key="message"
      role="alert"
      class="text-sm text-error"
      data-testid="param-failed"
    >
      {{ message }}
    </p>

    <div class="flex flex-wrap items-center gap-2">
      <button
        v-if="definition"
        type="button"
        class="btn btn-sm btn-link px-0"
        data-testid="param-history"
        @click="emit('details', definition.id)"
      >
        {{ t('visualisation.edit.params.history') }}
      </button>
      <div class="ms-auto flex flex-wrap items-center gap-2">
        <button
          v-if="definition && !readOnly"
          type="button"
          class="btn btn-sm btn-error btn-outline"
          :disabled="busy"
          data-testid="param-delete"
          @click="confirming = true"
        >
          {{ t('visualisation.edit.params.delete') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          :disabled="busy"
          data-testid="param-cancel"
          @click="emit('close')"
        >
          {{ t('visualisation.edit.params.cancel') }}
        </button>
        <button
          v-if="!readOnly"
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="busy || (definition !== undefined && !dirty)"
          data-testid="param-save"
          @click="save"
        >
          <span v-if="busy" class="loading loading-spinner loading-xs"></span>
          {{ t('visualisation.edit.params.save') }}
        </button>
      </div>
    </div>

    <ConfirmDialog
      id="param-delete"
      :open="confirming"
      :title="t('visualisation.edit.params.deleteTitle', { name: definition?.name ?? '' })"
      :body="t('visualisation.edit.params.deleteBody', { count: usedBy })"
      :confirm-label="t('visualisation.edit.params.delete')"
      :cancel-label="t('visualisation.edit.params.cancel')"
      @confirm="remove"
      @cancel="confirming = false"
    />
  </div>
</template>
