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
import {computed} from 'vue'
import {useI18n} from 'vue-i18n'
import {
  layoutPath,
  pathItemKind,
  pathItemKindNames,
  pathItemStatusKeys,
  pathStepStatusNames,
  type RunPath,
} from './askJoobyRunMonitorApi'

const props = defineProps<{ path: RunPath }>()
const emit = defineEmits<{ select: [runId: number] }>()

const {t} = useI18n()

const layout = computed(() => layoutPath(props.path))

const strip = computed(() => {
  const dated = props.path.items.filter((item) => item.startedDate !== null)

  if (dated.length === 0) return []

  const times = dated.map((item) =>
    Date.parse(item.startedDate!.endsWith('Z') ? item.startedDate! : `${item.startedDate}Z`),
  )
  const first = Math.min(...times)
  const span = Math.max(1, Math.max(...times) - first)

  return dated.map((item, index) => ({
    item,
    x: 8 + ((times[index]! - first) / span) * (layout.value.width - 16),
  }))
})

const stripTop = computed(() => layout.value.height + 14)

function fill(statusId: number): string {
  const status = pathStepStatusNames[statusId]

  return (
    {
      Delegated: 'var(--color-success)',
      Done: 'var(--color-success)',
      InProgress: 'var(--color-info)',
      Returned: 'var(--color-warning)',
      Blocked: 'var(--color-error)',
    }[status ?? ''] ?? 'var(--color-base-300)'
  )
}

function itemName(item: { kindId: number; name: string | null }): string {
  if (item.kindId === pathItemKind.plan)
    return t('askJoobyRuns.path.revision', {number: item.name})
  if (item.kindId === pathItemKind.refusal) return t(`askJoobyRuns.path.refusals.${item.name}`)

  return item.name ?? ''
}

function label(text: string | null): string {
  const value = text ?? ''

  return value.length > 17 ? `${value.slice(0, 16)}...` : value
}

function dot(alignment: string): string {
  return (
    {
      OnPlan: 'var(--color-success)',
      OffPlan: 'var(--color-error)',
      Repeat: 'var(--color-warning)',
    }[alignment] ?? 'var(--color-base-content)'
  )
}
</script>

