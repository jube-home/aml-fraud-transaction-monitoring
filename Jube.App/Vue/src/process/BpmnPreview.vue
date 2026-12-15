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
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import DiagramZoom from '../components/DiagramZoom.vue'
import { attachZoom, type ZoomHandle, type ZoomScrollLike } from './bpmnZoom'
import {
  explain,
  inputFromElement,
  isExplainable,
  type DiagramElement,
  type ElementDetail,
  type Explanation,
} from './diagramExplain'
import { renderMessage, stateLine } from './diagramText'
import ElementDetailsPanel from './ElementDetailsPanel.vue'

const props = defineProps<{
  xml: string
  markers?: { completed: string[]; active: string[]; incident: string[] }
  details?: Record<string, ElementDetail>
  partial?: boolean
  quiet?: boolean
}>()

const { t, locale } = useI18n()
const container = ref<HTMLElement | null>(null)
const failed = ref(false)
const loading = ref(true)

interface HoverEvent {
  element: DiagramElement & { id: string }
  gfx?: { getBoundingClientRect?: () => DOMRect }
}

interface Registry {
  filter: (
    test: (element: DiagramElement & { id: string }) => boolean,
  ) => (DiagramElement & { id: string })[]
  get: (id: string) => (DiagramElement & { id: string }) | undefined
}

interface Viewer {
  importXML: (xml: string) => Promise<unknown>
  get: (name: string) => {
    zoom: (value: string) => void
    addMarker: (id: string, marker: string) => void
    removeMarker: (id: string, marker: string) => void
    on: (event: string, callback: (event: HoverEvent) => void) => void
  } & Registry
  destroy: () => void
}

interface Described {
  id: string
  title: string
  explanation: Explanation
}

const wrapper = ref<HTMLElement | null>(null)
const pinned = ref<Described | null>(null)
const hovered = ref<Described | null>(null)
const tooltipAt = ref({ left: 0, top: 0 })
const choices = ref<Described[]>([])

const pendingDetail: ElementDetail = { state: 'pending' }

function detailFor(id: string): ElementDetail | undefined {
  if (props.details === undefined) return undefined

  return props.details[id] ?? (props.partial ? undefined : pendingDetail)
}

const pinnedDetail = computed(() =>
  pinned.value === null ? undefined : detailFor(pinned.value.id),
)

const tooltipText = computed(() => {
  if (hovered.value === null) return ''

  const detail = detailFor(hovered.value.id)
  const parts = [hovered.value.title, renderMessage(t, hovered.value.explanation.kind)]

  if (detail) parts.push(stateLine(t, detail, locale.value, true))

  return parts.join(' - ')
})

function describe(element: DiagramElement & { id: string }): Described | null {
  const type = element.businessObject?.$type ?? ''

  if (!isExplainable(type)) return null

  const input = inputFromElement(element)

  return {
    id: element.id,
    title: input.name?.trim() ? input.name.trim() : element.id,
    explanation: explain(input, locale.value),
  }
}

function listen(target: Viewer): void {
  const bus = target.get('eventBus')

  bus.on('element.hover', (event) => {
    const described = describe(event.element)

    hovered.value = described

    const box = event.gfx?.getBoundingClientRect?.()
    const frame = wrapper.value?.getBoundingClientRect()

    if (described && box && frame) {
      tooltipAt.value = {
        left: Math.max(0, box.left - frame.left),
        top: box.bottom - frame.top + 4,
      }
    }
  })

  bus.on('element.out', () => {
    hovered.value = null
  })

  bus.on('element.click', (event) => {
    pinned.value = describe(event.element)
  })
}

function collect(target: Viewer): void {
  choices.value = target
    .get('elementRegistry')
    .filter((element) => isExplainable(element.businessObject?.$type ?? ''))
    .flatMap((element) => {
      const described = describe(element)

      return described === null ? [] : [described]
    })
}

function choose(event: Event): void {
  const id = (event.target as HTMLSelectElement).value

  pinned.value = choices.value.find((choice) => choice.id === id) ?? null
}

function unpin(): void {
  pinned.value = null
}

let viewer: Viewer | null = null
let zoom: ZoomHandle | null = null
let generation = 0

