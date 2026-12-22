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
import { useI18n } from 'vue-i18n'
import PanelCard from '../components/PanelCard.vue'
import { useCollapsedCards } from '../preferences/useCollapsedCards'

defineProps<{ framed: boolean; split: boolean }>()

const { t } = useI18n()
const cards = useCollapsedCards()
const legendCard = 'graph:legend'
</script>

<template>
  <div v-if="framed" key="framed" class="flex min-w-0 flex-col gap-3">
    <slot name="notices" />
    <div
      class="grid min-w-0 gap-3"
      :class="{ '@3xl:grid-cols-[minmax(0,1fr)_18rem]': split }"
      data-testid="graph-workbench"
    >
      <div class="flex min-w-0 flex-col gap-3">
        <PanelCard
          compact
          class="min-w-0"
          :title="t('graph.frame.network')"
          data-testid="graph-frame-network"
        >
          <slot name="toolbar" />
          <slot name="canvas" />
        </PanelCard>
        <PanelCard
          compact
          class="min-w-0"
          :title="t('graph.frame.activity')"
          :hint="t('graph.frame.activityHint')"
          data-testid="graph-frame-activity"
        >
          <slot name="time" />
        </PanelCard>
        <details
          class="collapse collapse-arrow rounded-box border border-base-300 bg-base-100"
          :open="cards.isOpen(legendCard, true)"
          data-testid="graph-frame-legend"
          @toggle="cards.toggled(legendCard, $event, false, true)"
        >
          <summary
            class="collapse-title min-h-0 rounded-t-box border-t-2 border-t-accent bg-base-200 py-2 text-sm heading-title"
          >
            {{ t('graph.legend.title') }}
          </summary>
          <div class="collapse-content pt-3">
            <slot name="legend" />
          </div>
        </details>
      </div>
      <slot name="panel" />
    </div>
  </div>
  <div v-else key="plain" class="contents">
    <slot name="toolbar" />
    <slot name="notices" />
    <div
      class="grid min-w-0 gap-3"
      :class="{ '@3xl:grid-cols-[minmax(0,1fr)_18rem]': split }"
      data-testid="graph-workbench"
    >
      <div class="flex min-w-0 flex-col gap-3">
        <slot name="canvas" />
        <slot name="time" />
        <slot name="legend" />
      </div>
      <slot name="panel" />
    </div>
  </div>
</template>
