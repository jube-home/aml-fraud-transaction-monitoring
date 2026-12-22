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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { ArrowRight } from 'lucide-vue-next'
import type { RecordValues } from '../formModel/types'
import { fromEndIconName, fromNodeName, toEndIconName, toNodeName } from './edgeEnds'
import { iconComponent } from './icons'

const props = defineProps<{ values: RecordValues }>()

const { t } = useI18n()

const directedKinds = [2, 3]

const from = computed(() => fromNodeName(props.values))
const to = computed(() => toNodeName(props.values))
const fromIcon = computed(() => iconComponent(fromEndIconName(props.values)))
const toIcon = computed(() => iconComponent(toEndIconName(props.values)))
const linkIcon = computed(() => iconComponent(props.values.iconName as string | null))
const directed = computed(() => directedKinds.includes(Number(props.values.kindId)))
const name = computed(() => String(props.values.name ?? ''))
</script>

<template>
  <div
    v-if="from && to"
    class="rounded-field bg-base-200 flex flex-wrap items-center gap-2 px-3 py-2 text-sm"
    role="group"
    :aria-label="t('adminGraphs.preview')"
    data-testid="graph-edge-preview"
  >
    <span class="flex items-center gap-1" data-testid="graph-edge-preview-from">
      <component :is="fromIcon" v-if="fromIcon" class="size-4" aria-hidden="true" />
      <span class="font-mono">{{ from }}</span>
    </span>
    <span class="text-base-content/70 flex items-center gap-1">
      <span class="bg-base-content/40 h-px w-4" aria-hidden="true"></span>
      <component :is="linkIcon" v-if="linkIcon" class="size-4" aria-hidden="true" />
      <span>{{ name }}</span>
      <ArrowRight v-if="directed" class="size-4 rtl:rotate-180" aria-hidden="true" />
      <span v-else class="bg-base-content/40 h-px w-4" aria-hidden="true"></span>
    </span>
    <span class="flex items-center gap-1" data-testid="graph-edge-preview-to">
      <component :is="toIcon" v-if="toIcon" class="size-4" aria-hidden="true" />
      <span class="font-mono">{{ to }}</span>
    </span>
  </div>
</template>
