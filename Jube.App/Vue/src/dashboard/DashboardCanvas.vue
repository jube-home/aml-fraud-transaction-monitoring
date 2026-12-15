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
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQueryClient } from '@tanstack/vue-query'
import { useJoobyWidgetStore } from '../askjooby/widgetState'
import {
  Copy,
  GripVertical,
  Maximize2,
  Pencil,
  Plus,
  Redo2,
  Settings2,
  Sparkles,
  Trash2,
  Undo2,
} from 'lucide-vue-next'
import { ApiError } from '../api/useApi'
import { queryKeys } from '../api/queryKeys'
import type { CardParameter } from '../datasource/types'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useJoobyPageContext } from '../composables/useJoobyPageContext'
import DashboardTile from './DashboardTile.vue'
import { useAskAvailable } from './useAskAvailable'
import { dashboardApi } from './api'
import {
  addPlacement,
  applyPlacements,
  cellFromOffset,
  layoutRequest,
  move,
  placements,
  resize,
  rowCount,
} from './layout'
import { copyOfTile, nextPriority, starterTile, uniqueName } from './newTile'
import { gridStyle } from './state'
import type { EditTarget } from './url'
import type { Placement, TileDefinition, ViewMode, VisualisationRegistry } from './types'

const spareRows = 2

const props = defineProps<{
  registry: VisualisationRegistry
  tiles: TileDefinition[]
  parameters: CardParameter[]
  generation: number
  contextId?: number
  view?: ViewMode
}>()

const emit = defineEmits<{
  done: []
  edit: [target: EditTarget]
  'update:view': [value: ViewMode]
}>()

const { t } = useI18n()
const queryClient = useQueryClient()
const widget = useJoobyWidgetStore()

const views = computed(() => [
  { id: 'edit' as const, label: t('visualisation.edit.view.edit') },
  { id: 'desktop' as const, label: t('visualisation.edit.view.desktop') },
  { id: 'tablet' as const, label: t('visualisation.edit.view.tablet') },
  { id: 'phone' as const, label: t('visualisation.edit.view.phone') },
])

const columns = computed(() => Math.max(props.registry.columns, 1))
const rowHeight = computed(() => Math.max(props.registry.rowHeight, 80))

const base = ref<TileDefinition[]>(props.tiles.map((tile) => ({ ...tile })))
const current = ref<Placement[]>(placements(base.value, columns.value))
const bumps = ref<Record<number, number>>({})
const canvas = ref<HTMLElement | undefined>()
const dragging = ref<number | undefined>()
const status = ref<'idle' | 'saving' | 'saved' | 'conflict' | 'failed'>('idle')
const removing = ref<number | undefined>()
const removeFailed = ref(false)
const dirty = ref(false)
const busy = ref(false)
const creation = ref<'idle' | 'failed'>('idle')
const announcement = ref('')
const past = ref<Placement[][]>([])
const future = ref<Placement[][]>([])
const structural = ref(false)
const askAvailable = useAskAvailable()

useDirtyGuard(dirty, () => t('crud.leave'))

useJoobyPageContext(() => ({
  pageName: 'VisualisationDashboardEditor',
  state: `Editing the dashboard "${props.registry.name ?? ''}" (Visualisation Registry id ${props.registry.id}). Tiles, as Datasource id and name: ${
    base.value.map((tile) => `${tile.id} ${tile.name ?? ''}`).join('; ') || 'none yet'
  }.`,
  record: { visualisationRegistryId: props.registry.id },
}))

watch(
  () => props.tiles,
  (fresh) => {
    if (dirty.value || busy.value) {
      base.value = base.value.map((tile) => {
        const saved = fresh.find((candidate) => candidate.id === tile.id)

        return saved
          ? { ...tile, name: saved.name, version: saved.version, command: saved.command }
          : tile
      })

      return
    }

    base.value = fresh.map((tile) => ({ ...tile }))
    current.value = placements(base.value, columns.value)
  },
)

const stamped = computed(() => applyPlacements(base.value, current.value))
const rows = computed(() => rowCount(current.value) + spareRows)

