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
import {onBeforeUnmount, onMounted, ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'

const props = defineProps<{ xml: string; markers?: { completed: string[]; active: string[]; incident: string[] } }>()

const {t} = useI18n()
const container = ref<HTMLElement | null>(null)
const failed = ref(false)
const loading = ref(true)

interface Viewer {
  importXML: (xml: string) => Promise<unknown>
  get: (name: string) => {
    zoom: (value: string) => void
    addMarker: (id: string, marker: string) => void
    removeMarker: (id: string, marker: string) => void
  }
  destroy: () => void
}

let viewer: Viewer | null = null
let generation = 0

async function render(): Promise<void> {
  const mine = ++generation

  failed.value = false
  loading.value = true

  try {
    const [{default: NavigatedViewer}] = await Promise.all([
      import('bpmn-js/lib/NavigatedViewer'),
      import('bpmn-js/dist/assets/diagram-js.css'),
      import('bpmn-js/dist/assets/bpmn-js.css'),
    ])

    if (mine !== generation || container.value === null) return

    viewer?.destroy()
    viewer = new NavigatedViewer({container: container.value}) as unknown as Viewer

    await viewer.importXML(props.xml)

    if (mine !== generation) return

    viewer.get('canvas').zoom('fit-viewport')
    applyMarkers()
  } catch {
    if (mine === generation) failed.value = true
  } finally {
    if (mine === generation) loading.value = false
  }
}

const markerClasses = {completed: 'jube-done', active: 'jube-active', incident: 'jube-incident'} as const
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

  for (const [kind, marker] of Object.entries(markerClasses) as [keyof typeof markerClasses, string][]) {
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
watch(() => props.markers, applyMarkers, {deep: true})
watch(() => props.xml, () => void render())
onBeforeUnmount(() => {
  generation++
  viewer?.destroy()
  viewer = null
})
</script>

<template>
  <div class="flex min-w-0 flex-col gap-1" data-testid="process-preview">
    <p v-if="loading" class="text-base-content/70 text-sm" role="status">{{ t('process.previewLoading') }}</p>
    <p v-if="failed" class="text-sm" role="alert" data-testid="process-preview-failed">
      {{ t('process.previewFailed') }}
    </p>
    <div
      ref="container"
      class="border-base-300 bg-base-100 h-96 min-w-0 overflow-hidden rounded border"
      role="img"
      :aria-label="t('process.previewLabel')"
    ></div>
    <p class="text-base-content/60 text-xs">{{ t('process.previewNote') }}</p>
  </div>
</template>

<style>
.jube-done .djs-visual > :nth-child(1) {
  stroke: var(--color-success) !important;
  stroke-width: 3px !important;
}

.jube-active .djs-visual > :nth-child(1) {
  stroke: var(--color-info) !important;
  stroke-width: 3px !important;
  stroke-dasharray: 6 3;
}

.jube-incident .djs-visual > :nth-child(1) {
  stroke: var(--color-error) !important;
  stroke-width: 4px !important;
}
</style>
