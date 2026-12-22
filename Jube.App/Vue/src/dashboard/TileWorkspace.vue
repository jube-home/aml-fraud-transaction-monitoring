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
import { useQuery } from '@tanstack/vue-query'
import { ApiError } from '../api/useApi'
import { queryKeys } from '../api/queryKeys'
import TabStrip from '../components/TabStrip.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import DatasourceBuilder from '../datasource/DatasourceBuilder.vue'
import type { CardParameter, DatasourceValue } from '../datasource/types'
import { dashboardApi } from './api'
import { editedTile } from './tileEdit'
import VisualisationRecord from './VisualisationRecord.vue'
import type { TileDefinition } from './types'

const props = defineProps<{
  tileId: number
  registryId: number
  parameters: CardParameter[]
}>()

const emit = defineEmits<{ saved: [tile: TileDefinition] }>()

const { t } = useI18n()

const query = useQuery({
  queryKey: computed(() => queryKeys.visualisationTile(props.tileId)),
  queryFn: () => dashboardApi.readTile(props.tileId),
  staleTime: 0,
  gcTime: 0,
  retry: false,
})

const source = computed(() => query.data.value)
const tab = ref<'query' | 'details'>('query')

const name = ref<string | undefined>()
const value = ref<DatasourceValue | undefined>()
const status = ref<'idle' | 'saving' | 'conflict' | 'invalid' | 'failed'>('idle')

const tabs = computed(() => [
  { key: 'query', label: t('visualisation.edit.tile.query') },
  { key: 'details', label: t('visualisation.edit.tile.details') },
])
const shownName = computed(() => name.value ?? String(source.value?.name ?? ''))
const locked = computed(
  () => Number(source.value?.locked ?? 0) === 1 || source.value?.locked === true,
)
const changed = computed(
  () =>
    source.value !== undefined &&
    (shownName.value !== String(source.value.name ?? '') ||
      (value.value !== undefined &&
        JSON.stringify(editedTile(source.value, shownName.value, value.value)) !==
          JSON.stringify(editedTile(source.value, String(source.value.name ?? ''), initial())))),
)
const committed = ref(false)
const dirty = computed(() => changed.value && !committed.value)
const canSave = computed(
  () =>
    !locked.value &&
    changed.value &&
    shownName.value.trim().length > 0 &&
    value.value?.valid === true &&
    status.value !== 'saving',
)
const problem = computed(() => {
  switch (status.value) {
    case 'conflict':
      return t('visualisation.edit.tile.conflict')
    case 'invalid':
      return t('visualisation.edit.tile.invalid')
    case 'failed':
      return t('visualisation.edit.tile.failed')
    default:
      return query.isError.value ? t('visualisation.edit.tile.loadFailed') : undefined
  }
})
const path = computed(
  () => `adminVisualisations:${props.registryId},VisualisationRegistryDatasource:${props.tileId}`,
)

function initial(): DatasourceValue {
  const row = source.value!

  return {
    command: String(row.command ?? ''),
    displayKindId: Number(row.displayKindId ?? 0),
    includeGrid: Boolean(row.includeGrid),
    mapping: (row.mapping as DatasourceValue['mapping']) ?? [],
    gridHidden: Array.isArray(row.gridHidden) ? (row.gridHidden as string[]) : [],
    templateText: String(row.templateText ?? ''),
    valid: true,
  }
}

async function save(): Promise<void> {
  status.value = 'saving'

  try {
    const saved = await dashboardApi.updateTile(
      editedTile(source.value!, shownName.value, value.value!),
    )

    committed.value = true
    emit('saved', saved)
  } catch (error) {
    status.value =
      error instanceof ApiError && error.kind === 'conflict'
        ? 'conflict'
        : error instanceof ApiError && error.kind === 'validation'
          ? 'invalid'
          : 'failed'
  }
}

useDirtyGuard(dirty, () => t('crud.leave'))
</script>

<template>
  <section class="flex min-w-0 flex-col gap-3" data-testid="tile-workspace">
    <div class="flex flex-wrap items-center gap-3">
      <p class="min-w-0 flex-1 text-xs text-secondary">
        {{ t('visualisation.edit.tile.subtitle') }}
      </p>
      <button
        v-if="tab === 'query'"
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!canSave"
        data-testid="tile-workspace-save"
        @click="save"
      >
        {{ t('visualisation.edit.tile.save') }}
      </button>
    </div>

    <p
      v-if="problem"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="tile-workspace-problem"
    >
      {{ problem }}
    </p>

    <div v-if="!source && !query.isError.value" class="skeleton h-40 w-full"></div>

    <template v-if="source">
      <TabStrip
        :label="t('visualisation.edit.tile.sections')"
        :current="tab"
        :tabs="tabs"
        @choose="tab = $event as 'query' | 'details'"
      />

      <div v-show="tab === 'query'" class="flex flex-col gap-4">
        <p v-if="locked" class="alert alert-info text-sm" data-testid="tile-workspace-locked">
          {{ t('visualisation.edit.tile.locked') }}
        </p>
        <label class="flex flex-col gap-1">
          <span class="text-sm font-medium">{{ t('visualisation.edit.tile.name') }}</span>
          <input
            class="input w-full"
            maxlength="256"
            :disabled="locked"
            :value="shownName"
            data-testid="tile-workspace-name"
            @input="name = ($event.target as HTMLInputElement).value"
          />
        </label>
        <DatasourceBuilder
          :registry-id="registryId"
          :initial-value="initial()"
          :locked="locked"
          :parameters="parameters"
          @change="value = $event"
        />
      </div>

      <VisualisationRecord v-if="tab === 'details'" :path="path" />
    </template>
  </section>
</template>