const canvasStyle = computed(() => ({
  ...gridStyle(props.registry),
  gridTemplateRows: `repeat(${rows.value}, ${rowHeight.value}px)`,
  '--dash-row-pitch': `${rowHeight.value + 12}px`,
  '--dash-column-count': String(columns.value),
}))

function placementOf(id: number): Placement {
  return current.value.find((placement) => placement.id === id)!
}

function tileOf(id: number): TileDefinition {
  return stamped.value.find((tile) => tile.id === id)!
}

function areaStyle(placement: Placement): Record<string, string> {
  return {
    gridColumn: `${placement.col} / span ${placement.colSpan}`,
    gridRow: `${placement.row} / span ${placement.rowSpan}`,
  }
}

function describe(id: number): string {
  const placement = placementOf(id)

  return t('visualisation.edit.position', {
    name: tileOf(id).name ?? '',
    column: placement.col,
    row: placement.row,
    columns: placement.colSpan,
    rows: placement.rowSpan,
  })
}

function forget(): void {
  past.value = []
  future.value = []
}

function travel(target: Placement[]): void {
  const resized = target.filter((placement) => {
    const was = current.value.find((entry) => entry.id === placement.id)

    return (
      was !== undefined && (was.colSpan !== placement.colSpan || was.rowSpan !== placement.rowSpan)
    )
  })

  for (const placement of resized)
    bumps.value = { ...bumps.value, [placement.id]: (bumps.value[placement.id] ?? 0) + 1 }

  current.value = target
  status.value = 'idle'
  dirty.value = past.value.length > 0 || structural.value
}

function undo(): void {
  const target = past.value.at(-1)

  if (!target) return

  future.value = [...future.value, current.value]
  past.value = past.value.slice(0, -1)
  travel(target)
  announcement.value = t('visualisation.edit.undone')
}

function redo(): void {
  const target = future.value.at(-1)

  if (!target) return

  past.value = [...past.value, current.value]
  future.value = future.value.slice(0, -1)
  travel(target)
  announcement.value = t('visualisation.edit.redone')
}

function shortcut(event: KeyboardEvent): void {
  if (!(event.ctrlKey || event.metaKey) || event.altKey) return

  const target = event.target as HTMLElement

  if (target.closest('input, textarea, select, [contenteditable]')) return

  const lower = event.key.toLowerCase()

  if (lower === 'z' && !event.shiftKey) undo()
  else if (lower === 'y' || (lower === 'z' && event.shiftKey)) redo()
  else return

  event.preventDefault()
}

function change(next: Placement[], id: number, resized: boolean): void {
  past.value = [...past.value, current.value]
  future.value = []
  current.value = next
  status.value = 'idle'
  dirty.value = true

  if (resized) bumps.value = { ...bumps.value, [id]: (bumps.value[id] ?? 0) + 1 }

  announcement.value = describe(id)
}

function pitch(): { x: number; y: number } {
  const element = canvas.value

  if (!element) return { x: 0, y: 0 }

  const style = getComputedStyle(element)
  const gap = Number.parseFloat(style.columnGap) || 0
  const track = Number.parseFloat(style.gridTemplateColumns.split(' ')[0] ?? '') || 0

  return { x: track + gap, y: rowHeight.value + (Number.parseFloat(style.rowGap) || 0) }
}

let stop: (() => void) | undefined

function begin(event: PointerEvent, id: number, mode: 'move' | 'resize'): void {
  const placement = placementOf(id)

  if (placement.fixed || event.button !== 0) return

  event.preventDefault()

  const origin = { x: event.clientX, y: event.clientY }
  const snapshot = current.value.map((entry) => ({ ...entry }))
  const size = pitch()
  let moved = false

  dragging.value = id

  const onMove = (next: PointerEvent): void => {
    const cells = cellFromOffset(next.clientX - origin.x, next.clientY - origin.y, size.x, size.y)

    if (cells.columns === 0 && cells.rows === 0 && !moved) return

    moved = true
    current.value =
      mode === 'move'
        ? move(
            snapshot,
            id,
            placement.col + cells.columns,
            placement.row + cells.rows,
            columns.value,
          )
        : resize(
            snapshot,
            id,
            placement.colSpan + cells.columns,
            placement.rowSpan + cells.rows,
            columns.value,
          )
  }

  const onUp = (): void => {
    stop?.()

    if (!moved) return

    const result = current.value

    current.value = snapshot
    change(result, id, mode === 'resize')
  }

  stop = (): void => {
    window.removeEventListener('pointermove', onMove)
    window.removeEventListener('pointerup', onUp)
    window.removeEventListener('pointercancel', onUp)
    dragging.value = undefined
    stop = undefined
  }

  window.addEventListener('pointermove', onMove)
  window.addEventListener('pointerup', onUp)
  window.addEventListener('pointercancel', onUp)
}