async function render(): Promise<void> {
  const mine = ++generation

  failed.value = false
  loading.value = true

  try {
    const [{ default: NavigatedViewer }] = await Promise.all([
      import('bpmn-js/lib/NavigatedViewer'),
      import('bpmn-js/dist/assets/diagram-js.css'),
      import('bpmn-js/dist/assets/bpmn-js.css'),
    ])

    if (mine !== generation || container.value === null) return

    release()
    viewer = new NavigatedViewer({ container: container.value }) as unknown as Viewer

    const created = viewer

    zoom = attachZoom(container.value, {
      zoomScroll: () =>
        (created.get('zoomScroll') as unknown as ZoomScrollLike | undefined) ?? null,
    })

    await viewer.importXML(props.xml)

    if (mine !== generation) return

    viewer.get('canvas').zoom('fit-viewport')
    pinned.value = null
    hovered.value = null
    listen(viewer)
    collect(viewer)
    applyMarkers()
  } catch {
    if (mine === generation) failed.value = true
  } finally {
    if (mine === generation) loading.value = false
  }
}

function release(): void {
  zoom?.detach()
  zoom = null
  viewer?.destroy()
  viewer = null
}

function fit(): void {
  viewer?.get('canvas').zoom('fit-viewport')
}

function zoomIn(): void {
  zoom?.zoomIn()
}

function zoomOut(): void {
  zoom?.zoomOut()
}

const markerClasses = {
  completed: 'jube-done',
  active: 'jube-active',
  incident: 'jube-incident',
} as const
const applied: [string, string][] = []

function applyMarkers(): void {
  if (viewer === null) return

  const canvas = viewer.get('canvas')

  for (const [id, marker] of applied.splice(0)) {
    try {
      canvas.removeMarker(id, marker)
    } catch {
      continue
    }
  }

  for (const [kind, marker] of Object.entries(markerClasses) as [
    keyof typeof markerClasses,
    string,
  ][]) {
    for (const id of props.markers?.[kind] ?? []) {
      try {
        canvas.addMarker(id, marker)
        applied.push([id, marker])
      } catch {
        continue
      }
    }
  }
}

onMounted(() => void render())
watch(() => props.markers, applyMarkers, { deep: true })
watch(
  () => props.xml,
  () => void render(),
)
onBeforeUnmount(() => {
  generation++
  release()
})
</script>

<template>
  <div
    ref="wrapper"
    class="relative flex min-w-0 flex-col gap-1"
    data-testid="process-preview"
    @keydown.esc="unpin"
  >
    <p v-if="loading" class="text-base-content/70 text-sm" role="status">
      {{ t('process.previewLoading') }}
    </p>
    <p v-if="failed" class="text-sm" role="alert" data-testid="process-preview-failed">
      {{ t('process.previewFailed') }}
    </p>
    <DiagramZoom testid="preview-zoom" @zoom-out="zoomOut" @fit="fit" @zoom-in="zoomIn" />
    <div
      ref="container"
      class="border-base-300 bg-base-100 h-96 min-w-0 overflow-hidden rounded border"
      role="group"
      :aria-label="t('process.previewLabel')"
    ></div>
    <div
      v-if="hovered && !quiet"
      role="tooltip"
      class="bg-neutral text-neutral-content pointer-events-none absolute z-10 max-w-xs rounded px-2 py-1 text-xs shadow"
      :style="{ left: `${tooltipAt.left}px`, top: `${tooltipAt.top}px` }"
      data-testid="process-preview-tooltip"
    >
      {{ tooltipText }}
    </div>
    <p class="text-base-content/70 text-xs">{{ t('process.previewNote') }}</p>
    <p v-if="!quiet" class="text-base-content/70 text-xs">{{ t('processDiagram.hint') }}</p>
    <label v-if="choices.length > 0 && !quiet" class="flex flex-wrap items-center gap-2 text-xs">
      <span>{{ t('processDiagram.choose') }}</span>
      <select
        class="select select-xs w-64"
        :value="pinned?.id ?? ''"
        data-testid="process-preview-choose"
        @change="choose"
      >
        <option value="">{{ t('processDiagram.chooseNone') }}</option>
        <option v-for="choice in choices" :key="choice.id" :value="choice.id">
          {{ choice.title }}
        </option>
      </select>
    </label>
    <ElementDetailsPanel
      v-if="pinned"
      :title="pinned.title"
      :explanation="pinned.explanation"
      :detail="pinnedDetail"
      @close="unpin"
    />
  </div>
</template>
