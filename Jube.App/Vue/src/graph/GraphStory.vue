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
import { useRoute, useRouter } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { ApiError } from '../api/useApi'
import { hasPermission, meQueryOptions } from '../auth/me'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import PaneToggles from '../components/PaneToggles.vue'
import RefreshButton from '../components/RefreshButton.vue'
import StorySpine from '../components/StorySpine.vue'
import { useFormat } from '../composables/useFormat'
import { usePanes } from '../composables/usePanes'
import { parseGraphAddress } from './address'
import { graphApi } from './api'
import GraphContextBand from './GraphContextBand.vue'
import GraphDecide from './GraphDecide.vue'
import GraphExplorationSaveDialog from './GraphExplorationSaveDialog.vue'
import GraphExplorer from './GraphExplorer.vue'
import GraphDirectory from './GraphDirectory.vue'
import GraphFindings from './GraphFindings.vue'
import GraphHubPolicyDialog from './GraphHubPolicyDialog.vue'
import GraphPatternDecideDialog from './GraphPatternDecideDialog.vue'
import { patternKind } from './patternKinds'
import { patternStateKey, resolvePermission, seedKeyChoices } from './state'
import type { Beat, FactTone } from '../story/model'
import { cappedCount, provideGraphFindings, useGraphFindings } from './useGraphFindings'

const props = withDefaults(defineProps<{ guid?: string }>(), { guid: '' })

const { t } = useI18n()
const { number } = useFormat()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)
const panes = usePanes('graph')

const guid = computed(() => props.guid)
const address = computed(() => parseGraphAddress(route.query))
const canResolve = computed(() => hasPermission(me.data.value, resolvePermission))

const registry = useQuery({
  queryKey: computed(() => queryKeys.graphRegistry(guid.value)),
  queryFn: () => graphApi.registry(guid.value),
  enabled: computed(() => guid.value !== ''),
  staleTime: 60_000,
  retry: false,
})

const registryId = computed(() => registry.data.value?.id ?? 0)

const edges = useQuery({
  queryKey: computed(() => queryKeys.graphEdges(registryId.value)),
  queryFn: () => graphApi.edges(registryId.value),
  enabled: computed(() => registryId.value > 0),
  staleTime: 60_000,
  retry: false,
})

const keyChoices = computed(() => seedKeyChoices(edges.data.value ?? []))

const findings = useGraphFindings({
  guid,
  address,
  enabled: computed(() => guid.value !== '' && registry.isSuccess.value),
  canResolve,
})

provideGraphFindings(findings)

const seeded = findings.seeded
const bandReturn = '[data-testid="graph-context-band"]'

const registryError = computed(() => {
  const error = registry.error.value

  return error instanceof ApiError ? error.kind : error ? 'server' : null
})

const total = computed(() => findings.patternCount.value)

const nextPattern = computed(() =>
  findings.justDecided.value ? findings.place.value.nextUndecided : findings.place.value.next,
)

function step(direction: 'previous' | 'next'): void {
  const target = direction === 'previous' ? findings.place.value.previous : nextPattern.value

  if (target) findings.openPattern(target)
}

const seedText = computed(() => `${address.value.seedKey} ${address.value.seedValue}`.trim())

const stateTones: Record<'new' | 'seen' | 'dismissed' | 'cased', FactTone> = {
  new: 'warning',
  seen: 'info',
  dismissed: 'neutral',
  cased: 'success',
}

function countFact(label: string, count: { count: number; capped: boolean }, tone: FactTone) {
  const shown = count.capped
    ? t('graph.findings.capped', { count: number(count.count) })
    : number(count.count)

  return { text: `${label} ${shown}`, tone: count.count > 0 ? tone : ('neutral' as const) }
}

const graphFacts = computed<Beat['facts']>(() => {
  const facts: Beat['facts'] = []

  if (findings.toReview.data.value)
    facts.push(
      countFact(
        t('graph.findings.band.toReview'),
        cappedCount(findings.toReview.data.value),
        'warning',
      ),
    )

  if (findings.communities.data.value)
    facts.push(
      countFact(
        t('graph.findings.band.atRisk'),
        { count: findings.atRisk.value.length, capped: false },
        'error',
      ),
    )

  return facts
})

const findingBeat = computed<Beat>(() => {
  const pattern = findings.activePattern.value
  const community = findings.activeCommunity.value

  if (pattern) {
    const kind = patternKind(pattern.kindId)
    const state = patternStateKey(pattern.stateId)

    return {
      id: 'finding',
      title: t('graph.band.subject.pattern'),
      name: kind ? t(kind.nameKey) : (pattern.kind ?? undefined),
      facts: state ? [{ text: t(`graph.pattern.state.${state}`), tone: stateTones[state] }] : [],
    }
  }

  if (community)
    return {
      id: 'finding',
      title: t('graph.band.subject.community'),
      name: community.label ?? t('graph.band.communityName', { id: community.id }),
      facts: [],
    }

  return { id: 'finding', title: t('graph.band.subject.entity'), name: seedText.value, facts: [] }
})

