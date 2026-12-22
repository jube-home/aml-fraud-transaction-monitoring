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
import { computed, onBeforeUnmount, onMounted, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'
import { Ban, Bookmark, Eye, FolderInput, Hexagon } from 'lucide-vue-next'
import DecideTile from '../cases/detail/DecideTile.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { hubOverrides, patternStateKey, patternStates } from './state'
import { allowedDecisions, injectGraphFindings } from './useGraphFindings'

const { t } = useI18n()
const { fixed, number } = useFormat()
const findings = injectGraphFindings()
const host = useTemplateRef<HTMLDivElement>('host')

onMounted(() => {
  findings.inspectorHost.value = host.value
})

onBeforeUnmount(() => {
  findings.inspectorHost.value = null
})

const pattern = computed(() => findings.activePattern.value)
const community = computed(() => findings.activeCommunity.value)
const node = computed(() => findings.selectedNode.value)
const allowed = computed(() => allowedDecisions(pattern.value))
const busy = computed(() => findings.decide.isPending.value)

const stateLabels = computed<Record<'new' | 'seen' | 'dismissed' | 'cased', string>>(() => ({
  new: t('graph.pattern.state.new'),
  seen: t('graph.pattern.state.seen'),
  dismissed: t('graph.pattern.state.dismissed'),
  cased: t('graph.pattern.state.cased'),
}))

const stateLine = computed(() => {
  if (!pattern.value) return ''

  const label = stateLabels.value[patternStateKey(pattern.value.stateId)]

  return pattern.value.decidedUser
    ? t('graph.decide.pane.stateBy', { state: label, user: pattern.value.decidedUser })
    : t('graph.decide.pane.state', { state: label })
})

function reason(stateId: number): string {
  if (allowed.value.includes(stateId)) return ''
  if (pattern.value?.stateId === patternStates.cased) return t('graph.decide.reason.cased')
  if (stateId === patternStates.seen) return t('graph.decide.reason.notNew')

  return t('graph.decide.reason.dismissed')
}

function policyName(value: number): string {
  if (value === hubOverrides.never) return t('graph.findings.hub.never')
  if (value === hubOverrides.always) return t('graph.findings.hub.always')

  return t('graph.findings.hub.automatic')
}

function ask(stateId: number): void {
  if (pattern.value) findings.askDecide(pattern.value, stateId)
}
</script>

<template>
  <aside
    class="@container flex min-w-0 flex-col gap-4 rounded-box border border-base-300 bg-base-100 p-4"
    :aria-label="t('graph.decide.pane.title')"
    data-testid="graph-decide"
  >
    <h3 class="text-sm heading-title">{{ t('graph.decide.pane.title') }}</h3>

    <PanelCard
      v-if="pattern"
      key="pattern"
      compact
      class="min-w-0"
      :title="t('graph.decide.pane.pattern')"
      :hint="t('graph.decide.pane.patternHint')"
      data-testid="graph-decide-pattern"
    >
      <p class="text-xs text-base-content/70" data-testid="graph-decide-state">{{ stateLine }}</p>
      <div
        v-if="findings.canResolve.value"
        key="tiles"
        class="grid min-w-0 grid-cols-1 gap-2 *:min-w-0"
        data-testid="graph-decide-pattern-tiles"
      >
        <DecideTile
          :icon="FolderInput"
          :label="t('graph.decide.option.cased')"
          :hint="reason(patternStates.cased) || t('graph.decide.effect.cased')"
          :disabled="busy || !allowed.includes(patternStates.cased)"
          :tone="pattern.stateId === patternStates.new ? 'primary' : 'neutral'"
          testid="graph-decide-cased"
          @select="ask(patternStates.cased)"
        />
        <DecideTile
          :icon="Eye"
          :label="t('graph.decide.option.seen')"
          :hint="reason(patternStates.seen) || t('graph.decide.effect.seen')"
          :disabled="busy || !allowed.includes(patternStates.seen)"
          testid="graph-decide-seen"
          @select="ask(patternStates.seen)"
        />
        <DecideTile
          :icon="Ban"
          :label="t('graph.decide.option.dismissed')"
          :hint="reason(patternStates.dismissed) || t('graph.decide.effect.dismissed')"
          :disabled="busy || !allowed.includes(patternStates.dismissed)"
          testid="graph-decide-dismissed"
          @select="ask(patternStates.dismissed)"
        />
      </div>
      <RouterLink
        v-if="pattern.caseId !== null"
        key="case"
        :to="{ name: 'caseDetail', params: { caseId: pattern.caseId } }"
        class="link text-xs"
        data-testid="graph-decide-case"
      >
        {{ t('graph.findings.pattern.inCase', { id: pattern.caseId }) }}
      </RouterLink>
    </PanelCard>

    <PanelCard
      v-if="community"
      key="community"
      compact
      class="min-w-0"
      :title="t('graph.decide.pane.community')"
      data-testid="graph-decide-community"
    >
      <dl class="grid grid-cols-[auto_1fr] gap-x-3 gap-y-1 text-xs">
        <dt class="text-base-content/70">{{ t('graph.findings.community.size') }}</dt>
        <dd class="font-mono tabular-nums">{{ number(community.size) }}</dd>
        <dt class="text-base-content/70">{{ t('graph.findings.community.density') }}</dt>
        <dd class="font-mono tabular-nums">{{ fixed(community.density) }}</dd>
        <dt class="text-base-content/70">{{ t('graph.findings.community.confirmed') }}</dt>
        <dd class="font-mono tabular-nums">{{ number(community.confirmedCount) }}</dd>
        <dt class="text-base-content/70">{{ t('graph.findings.community.closed') }}</dt>
        <dd class="font-mono tabular-nums">{{ number(community.closedCount) }}</dd>
      </dl>
      <p v-if="community.sentence" key="sentence" dir="auto" class="text-xs">
        {{ community.sentence }}
      </p>
    </PanelCard>

    <PanelCard
      v-show="node !== null"
      compact
      class="min-w-0"
      :title="t('graph.panel.title')"
      data-testid="graph-decide-node"
    >
      <div
        ref="host"
        class="flex min-w-0 flex-col gap-3"
        data-testid="graph-decide-node-host"
      ></div>
      <DecideTile
        v-if="node?.hub && findings.canResolve.value"
        key="policy"
        :icon="Hexagon"
        :label="t('graph.decide.hub.tile')"
        :hint="t('graph.decide.hub.current', { policy: policyName(node.hubOverrideId) })"
        :disabled="findings.override.isPending.value"
        testid="graph-decide-hub-policy"
        @select="findings.askHub(node)"
      />
    </PanelCard>

    <PanelCard
      compact
      class="min-w-0"
      :title="t('graph.decide.pane.keep')"
      data-testid="graph-decide-keep"
    >
      <DecideTile
        :icon="Bookmark"
        :label="t('graph.decide.save.tile')"
        :hint="t('graph.decide.save.hint')"
        :disabled="findings.save.isPending.value"
        testid="graph-decide-save"
        @select="findings.saveOpen.value = true"
      />
    </PanelCard>
  </aside>
</template>
