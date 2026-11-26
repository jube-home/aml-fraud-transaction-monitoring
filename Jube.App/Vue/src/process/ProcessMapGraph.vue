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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { layoutMap, mapKind, mapKindNames, nodeHeight, nodeWidth, type ProcessMap } from './mapApi'

const props = defineProps<{ map: ProcessMap }>()

const { t } = useI18n()
const layout = computed(() => layoutMap(props.map))

function path(from: { x: number; y: number }, to: { x: number; y: number }): string {
  const x1 = from.x + nodeWidth
  const y1 = from.y + nodeHeight / 2
  const x2 = to.x
  const y2 = to.y + nodeHeight / 2
  const mid = (x1 + x2) / 2

  return `M${x1},${y1} C${mid},${y1} ${mid},${y2} ${x2},${y2}`
}

function clip(text: string): string {
  return text.length > 24 ? `${text.slice(0, 23)}…` : text
}
</script>

<template>
  <div class="min-w-0 overflow-auto" data-testid="process-map-graph">
    <svg
      :viewBox="`-4 -4 ${layout.width + 8} ${layout.height + 8}`"
      :width="layout.width + 8"
      :height="layout.height + 8"
      role="img"
      :aria-label="t('processMap.graphLabel')"
    >
      <path
        v-for="(edge, index) in layout.edges"
        :key="index"
        :d="path(edge.from, edge.to)"
        fill="none"
        class="stroke-base-content/40"
        :stroke-dasharray="edge.label?.endsWith('(off)') ? '4 3' : undefined"
        stroke-width="1.5"
      >
        <title>{{ edge.label ?? '' }}</title>
      </path>
      <g
        v-for="node in layout.nodes"
        :key="node.id"
        :data-testid="`map-node-${node.id}`"
        :opacity="node.enabled ? 1 : 0.5"
      >
        <rect
          :x="node.x"
          :y="node.y"
          :width="nodeWidth"
          :height="nodeHeight"
          rx="6"
          :class="
            node.kindId === mapKind.process
              ? 'fill-primary/15 stroke-primary'
              : 'fill-base-200 stroke-base-300'
          "
        />
        <text :x="node.x + 8" :y="node.y + 17" class="fill-base-content text-xs font-semibold">
          {{ clip(node.name) }}
        </text>
        <text :x="node.x + 8" :y="node.y + 34" class="fill-base-content/70 text-[10px]">
          <template v-if="node.kindId === mapKind.process">
            {{ t('processMap.runs', { running: node.running, runs: node.runs24Hours }) }}
          </template>
          <template v-else>
            {{ t(`processMap.kinds.${mapKindNames[node.kindId]}`)
            }}{{ node.detail ? ` · ${node.detail}` : '' }}
          </template>
        </text>
        <title>{{ node.name }}</title>
      </g>
    </svg>
  </div>
</template>