const beats = computed<Beat[]>(() => {
  const result: Beat[] = [{ id: 'directory', title: t('graph.directory.title'), facts: [] }]

  if (guid.value === '') return result

  result.push({
    id: 'graph',
    title: t('graph.page.registry'),
    name: registry.data.value?.name ?? undefined,
    facts: graphFacts.value,
  })

  if (seeded.value && registryError.value === null) result.push(findingBeat.value)

  return result
})

function reopen(index: number): void {
  const beat = beats.value[index]?.id

  if (beat === 'directory') void router.push({ name: 'graph' })
  else if (beat === 'graph') findings.toFindings()
}

function open(target: string): void {
  void router.push({ name: 'graphView', params: { guid: target } })
}
</script>

<template>
  <StorySpine :beats="beats" @reopen="reopen">
    <template #default="{ beat }">
      <GraphDirectory v-if="beat.id === 'directory'" key="directory" @open="open" />

      <div
        v-else-if="registryError !== null"
        key="registryFailed"
        role="alert"
        class="alert alert-error"
        data-testid="graph-registry-failed"
      >
        <span>{{
          registryError === 'forbidden' ? t('graph.explorer.forbidden') : t('graph.page.notFound')
        }}</span>
      </div>

      <div v-else-if="beat.id === 'graph'" key="findings" class="flex min-w-0 flex-col gap-4">
        <div class="flex justify-end">
          <RefreshButton
            :busy="findings.refreshing.value"
            testid="graph-findings-refresh"
            @refresh="findings.refresh()"
          />
        </div>
        <GraphFindings :key-choices="keyChoices" />
      </div>

      <div
        v-else
        key="investigation"
        class="flex min-w-0 flex-col gap-3"
        data-testid="graph-workspace"
      >
        <GraphContextBand
          :pattern="findings.activePattern.value"
          :community="findings.activeCommunity.value"
          :seed-key="address.seedKey"
          :seed-value="address.seedValue"
          :index="findings.place.value.index"
          :total="total"
          :has-previous="findings.place.value.previous !== null"
          :has-next="nextPattern !== null"
          :decided="findings.justDecided.value"
          @previous="step('previous')"
          @next="step('next')"
          @findings="findings.toFindings()"
        />

        <PaneToggles
          :right="panes.right.value"
          :right-name="t('graph.decide.pane.name')"
          @toggle-right="panes.toggleRight()"
        />

        <div
          class="grid min-w-0 items-start gap-4"
          :class="
            panes.right.value
              ? 'xl:grid-cols-[minmax(0,1fr)_22rem] 2xl:grid-cols-[minmax(0,1fr)_28rem]'
              : ''
          "
        >
          <GraphExplorer
            :registry-guid="guid"
            :seed-key="address.seedKey"
            :seed-value="address.seedValue"
            framed
            :inspector-host="findings.inspectorHost.value"
            @open-case="router.push({ name: 'caseDetail', params: { caseId: $event } })"
            @open-community="findings.openCommunity($event)"
            @pivot="findings.reseed($event.key, $event.value)"
          />
          <GraphDecide v-if="panes.right.value" key="decide" />
        </div>
      </div>
    </template>
  </StorySpine>

  <GraphPatternDecideDialog
    :open="findings.decideTarget.value !== null"
    :pattern="findings.decideTarget.value?.pattern ?? null"
    :initial="findings.decideTarget.value?.stateId ?? null"
    :busy="findings.decide.isPending.value"
    :problem="findings.decideProblem.value"
    :return-to="bandReturn"
    @decide="
      (stateId, caseId) =>
        findings.decideTarget.value &&
        findings.decide.mutate({ pattern: findings.decideTarget.value.pattern, stateId, caseId })
    "
    @close="findings.decideTarget.value = null"
  />
  <GraphHubPolicyDialog
    :open="findings.hubTarget.value !== null"
    :node="findings.hubTarget.value"
    :busy="findings.override.isPending.value"
    :problem="findings.overrideProblem.value"
    :return-to="bandReturn"
    @save="
      (overrideId) =>
        findings.hubTarget.value &&
        findings.override.mutate({ node: findings.hubTarget.value, overrideId })
    "
    @close="findings.hubTarget.value = null"
  />
  <GraphExplorationSaveDialog
    :open="findings.saveOpen.value"
    :seed="seedText"
    :busy="findings.save.isPending.value"
    :problem="findings.saveProblem.value"
    :return-to="bandReturn"
    @save="findings.save.mutate($event)"
    @close="findings.saveOpen.value = false"
  />
  <ConfirmDialog
    id="graph-exploration-delete"
    :open="findings.removeTarget.value !== null"
    :title="t('graph.findings.exploration.deleteAsk.title')"
    :body="
      t('graph.findings.exploration.deleteAsk.body', {
        name: findings.removeTarget.value?.name ?? '',
      })
    "
    :confirm-label="t('graph.findings.exploration.deleteAsk.confirm')"
    :cancel-label="t('graph.findings.exploration.deleteAsk.cancel')"
    @confirm="findings.removeTarget.value && findings.remove.mutate(findings.removeTarget.value.id)"
    @cancel="findings.removeTarget.value = null"
  />
</template>
