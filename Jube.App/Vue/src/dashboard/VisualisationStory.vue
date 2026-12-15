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
import { computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { onBeforeRouteUpdate, RouterLink, useRoute, useRouter } from 'vue-router'
import { ArrowLeft } from 'lucide-vue-next'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import StorySpine from '../components/StorySpine.vue'
import { useDirtyScope } from '../composables/useDirtyScope'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import type { Beat } from '../story/model'
import RecordWorkspace from './RecordWorkspace.vue'
import TileWorkspace from './TileWorkspace.vue'
import VisualisationDashboard from './VisualisationDashboard.vue'
import VisualisationDirectory from './VisualisationDirectory.vue'
import { dashboardApi } from './api'
import { cardParameters, initialValues } from './state'
import {
  editQueryKey,
  listedEntries,
  parametersFromQuery,
  parseEdit,
  sameValues,
  serialiseEdit,
  withEdit,
  type EditTarget,
} from './url'

const props = withDefaults(defineProps<{ guid?: string }>(), { guid: '' })

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const queryClient = useQueryClient()
const childDirty = useDirtyScope()
const discard = useDiscardAsk()

const directory = useQuery({
  queryKey: queryKeys.visualisationDirectory(),
  queryFn: () => dashboardApi.directory(),
  retry: false,
})

const registry = useQuery({
  queryKey: computed(() => queryKeys.visualisationRegistry(props.guid)),
  queryFn: async () =>
    (await dashboardApi.registry(props.guid)) ??
    (edit.value?.kind === 'settings'
      ? ((await dashboardApi.all()).find((entry) => entry.guid === props.guid) ?? null)
      : null),
  enabled: computed(() => props.guid !== ''),
  retry: false,
})

const registryId = computed(() => registry.data.value?.id ?? 0)

const definitions = useQuery({
  queryKey: computed(() => queryKeys.visualisationParameters(registryId.value)),
  queryFn: () => dashboardApi.parameters(registryId.value),
  enabled: computed(() => registryId.value > 0),
})

const tiles = useQuery({
  queryKey: computed(() => queryKeys.visualisationTiles(registryId.value)),
  queryFn: () => dashboardApi.tiles(registryId.value),
  enabled: computed(() => registryId.value > 0),
})

const parameters = computed(() => parametersFromQuery(route.query))
const edit = computed(() => parseEdit(route.query[editQueryKey], props.guid !== ''))

const editedTile = computed(() =>
  edit.value?.kind === 'tile'
    ? tiles.data.value?.find((tile) => tile.id === (edit.value as { id: number }).id)
    : undefined,
)
const editedParameter = computed(() =>
  edit.value?.kind === 'parameter'
    ? definitions.data.value?.find(
        (definition) => definition.id === (edit.value as { id: number }).id,
      )
    : undefined,
)

const editBeat = computed<Beat | undefined>(() => {
  const target = edit.value

  if (!target) return undefined

  const id = `edit-${serialiseEdit(target).replace(':', '-')}`

  switch (target.kind) {
    case 'new':
      return { id, title: t('visualisation.directory.setupTitle'), facts: [] }
    case 'settings':
      return {
        id,
        title: t('visualisation.edit.recordTitle'),
        name: registry.data.value?.name ?? undefined,
        facts: [],
      }
    case 'parameter':
      return {
        id,
        title: t('visualisation.edit.paramTitle'),
        name: editedParameter.value?.name ?? undefined,
        facts: [],
      }
    default:
      return {
        id,
        title: t('visualisation.edit.tile.title', {
          name: editedTile.value?.name ?? String(target.id),
        }),
        facts: [],
      }
  }
})

const recordPath = computed(() => {
  const target = edit.value

  if (target?.kind === 'new') return 'adminVisualisations'

  if (target?.kind === 'settings') return `adminVisualisations:${registryId.value}`

  return target?.kind === 'parameter'
    ? `adminVisualisations:${registryId.value},VisualisationRegistryParameter:${target.id}`
    : undefined
})

const recordSubtitle = computed(() => {
  switch (edit.value?.kind) {
    case 'settings':
      return t('visualisation.edit.recordSubtitle')
    case 'parameter':
      return t('visualisation.edit.paramSubtitle')
    default:
      return undefined
  }
})

const recordTestid = computed(() =>
  edit.value?.kind === 'new' ? 'directory-setup' : 'record-workspace',
)

const tileParameters = computed(() =>
  cardParameters(
    definitions.data.value ?? [],
    initialValues(definitions.data.value ?? [], new Date(), parameters.value),
  ),
)

const beats = computed<Beat[]>(() => {
  const listed = directory.data.value ? listedEntries(directory.data.value).length : undefined

  const first: Beat = {
    id: 'directory',
    title: t('visualisation.directory.title'),
    facts:
      listed === undefined ? [] : [{ text: t('visualisation.directory.count', { count: listed }) }],
  }

  if (props.guid === '') return editBeat.value ? [first, editBeat.value] : [first]

  const facts: Beat['facts'] = []

  if (tiles.data.value) {
    facts.push({ text: t('visualisation.story.tiles', { count: tiles.data.value.length }) })
  }

  if (definitions.data.value) {
    facts.push({
      text: t('visualisation.story.parameters', { count: definitions.data.value.length }),
    })
  }

  const dashboard: Beat = {
    id: `dashboard-${props.guid}`,
    title: t('visualisation.story.dashboard'),
    name: registry.data.value?.name ?? undefined,
    facts,
    unsaved: !editBeat.value && childDirty.value,
  }

  return editBeat.value ? [first, dashboard, editBeat.value] : [first, dashboard]
})

function open(guid: string, inactive = false): void {
  void router.push({
    name: 'visualisationView',
    params: { guid },
    query: inactive ? withEdit({}, { kind: 'settings' }) : {},
  })
}

function reopen(index: number): void {
  if (index === 0) {
    void router.push({ name: 'visualisation' })

    return
  }

  if (index === 1 && props.guid !== '') close()
}

function begin(target: EditTarget): void {
  void router.push({
    name: props.guid === '' ? 'visualisation' : 'visualisationView',
    params: props.guid === '' ? {} : { guid: props.guid },
    query: withEdit(route.query, target),
  })
}

function created(guid: string | undefined): void {
  void queryClient.invalidateQueries({ queryKey: ['visualisation'] })

  if (guid === undefined) return close()

  void router.push({ name: 'visualisationView', params: { guid } })
}

function close(): void {
  void router.push({
    name: props.guid === '' ? 'visualisation' : 'visualisationView',
    params: props.guid === '' ? {} : { guid: props.guid },
    query: withEdit(route.query, undefined),
  })
}

function tileSaved(): void {
  void queryClient.invalidateQueries({ queryKey: ['visualisation'] })
  close()
}

function remember(values: Record<string, string>): void {
  if (sameValues(values, parameters.value)) return

  void router.push({
    name: 'visualisationView',
    params: { guid: props.guid },
    query: withEdit(values, edit.value),
  })
}

watch(edit, (now, before) => {
  if (before && !now) void queryClient.invalidateQueries({ queryKey: ['visualisation'] })
})

onBeforeRouteUpdate(async (to, from) => {
  if (!childDirty.value || to.query[editQueryKey] === from.query[editQueryKey]) return true

  return discard(undefined, to)
})
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ index }">
      <div v-if="!edit" key="base" class="min-w-0">
        <VisualisationDirectory v-if="guid === ''" key="directory" @edit="begin" @open="open" />
        <VisualisationDashboard
          v-else
          key="dashboard"
          :guid="guid"
          :parameters="parameters"
          :show-title="false"
          auto-run
          editable
          @edit="begin"
          @run="remember"
        />
      </div>
      <template v-if="edit">
        <TileWorkspace
          v-if="edit.kind === 'tile' && registryId > 0"
          :key="`tile-${editBeat?.id}`"
          :tile-id="edit.id"
          :registry-id="registryId"
          :parameters="tileParameters"
          @saved="tileSaved"
        />
        <RecordWorkspace
          v-else-if="recordPath !== undefined && (edit.kind === 'new' || registryId > 0)"
          :key="`record-${editBeat?.id}`"
          :path="recordPath"
          :subtitle="recordSubtitle"
          :testid="recordTestid"
          :start-new="edit.kind === 'new'"
          @close="close"
          @created="created"
        />
      </template>
      <RouterLink
        v-if="index > 0 && registry.isError.value"
        key="back"
        :to="{ name: 'visualisation' }"
        class="btn btn-sm w-fit"
        data-testid="visualisation-back"
      >
        <ArrowLeft aria-hidden="true" class="size-4 rtl:rotate-180" />
        {{ t('visualisation.directory.back') }}
      </RouterLink>
    </template>
  </StorySpine>
</template>
