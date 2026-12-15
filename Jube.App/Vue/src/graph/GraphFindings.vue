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
import TabStrip from '../components/TabStrip.vue'
import { useFormat } from '../composables/useFormat'
import { graphFindingsTabs, type GraphFindingsTab } from './address'
import GraphAttentionBand from './GraphAttentionBand.vue'
import GraphCommunityGrid from './GraphCommunityGrid.vue'
import GraphExplorationList from './GraphExplorationList.vue'
import GraphHubGrid from './GraphHubGrid.vue'
import GraphPatternQueue from './GraphPatternQueue.vue'
import GraphSeedCard from './GraphSeedCard.vue'
import { cappedCount, injectGraphFindings, type GraphCount } from './useGraphFindings'

defineProps<{ keyChoices: string[] }>()

const { t } = useI18n()
const { number } = useFormat()
const findings = injectGraphFindings()

const counts = computed<Record<GraphFindingsTab, GraphCount | null>>(() => ({
  patterns: findings.patternCount.value,
  communities: findings.communities.data.value
    ? cappedCount(findings.communities.data.value)
    : null,
  hubs: findings.hubs.data.value ? { count: findings.hubs.data.value.length, capped: false } : null,
  explorations: findings.explorations.data.value
    ? { count: findings.mine.value.length, capped: false }
    : null,
}))

const toReview = computed(() =>
  findings.toReview.data.value ? cappedCount(findings.toReview.data.value) : null,
)

const atRisk = computed<GraphCount | null>(() =>
  findings.communities.data.value
    ? { count: findings.atRisk.value.length, capped: counts.value.communities?.capped ?? false }
    : null,
)

function countText(count: GraphCount | null): string {
  if (!count) return ''

  return count.capped
    ? t('graph.findings.capped', { count: number(count.count) })
    : number(count.count)
}

const tabNames = computed<Record<GraphFindingsTab, string>>(() => ({
  patterns: t('graph.findings.tab.patterns'),
  communities: t('graph.findings.tab.communities'),
  hubs: t('graph.findings.tab.hubs'),
  explorations: t('graph.findings.tab.explorations'),
}))

const tabs = computed(() =>
  graphFindingsTabs.map((key) => ({
    key,
    label: `${tabNames.value[key]} ${countText(counts.value[key])}`.trim(),
  })),
)

const tab = computed(() => findings.address.value.tab)
const queueEmpty = computed(() => toReview.value !== null && toReview.value.count === 0)
</script>

<template>
  <div class="@container flex min-w-0 flex-col gap-4" data-testid="graph-findings">
    <GraphAttentionBand
      :to-review="toReview"
      :at-risk="atRisk"
      :hubs="counts.hubs"
      :explorations="counts.explorations"
      :current="tab"
      @choose="findings.setTab($event)"
    />

    <GraphSeedCard
      :key-choices="keyChoices"
      :leading="queueEmpty"
      @draw="findings.reseed($event.key, $event.value)"
    />

    <TabStrip
      :label="t('graph.findings.tab.label')"
      :current="tab"
      :tabs="tabs"
      @choose="findings.setTab($event as GraphFindingsTab)"
    />

    <GraphPatternQueue
      v-if="tab === 'patterns'"
      key="patterns"
      :patterns="findings.patterns.data.value ? findings.queue.value : undefined"
      :pending="findings.patterns.isPending.value"
      :failed="findings.patterns.isError.value"
      :state="findings.address.value.patternState"
      :kind="findings.address.value.patternKind"
      :days="findings.address.value.patternDays"
      :can-show-more="findings.canShowMore.value"
      :fetching="findings.patterns.isFetching.value"
      :can-resolve="findings.canResolve.value"
      :busy="findings.decide.isPending.value"
      @update:state="findings.setPatternState($event)"
      @update:kind="findings.setPatternKind($event)"
      @update:days="findings.setPatternDays($event)"
      @more="findings.showMore()"
      @clear="findings.clearPatternFilters()"
      @investigate="findings.openPattern($event)"
      @decide="findings.askDecide($event)"
      @retry="findings.patterns.refetch()"
    />
    <GraphCommunityGrid
      v-else-if="tab === 'communities'"
      key="communities"
      :communities="findings.communities.data.value"
      :pending="findings.communities.isPending.value"
      :failed="findings.communities.isError.value"
      @open="findings.openCommunity($event)"
      @retry="findings.communities.refetch()"
    />
    <GraphHubGrid
      v-else-if="tab === 'hubs'"
      key="hubs"
      :hubs="findings.hubs.data.value"
      :pending="findings.hubs.isPending.value"
      :failed="findings.hubs.isError.value"
      :can-resolve="findings.canResolve.value"
      @open="findings.openNode($event)"
      @policy="findings.askHub($event)"
      @retry="findings.hubs.refetch()"
    />
    <GraphExplorationList
      v-else
      key="explorations"
      :explorations="findings.explorations.data.value ? findings.mine.value : undefined"
      :pending="findings.explorations.isPending.value"
      :failed="findings.explorations.isError.value"
      @open="findings.restore($event)"
      @remove="findings.removeTarget.value = $event"
      @retry="findings.explorations.refetch()"
    />
  </div>
</template>
