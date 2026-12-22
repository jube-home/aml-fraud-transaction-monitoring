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
import { computed, ref, toRef, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { LayoutDashboard, Maximize, Printer } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import { ApiError } from '../api/useApi'
import { queryKeys } from '../api/queryKeys'
import BeatActions from '../components/BeatActions.vue'
import DashboardCanvas from './DashboardCanvas.vue'
import DashboardGrid from './DashboardGrid.vue'
import VisualisationParameters from './VisualisationParameters.vue'
import { dashboardApi } from './api'
import { auditParameters } from './parameters'
import { useBeatContext } from '../story/beatContext'
import { cardParameters, initialValues, missingRequired, orderedTiles } from './state'
import { namedValues, sameValues, type EditTarget } from './url'
import type { CardParameter } from '../datasource/types'
import type { ParameterValues, ViewMode } from './types'

const props = withDefaults(
  defineProps<{
    guid: string
    showParameters?: boolean
    showTitle?: boolean
    parameters?: Record<string, string>
    contextId?: number
    autoRun?: boolean
    editable?: boolean
  }>(),
  {
    showParameters: true,
    showTitle: true,
    parameters: () => ({}),
    autoRun: false,
    editable: false,
  },
)

const emit = defineEmits<{ run: [values: Record<string, string>]; edit: [target: EditTarget] }>()

const { t } = useI18n()

const registryQuery = useQuery({
  queryKey: computed(() => queryKeys.visualisationRegistry(props.guid)),
  queryFn: () => dashboardApi.registry(props.guid),
  retry: false,
})

const registry = computed(() => registryQuery.data.value)
const registryId = computed(() => registry.value?.id ?? 0)

const definitionsQuery = useQuery({
  queryKey: computed(() => queryKeys.visualisationParameters(registryId.value)),
  queryFn: () => dashboardApi.parameters(registryId.value),
  enabled: computed(() => registryId.value > 0),
})

const tilesQuery = useQuery({
  queryKey: computed(() => queryKeys.visualisationTiles(registryId.value)),
  queryFn: () => dashboardApi.tiles(registryId.value),
  enabled: computed(() => registryId.value > 0),
})

const definitions = computed(() => definitionsQuery.data.value ?? [])
const tiles = computed(() => orderedTiles(tilesQuery.data.value ?? []))

const me = useQuery(meQueryOptions)
const frame = useTemplateRef<HTMLElement>('frame')

function present(): void {
  void frame.value?.requestFullscreen?.()
}

function print(): void {
  window.print()
}

const arrange = useBeatContext<{ editing: boolean; view: ViewMode }>('arrange', () => ({
  editing: false,
  view: 'edit',
}))
const editing = toRef(arrange, 'editing')
const view = toRef(arrange, 'view')
const viewWidths = { edit: '100%', desktop: '100%', tablet: '48rem', phone: '24rem' } as const
const editingParameters = computed(
  () => applied.value ?? cardParameters(definitions.value, values.value),
)

function startEditing(): void {
  editing.value = true
}

function finishEditing(): void {
  editing.value = false
  view.value = 'edit'
}

const canEdit = computed(
  () => props.editable && hasPermission(me.data.value, 33) && registry.value?.locked !== true,
)
const parametersEditable = computed(
  () => editing.value && hasPermission(me.data.value, 32) && registry.value?.locked !== true,
)
const audit = computed(() => auditParameters(definitions.value, tiles.value))
const hasActions = computed(() => !editing.value && (props.showParameters || canEdit.value))

const values = ref<ParameterValues>({})
const applied = ref<CardParameter[] | undefined>()
const missing = ref<number[]>([])
const generation = ref(0)

const ready = computed(() => !!registry.value && definitionsQuery.isSuccess.value)

const missingRegistry = computed(
  () =>
    (registryQuery.error.value instanceof ApiError &&
      registryQuery.error.value.kind === 'notFound') ||
    (registryQuery.isSuccess.value && !registry.value),
)
const forbidden = computed(
  () =>
    registryQuery.error.value instanceof ApiError && registryQuery.error.value.kind === 'forbidden',
)

function run(announce = true): void {
  const gaps = props.showParameters ? missingRequired(definitions.value, values.value) : []

  missing.value = gaps

  if (gaps.length > 0) return

  const next = cardParameters(definitions.value, values.value)

  if (applied.value && JSON.stringify(applied.value) === JSON.stringify(next)) {
    generation.value += 1
  } else {
    applied.value = next
  }

  if (announce) emit('run', namedValues(definitions.value, values.value))
}

function submit(): void {
  run(true)
}

watch(
  () => definitionsQuery.data.value,
  (loaded) => {
    if (!loaded) return

    values.value = initialValues(loaded, new Date(), props.parameters)

    if (
      loaded.length === 0 ||
      props.autoRun ||
      !props.showParameters ||
      Object.keys(props.parameters).length > 0
    ) {
      run(false)
    }
  },
  { immediate: true },
)

watch(
  () => JSON.stringify(props.parameters),
  () => {
    const loaded = definitionsQuery.data.value

    if (!loaded) return

    const next = initialValues(loaded, new Date(), props.parameters)

    if (Object.keys(props.parameters).length === 0) {
      if (loaded.length === 0 || !props.showParameters) return

      values.value = next
      applied.value = undefined
      missing.value = []

      if (
        props.autoRun &&
        JSON.stringify(cardParameters(loaded, values.value)) !== JSON.stringify(applied.value)
      )
        run(false)

      return
    }

    if (applied.value && sameValues(next, values.value)) return

    values.value = next
    run(false)
  },
)

function change(id: number, value: string): void {
  values.value = { ...values.value, [id]: value }
}

defineExpose({ run: submit })
</script>

<template>
  <div
    ref="frame"
    class="flex flex-col gap-4 fullscreen:overflow-auto fullscreen:bg-base-200 fullscreen:p-4"
    data-testid="visualisation-dashboard"
  >
    <div
      v-if="registryQuery.isPending.value"
      key="loading"
      class="skeleton h-40 w-full"
      data-testid="dashboard-loading"
    ></div>

    <p
      v-else-if="missingRegistry || forbidden"
      key="unavailable"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="dashboard-unavailable"
    >
      {{ forbidden ? t('visualisation.forbidden') : t('visualisation.notFound') }}
    </p>

    <p
      v-else-if="registryQuery.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="dashboard-failed"
    >
      {{ t('visualisation.loadFailed') }}
    </p>

    <template v-else-if="registry && ready">
      <div
        v-if="showTitle || hasActions"
        class="flex flex-wrap items-center gap-2 empty:hidden print:hidden"
      >
        <h2
          v-if="showTitle"
          key="title"
          class="min-w-0 flex-1 text-lg heading-title"
          data-testid="dashboard-title"
        >
          {{ registry.name }}
        </h2>
        <BeatActions v-if="hasActions" key="actions">
          <button
            v-if="showParameters && !editing"
            type="button"
            class="btn btn-sm btn-ghost"
            data-testid="dashboard-present"
            @click="present"
          >
            <Maximize class="size-4" aria-hidden="true" />
            {{ t('visualisation.present') }}
          </button>
          <button
            v-if="showParameters && !editing"
            type="button"
            class="btn btn-sm btn-ghost"
            data-testid="dashboard-print"
            @click="print"
          >
            <Printer class="size-4" aria-hidden="true" />
            {{ t('visualisation.print') }}
          </button>
          <button
            v-if="canEdit && !editing"
            type="button"
            class="btn btn-sm"
            data-testid="dashboard-edit"
            @click="startEditing"
          >
            <LayoutDashboard class="size-4" aria-hidden="true" />
            {{ t('visualisation.edit.start') }}
          </button>
        </BeatActions>
      </div>

      <VisualisationParameters
        v-if="showParameters && (definitions.length > 0 || parametersEditable)"
        :definitions="definitions"
        :values="values"
        :missing="missing"
        :editable="parametersEditable"
        :audit="audit"
        :registry-id="registry.id"
        :tiles="tiles"
        @change="change"
        @run="submit"
        @details="emit('edit', { kind: 'parameter', id: $event })"
      />

      <p
        v-if="tilesQuery.isSuccess.value && tiles.length === 0 && !editing"
        key="empty"
        class="text-sm text-secondary"
        data-testid="dashboard-empty"
      >
        {{ t('visualisation.empty') }}
      </p>

      <template v-else-if="editing">
        <DashboardCanvas
          key="canvas"
          v-model:view="view"
          :registry="registry"
          :tiles="tiles"
          :parameters="editingParameters"
          :generation="generation"
          :context-id="contextId"
          @done="finishEditing"
          @edit="emit('edit', $event)"
        />

        <div
          v-if="view !== 'edit'"
          class="mx-auto w-full"
          :style="{ maxWidth: viewWidths[view] }"
          data-testid="dashboard-view-frame"
        >
          <p class="text-secondary mb-2 text-xs">{{ t('visualisation.edit.view.saved') }}</p>
          <DashboardGrid
            :registry="registry"
            :tiles="tiles"
            :parameters="editingParameters"
            :generation="generation"
            :context-id="contextId"
          />
        </div>
      </template>

      <DashboardGrid
        v-else-if="applied"
        key="tiles"
        :registry="registry"
        :tiles="tiles"
        :parameters="applied"
        :generation="generation"
        :context-id="contextId"
      />

      <div
        v-else-if="tilesQuery.isFetching.value"
        key="filling"
        class="skeleton h-32 w-full"
        data-testid="dashboard-filling"
      ></div>

      <p v-else key="waiting" class="text-sm text-secondary" data-testid="dashboard-waiting">
        {{ t('visualisation.waiting') }}
      </p>
    </template>
  </div>
</template>
