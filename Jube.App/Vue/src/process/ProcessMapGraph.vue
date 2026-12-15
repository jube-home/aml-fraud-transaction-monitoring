<!--
  Copyright (C) 2022-present Jube Holdings Limited.

  This file is part of Jube™ software.

  Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
  as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
  Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
  of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

  You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
  see <https://www.gnu.org/licenses/>.
-->
<script setup vapor lang="ts">
import { computed, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { useApi } from '../api/useApi'
import DiagramZoom from '../components/DiagramZoom.vue'
import JubeChart from '../components/JubeChart.vue'
import { useSvgViewport } from '../components/useSvgViewport'
import { useUiStore } from '../stores/ui'
import { mapKey } from './mapApi'

const props = defineProps<{ path: string }>()

const { t } = useI18n()
const ui = useUiStore()
const wrap = useTemplateRef<HTMLDivElement>('wrap')
const scroller = useTemplateRef<HTMLDivElement>('scroller')
const viewport = useSvgViewport(wrap, scroller)
const dark = computed(() => ui.resolvedTheme === 'jube-dark')

const svg = useQuery({
  queryKey: computed(() => [...mapKey, 'svg', props.path, dark.value] as const),
  queryFn: () => useApi<string>(props.path, { query: { dark: dark.value } }),
  retry: false,
})

const markup = computed(() => {
  const text = svg.data.value

  return typeof text === 'string' && text.trimStart().startsWith('<svg') ? text : null
})
</script>

<template>
  <div class="flex min-w-0 flex-col gap-2" data-testid="process-map-graph">
    <div class="flex flex-wrap items-center justify-end gap-3 text-sm">
      <DiagramZoom
        testid="map-zoom"
        @zoom-out="viewport.zoomOut()"
        @fit="viewport.fit()"
        @zoom-in="viewport.zoomIn()"
      />
    </div>
    <div
      v-if="svg.isError.value || (svg.isSuccess.value && !markup)"
      key="failed"
      class="flex flex-wrap items-center gap-3 text-sm"
      role="alert"
    >
      <span class="text-error">{{ t('processMap.failed') }}</span>
      <button type="button" class="btn btn-xs" @click="svg.refetch()">
        {{ t('chart.retry') }}
      </button>
    </div>
    <div
      v-else-if="svg.isPending.value"
      key="loading"
      class="skeleton h-80 w-full"
      role="status"
      :aria-label="t('chart.loading')"
    ></div>
    <div
      v-else
      ref="scroller"
      key="chart"
      class="max-h-[44rem] min-w-0 touch-pan-x touch-pan-y overflow-auto rounded-box border border-base-300 bg-base-100 [user-select:none]"
      :class="viewport.dragging.value ? 'cursor-grabbing' : 'cursor-grab'"
      tabindex="0"
      :aria-label="t('processMap.graphLabel')"
      data-testid="process-map-chart"
      @pointerdown="viewport.onPointerDown"
      @pointermove="viewport.onPointerMove"
      @pointerup="viewport.onPointerUp"
      @pointercancel="viewport.onPointerUp"
      @keydown="viewport.onKey"
      @wheel="viewport.onWheel"
    >
      <div ref="wrap" class="min-w-full">
        <JubeChart :svg="markup!" :label="t('processMap.graphLabel')" />
      </div>
    </div>
  </div>
</template>
