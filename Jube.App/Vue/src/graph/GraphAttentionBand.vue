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
import StatCard from '../components/StatCard.vue'
import { useFormat } from '../composables/useFormat'
import type { GraphFindingsTab } from './address'
import type { GraphCount } from './useGraphFindings'
import { discoveryLimit } from './useGraphQueries'

const props = defineProps<{
  toReview: GraphCount | null
  atRisk: GraphCount | null
  hubs: GraphCount | null
  explorations: GraphCount | null
  current: GraphFindingsTab
}>()

const emit = defineEmits<{ choose: [tab: GraphFindingsTab] }>()

const { t } = useI18n()
const { number } = useFormat()

function text(count: GraphCount): string {
  return count.capped
    ? t('graph.findings.capped', { count: number(count.count) })
    : number(count.count)
}

const tiles = computed(() => [
  {
    tab: 'patterns' as const,
    title: t('graph.findings.band.toReview'),
    count: props.toReview,
    meaning: t('graph.findings.band.toReviewMeaning'),
    action: t('graph.findings.band.toReviewAction'),
  },
  {
    tab: 'communities' as const,
    title: t('graph.findings.band.atRisk'),
    count: props.atRisk ? { count: props.atRisk.count, capped: false } : null,
    meaning: props.atRisk?.capped
      ? t('graph.findings.band.atRiskMeaningCapped', { limit: number(discoveryLimit) })
      : t('graph.findings.band.atRiskMeaning'),
    action: t('graph.findings.band.atRiskAction'),
  },
  {
    tab: 'hubs' as const,
    title: t('graph.findings.band.hubs'),
    count: props.hubs,
    meaning: t('graph.findings.band.hubsMeaning'),
    action: t('graph.findings.band.hubsAction'),
  },
  {
    tab: 'explorations' as const,
    title: t('graph.findings.band.explorations'),
    count: props.explorations,
    meaning: t('graph.findings.band.explorationsMeaning'),
    action: t('graph.findings.band.explorationsAction'),
  },
])
</script>

<template>
  <ul
    class="grid min-w-0 grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4"
    :aria-label="t('graph.findings.band.label')"
    data-testid="graph-attention-band"
  >
    <li
      v-for="tile in tiles"
      :key="tile.tab"
      class="relative min-w-0 rounded-box has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-primary"
      :class="current === tile.tab ? 'ring-1 ring-primary' : ''"
      :data-testid="`graph-attention-${tile.tab}`"
    >
      <StatCard
        class="w-full"
        :title="tile.title"
        :value-testid="`graph-attention-${tile.tab}-count`"
      >
        <span v-if="tile.count" key="count">{{ text(tile.count) }}</span>
        <span v-else key="loading" class="skeleton inline-block h-8 w-12 align-middle"></span>
        <template #more>
          <div class="text-xs text-base-content/70">{{ tile.meaning }}</div>
          <div class="mt-1">
            <button
              type="button"
              class="btn btn-ghost btn-xs -ms-2 after:absolute after:inset-0 after:content-[''] focus-visible:outline-none"
              :aria-pressed="current === tile.tab"
              :data-testid="`graph-attention-${tile.tab}-open`"
              @click="emit('choose', tile.tab)"
            >
              {{ tile.action }}
            </button>
          </div>
        </template>
      </StatCard>
    </li>
  </ul>
</template>