function key(event: KeyboardEvent, id: number): void {
  if (event.target !== event.currentTarget) return

  const delta: Record<string, [number, number]> = {
    ArrowLeft: [-1, 0],
    ArrowRight: [1, 0],
    ArrowUp: [0, -1],
    ArrowDown: [0, 1],
  }
  const step = delta[event.key]

  if (!step) return

  event.preventDefault()

  const placement = placementOf(id)

  if (placement.fixed) {
    announcement.value = t('visualisation.edit.locked', { name: tileOf(id).name ?? '' })

    return
  }

  if (event.shiftKey) {
    change(
      resize(
        current.value,
        id,
        placement.colSpan + step[0],
        placement.rowSpan + step[1],
        columns.value,
      ),
      id,
      true,
    )
  } else {
    change(
      move(current.value, id, placement.col + step[0], placement.row + step[1], columns.value),
      id,
      false,
    )
  }
}

function discard(): void {
  forget()
  structural.value = false
  current.value = placements(base.value, columns.value)
  bumps.value = {}
  status.value = 'idle'
  dirty.value = false
}

async function save(): Promise<void> {
  status.value = 'saving'

  try {
    const next = stamped.value
    const result = await dashboardApi.saveLayout(layoutRequest(props.registry.id, next))
    const versions = new Map(result.tiles.map((tile) => [tile.id, tile.version]))

    forget()
    structural.value = false
    base.value = next.map((tile) => ({ ...tile, version: versions.get(tile.id) ?? tile.version }))
    current.value = placements(base.value, columns.value)
    status.value = 'saved'
    dirty.value = false
    await queryClient.invalidateQueries({
      queryKey: queryKeys.visualisationTiles(props.registry.id),
    })
  } catch (error) {
    status.value = error instanceof ApiError && error.kind === 'conflict' ? 'conflict' : 'failed'
  }
}

async function reload(): Promise<void> {
  const fresh = await queryClient.fetchQuery({
    queryKey: queryKeys.visualisationTiles(props.registry.id),
    queryFn: () => dashboardApi.tiles(props.registry.id),
    staleTime: 0,
  })

  base.value = fresh.map((tile) => ({ ...tile }))
  discard()
}

async function remove(id: number): Promise<void> {
  if (removing.value !== id) {
    removing.value = id
    removeFailed.value = false

    return
  }

  try {
    await dashboardApi.deleteTile(id)
    forget()
    base.value = base.value.filter((tile) => tile.id !== id)
    current.value = current.value.filter((placement) => placement.id !== id)
    removing.value = undefined
    await queryClient.invalidateQueries({
      queryKey: queryKeys.visualisationTiles(props.registry.id),
    })
  } catch {
    removeFailed.value = true
  }
}

async function register(prepare: () => Promise<Record<string, unknown>>): Promise<void> {
  busy.value = true
  creation.value = 'idle'

  try {
    const created = await dashboardApi.createTile(await prepare())

    const tile: TileDefinition = {
      id: created.id,
      name: created.name,
      columnSpan: created.columnSpan,
      rowSpan: created.rowSpan,
      priority: created.priority,
      version: created.version,
      locked: false,
    }

    forget()
    structural.value = true
    base.value = [...base.value, tile]
    current.value = addPlacement(
      current.value,
      tile.id,
      tile.columnSpan,
      tile.rowSpan,
      columns.value,
    )
    dirty.value = true
    status.value = 'idle'
    announcement.value = describe(tile.id)
    await queryClient.invalidateQueries({
      queryKey: queryKeys.visualisationTiles(props.registry.id),
    })
  } catch {
    creation.value = 'failed'
  } finally {
    busy.value = false
  }
}