<template>
  <div class="min-w-0 overflow-x-auto" data-testid="path-view">
    <p v-if="!path.hasPlan" class="text-base-content/70 mb-2 text-sm" data-testid="path-no-plan">
      {{ t('askJoobyRuns.path.noPlan') }}
    </p>

    <svg
      v-if="path.hasPlan"
      key="diagram"
      :viewBox="`0 0 ${layout.width} ${stripTop + 40}`"
      role="img"
      :aria-label="t('askJoobyRuns.path.label')"
      class="h-auto w-full"
      :style="{ minWidth: `${layout.width > 900 ? layout.width : 640}px` }"
    >
      <g
        v-for="entry in layout.steps"
        :key="entry.number"
        :data-testid="`path-step-${entry.number}`"
      >
        <rect
          :x="entry.x"
          :y="entry.y"
          :width="entry.width"
          :height="entry.height"
          rx="6"
          :fill="fill(entry.step.statusId)"
          fill-opacity="0.25"
          stroke="var(--color-base-content)"
          stroke-opacity="0.4"
        />
        <text :x="entry.x + 8" :y="entry.y + 20" font-size="12" fill="var(--color-base-content)">
          {{ entry.number }}.
          {{ entry.step.step.length > 38 ? `${entry.step.step.slice(0, 37)}...` : entry.step.step }}
        </text>
        <text
          :x="entry.x + 8"
          :y="entry.y + 38"
          font-size="10"
          fill="var(--color-base-content)"
          fill-opacity="0.7"
        >
          {{ entry.step.specialist ?? t('askJoobyRuns.path.direct') }} -
          {{ t(`askJoobyRuns.path.status.${pathStepStatusNames[entry.step.statusId]}`) }}
        </text>
      </g>

      <text
        v-if="layout.flowY !== null"
        x="0"
        :y="layout.flowY - 14"
        font-size="10"
        fill="var(--color-base-content)"
        fill-opacity="0.7"
        data-testid="path-flow-label"
      >
        {{ t('askJoobyRuns.path.flowLane') }}
      </text>
      <text
        v-if="layout.offY !== null"
        x="0"
        :y="layout.offY - 14"
        font-size="10"
        fill="var(--color-error)"
        data-testid="path-off-label"
      >
        {{ t('askJoobyRuns.path.offLane') }}
      </text>

      <line
        v-if="layout.markerX !== null && layout.offY !== null"
        :x1="layout.markerX"
        :x2="layout.markerX"
        :y1="layout.offY - 10"
        :y2="layout.offY + 12"
        stroke="var(--color-error)"
        stroke-dasharray="4 3"
        data-testid="path-marker-line"
      />

      <g
        v-for="entry in layout.items"
        :key="entry.item.sequence"
        :data-testid="`path-item-${entry.item.sequence}`"
        :class="entry.item.runId !== null ? 'cursor-pointer' : ''"
        @click="entry.item.runId !== null && emit('select', entry.item.runId)"
      >
        <title>
          {{ entry.item.name }} ({{
          t(pathItemStatusKeys[entry.item.statusId] ?? pathItemStatusKeys[1]!)
          }})
        </title>
        <circle
          :cx="entry.x"
          :cy="entry.y"
          r="6"
          :fill="dot(entry.item.alignment)"
          :fill-opacity="entry.item.kindId === pathItemKind.delegation ? 1 : 0.5"
        />
        <text :x="entry.x + 10" :y="entry.y + 4" font-size="10" fill="var(--color-base-content)">
          {{ label(itemName(entry.item)) }}
        </text>
      </g>

      <line
        x1="8"
        :x2="layout.width - 8"
        :y1="stripTop"
        :y2="stripTop"
        stroke="var(--color-base-content)"
        stroke-opacity="0.4"
      />
      <circle
        v-for="entry in strip"
        :key="`strip-${entry.item.sequence}`"
        :cx="entry.x"
        :cy="stripTop"
        r="3"
        :fill="dot(entry.item.alignment)"
        :data-testid="`path-strip-${entry.item.sequence}`"
      />
    </svg>

    <p v-if="path.marker" class="text-error mt-2 text-sm" role="note" data-testid="path-marker">
      {{
        t('askJoobyRuns.path.left', {
          subject: path.marker.subject ?? '',
          reason: t(`askJoobyRuns.path.reasons.${path.marker.reason}`),
          outcome: path.marker.outcome ?? '',
        })
      }}
    </p>

    <ul
      v-if="path.stepStatusFromEvents"
      class="mt-3 flex flex-col gap-1 text-sm"
      data-testid="path-revisions"
      :aria-label="t('askJoobyRuns.path.revisions')"
    >
      <li
        v-for="revision in path.revisions"
        :key="revision.number"
        class="flex flex-wrap items-center gap-2"
        :data-testid="`path-revision-${revision.number}`"
      >
        <span class="badge badge-sm badge-outline">{{
            t('askJoobyRuns.path.revision', {number: revision.number})
          }}</span>
        <span v-if="revision.replan" class="badge badge-sm badge-warning">{{
            t('askJoobyRuns.path.replanned')
          }}</span>
        <span v-if="revision.reason" class="text-base-content/80">{{ revision.reason }}</span>
      </li>
    </ul>

    <ol class="mt-3 flex flex-col gap-1 text-sm" data-testid="path-items">
      <li v-for="item in path.items" :key="item.sequence" class="flex flex-wrap items-center gap-2">
        <span class="text-base-content/60 w-6 text-end font-mono text-xs">{{ item.sequence }}</span>
        <span class="badge badge-sm badge-outline">{{
            t(`askJoobyRuns.path.kinds.${pathItemKindNames[item.kindId]}`)
          }}</span>
        <span>{{ itemName(item) }}</span>
        <span class="text-base-content/70 text-xs">{{
            t(pathItemStatusKeys[item.statusId] ?? pathItemStatusKeys[1]!)
          }}</span>
        <span v-if="item.planStepNumber !== null" class="text-xs">{{
            t('askJoobyRuns.path.step', {number: item.planStepNumber})
          }}</span>
        <span
          v-if="item.alignment === 'OffPlan' || item.alignment === 'Repeat'"
          class="badge badge-sm badge-error"
        >
          {{ t(`askJoobyRuns.alignment.${item.alignment}`) }}
        </span>
      </li>
    </ol>
  </div>
</template>