function addTile(): Promise<void> {
  return register(async () =>
    starterTile(
      props.registry.id,
      uniqueName(t('visualisation.edit.newTile'), base.value),
      t('visualisation.edit.starter'),
      nextPriority(base.value),
    ),
  )
}

function duplicate(id: number): Promise<void> {
  return register(async () => {
    const source = await dashboardApi.readTile(id)

    return copyOfTile(
      source,
      uniqueName(t('visualisation.edit.copyOf', { name: String(source.name ?? '') }), base.value),
      nextPriority(base.value),
    )
  })
}

onBeforeUnmount(() => stop?.())

defineExpose({ save, discard })
</script>

<template>
  <div class="flex flex-col gap-3" data-testid="dashboard-canvas">
    <div class="flex flex-col gap-3" data-testid="dashboard-canvas-body">
      <div class="flex flex-wrap items-center gap-2" data-testid="dashboard-canvas-bar">
        <button
          type="button"
          class="btn btn-sm"
          :disabled="busy || status === 'saving'"
          data-testid="dashboard-canvas-add"
          @click="addTile"
        >
          <Plus class="size-4" aria-hidden="true" />
          {{ t('visualisation.edit.add') }}
        </button>
        <button
          v-if="askAvailable"
          type="button"
          class="btn btn-sm"
          :aria-expanded="widget.open"
          data-testid="dashboard-canvas-ask"
          @click="widget.toggle()"
        >
          <Sparkles class="size-4" aria-hidden="true" />
          {{ t('visualisation.edit.ask') }}
        </button>
        <button
          type="button"
          class="btn btn-sm"
          data-testid="dashboard-canvas-settings"
          @click="emit('edit', { kind: 'settings' })"
        >
          <Settings2 class="size-4" aria-hidden="true" />
          {{ t('visualisation.edit.settings') }}
        </button>
        <div class="join">
          <button
            type="button"
            class="btn btn-ghost btn-sm btn-square join-item"
            :disabled="past.length === 0 || status === 'saving'"
            :aria-label="t('visualisation.edit.undo')"
            :title="t('visualisation.edit.undo')"
            data-testid="dashboard-canvas-undo"
            @click="undo"
          >
            <Undo2 class="size-4 rtl:-scale-x-100" aria-hidden="true" />
          </button>
          <button
            type="button"
            class="btn btn-ghost btn-sm btn-square join-item"
            :disabled="future.length === 0 || status === 'saving'"
            :aria-label="t('visualisation.edit.redo')"
            :title="t('visualisation.edit.redo')"
            data-testid="dashboard-canvas-redo"
            @click="redo"
          >
            <Redo2 class="size-4 rtl:-scale-x-100" aria-hidden="true" />
          </button>
        </div>
        <div
          class="join"
          role="group"
          :aria-label="t('visualisation.edit.view.label')"
          data-testid="dashboard-view"
        >
          <button
            v-for="option in views"
            :key="option.id"
            type="button"
            :class="['btn btn-sm join-item', (view ?? 'edit') === option.id ? 'btn-active' : '']"
            :aria-pressed="(view ?? 'edit') === option.id"
            :data-testid="`dashboard-view-${option.id}`"
            @click="emit('update:view', option.id)"
          >
            {{ option.label }}
          </button>
        </div>
        <span class="flex-1"></span>
        <button
          type="button"
          class="btn btn-sm"
          :disabled="!dirty || status === 'saving'"
          data-testid="dashboard-canvas-discard"
          @click="discard"
        >
          {{ t('visualisation.edit.discard') }}
        </button>
        <button
          type="button"
          class="btn btn-sm"
          :disabled="dirty || status === 'saving'"
          data-testid="dashboard-canvas-done"
          @click="emit('done')"
        >
          {{ t('visualisation.edit.done') }}
        </button>
        <button
          type="button"
          class="btn btn-sm"
          :class="dirty ? 'btn-primary' : ''"
          :disabled="!dirty || status === 'saving'"
          data-testid="dashboard-canvas-save"
          @click="save"
        >
          <span v-if="status === 'saving'" class="loading loading-spinner loading-xs"></span>
          {{ status === 'saving' ? t('visualisation.edit.saving') : t('visualisation.edit.save') }}
        </button>
      </div>

      <p
        v-if="status === 'saved'"
        role="status"
        class="alert alert-success text-sm"
        data-testid="dashboard-canvas-saved"
      >
        {{ t('visualisation.edit.saved') }}
      </p>
      <div
        v-else-if="status === 'conflict'"
        role="alert"
        class="alert alert-warning text-sm"
        data-testid="dashboard-canvas-conflict"
      >
        <span>{{ t('visualisation.edit.conflict') }}</span>
        <button type="button" class="btn btn-sm" @click="reload">
          {{ t('visualisation.edit.reload') }}
        </button>
      </div>
      <p
        v-else-if="status === 'failed'"
        role="alert"
        class="alert alert-error text-sm"
        data-testid="dashboard-canvas-failed"
      >
        {{ t('visualisation.edit.failed') }}
      </p>
      <p
        v-if="creation === 'failed'"
        role="alert"
        class="alert alert-error text-sm"
        data-testid="dashboard-canvas-create-failed"
      >
        {{ t('visualisation.edit.createFailed') }}
      </p>
      <p
        v-if="removeFailed"
        role="alert"
        class="alert alert-error text-sm"
        data-testid="dashboard-canvas-remove-failed"
      >
        {{ t('visualisation.edit.removeFailed') }}
      </p>

      <p class="sr-only" role="status" aria-live="polite" data-testid="dashboard-canvas-announce">
        {{ announcement }}
      </p>

      <div v-show="(view ?? 'edit') === 'edit'" class="flex flex-col gap-3">
        <div class="overflow-x-auto" @keydown="shortcut">
          <div
            ref="canvas"
            class="relative grid grid-cols-(--dash-columns) bg-[radial-gradient(circle,color-mix(in_oklab,currentColor_22%,transparent)_1px,transparent_1.5px)] bg-size-[calc((100%_+_0.75rem)_/_var(--dash-column-count))_var(--dash-row-pitch)] bg-position-[-0.375rem_-0.375rem] min-h-48 min-w-0 gap-3 rounded-box border border-dashed border-base-300 p-0"
            :style="canvasStyle"
            role="group"
            :aria-label="t('visualisation.edit.canvas')"
            data-testid="dashboard-canvas-grid"
          >
            <p
              v-if="base.length === 0"
              class="pointer-events-none absolute inset-0 z-10 grid place-items-center p-6 text-center text-sm text-base-content/70"
              data-testid="dashboard-canvas-blank"
            >
              {{ t('visualisation.edit.blank') }}
            </p>
            <div
              v-for="placement in current"
              :key="placement.id"
              :style="areaStyle(placement)"
              tabindex="0"
              role="group"
              :aria-label="describe(placement.id)"
              :class="[
                'group/tile relative min-h-0 min-w-0 overflow-hidden rounded-box border border-base-300 bg-base-100 outline-offset-2 focus-visible:outline-2 focus-visible:outline-primary',
                dragging === placement.id ? 'z-10 ring-2 ring-primary' : '',
                placement.fixed ? 'opacity-70' : '',
              ]"
              :data-testid="`canvas-tile-${placement.id}`"
              @keydown="key($event, placement.id)"
            >
              <DashboardTile
                class="h-full"
                :registry="registry"
                :tile="tileOf(placement.id)"
                :parameters="parameters"
                :generation="generation + (bumps[placement.id] ?? 0)"
                :context-id="contextId"
              />

              <div
                :class="[
                  'pointer-events-none absolute end-1 top-1 flex items-center gap-0.5 rounded-field border border-base-300 bg-base-100 p-0.5 shadow-sm group-focus-within/tile:opacity-100 group-hover/tile:opacity-100 pointer-coarse:opacity-100',
                  dragging === placement.id ? 'opacity-100' : 'opacity-0',
                ]"
              >
                <button
                  type="button"
                  class="btn btn-ghost btn-sm btn-square pointer-events-auto cursor-grab touch-none active:cursor-grabbing"
                  :disabled="placement.fixed"
                  :aria-label="
                    t('visualisation.edit.move', { name: tileOf(placement.id).name ?? '' })
                  "
                  :title="t('visualisation.edit.move', { name: tileOf(placement.id).name ?? '' })"
                  :data-testid="`canvas-move-${placement.id}`"
                  @pointerdown="begin($event, placement.id, 'move')"
                >
                  <GripVertical class="size-4" aria-hidden="true" />
                </button>
                <button
                  type="button"
                  class="btn btn-ghost btn-sm btn-square pointer-events-auto"
                  :aria-label="
                    t('visualisation.edit.editTile', { name: tileOf(placement.id).name ?? '' })
                  "
                  :title="
                    t('visualisation.edit.editTile', { name: tileOf(placement.id).name ?? '' })
                  "
                  :data-testid="`canvas-edit-${placement.id}`"
                  @click="emit('edit', { kind: 'tile', id: placement.id })"
                >
                  <Pencil class="size-4" aria-hidden="true" />
                </button>
                <button
                  type="button"
                  class="btn btn-ghost btn-sm btn-square pointer-events-auto"
                  :disabled="busy"
                  :aria-label="
                    t('visualisation.edit.duplicate', { name: tileOf(placement.id).name ?? '' })
                  "
                  :title="
                    t('visualisation.edit.duplicate', { name: tileOf(placement.id).name ?? '' })
                  "
                  :data-testid="`canvas-duplicate-${placement.id}`"
                  @click="duplicate(placement.id)"
                >
                  <Copy class="size-4" aria-hidden="true" />
                </button>
                <button
                  type="button"
                  :class="[
                    'btn btn-sm pointer-events-auto',
                    removing === placement.id ? 'btn-error' : 'btn-ghost btn-square',
                  ]"
                  :disabled="placement.fixed"
                  :aria-label="
                    removing === placement.id
                      ? t('visualisation.edit.confirmRemove', {
                          name: tileOf(placement.id).name ?? '',
                        })
                      : t('visualisation.edit.remove', { name: tileOf(placement.id).name ?? '' })
                  "
                  :data-testid="`canvas-remove-${placement.id}`"
                  @click="remove(placement.id)"
                  @blur="removing = undefined"
                >
                  <Trash2 class="size-4" aria-hidden="true" />
                  <span v-if="removing === placement.id">{{
                    t('visualisation.edit.confirm')
                  }}</span>
                </button>
              </div>

              <span
                :class="[
                  'badge badge-sm badge-soft pointer-events-none absolute start-1 bottom-1 font-mono group-focus-within/tile:opacity-100 group-hover/tile:opacity-100 pointer-coarse:opacity-100',
                  dragging === placement.id ? 'opacity-100' : 'opacity-0',
                ]"
              >
                <bdi dir="ltr">{{
                  t('visualisation.edit.size', {
                    columns: placement.colSpan,
                    rows: placement.rowSpan,
                  })
                }}</bdi>
              </span>

              <button
                type="button"
                :class="[
                  'btn btn-ghost btn-xs pointer-events-auto absolute end-0 bottom-0 size-6 cursor-nwse-resize touch-none p-0 group-focus-within/tile:opacity-100 group-hover/tile:opacity-100 pointer-coarse:opacity-100',
                  dragging === placement.id ? 'opacity-100' : 'opacity-0',
                ]"
                :disabled="placement.fixed"
                :aria-label="
                  t('visualisation.edit.resize', { name: tileOf(placement.id).name ?? '' })
                "
                :data-testid="`canvas-resize-${placement.id}`"
                @pointerdown="begin($event, placement.id, 'resize')"
              >
                <Maximize2 class="size-3.5 rtl:-scale-x-100" aria-hidden="true" />
              </button>
            </div>
          </div>
        </div>
        <p class="text-xs text-base-content/70">{{ t('visualisation.edit.hint') }}</p>
      </div>
    </div>
  </div>
</template>
