/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

import { computed, inject, provide, ref, shallowRef, watch, type InjectionKey, type Ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter, type RouteLocationRaw } from 'vue-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { refusalText } from '../cases/detail/refusalText'
import { useToasts } from '../stores/toasts'
import {
  defaultGraphAddress,
  graphAddressText,
  mergeGraphAddress,
  parseGraphAddressText,
  type GraphAddress,
  type GraphFindingsTab,
} from './address'
import { graphApi } from './api'
import { isCombo, patternStates } from './state'
import type { GraphCommunity, GraphExploration, GraphNode, GraphPattern } from './types'
import { discoveryLimit, maximumPatternLimit, useGraphDiscoveryQueries } from './useGraphQueries'

export const communityRiskRatio = 2

export interface GraphCount {
  count: number
  capped: boolean
}

export function cappedCount(
  rows: readonly unknown[] | undefined,
  limit = discoveryLimit,
): GraphCount {
  const count = rows?.length ?? 0

  return { count, capped: count >= limit }
}

export function orderQueue(patterns: readonly GraphPattern[]): GraphPattern[] {
  return [...patterns].sort((a, b) => {
    const aNew = a.stateId === patternStates.new ? 0 : 1
    const bNew = b.stateId === patternStates.new ? 0 : 1

    return aNew - bNew || b.score - a.score || a.id - b.id
  })
}

export interface GraphQueuePlace {
  index: number | null
  previous: GraphPattern | null
  next: GraphPattern | null
  nextUndecided: GraphPattern | null
}

export function queuePlace(
  queue: readonly GraphPattern[],
  patternId: number | null,
  lastIndex: number | null,
): GraphQueuePlace {
  const found = patternId === null ? -1 : queue.findIndex((item) => item.id === patternId)

  if (found >= 0) {
    return {
      index: found,
      previous: queue[found - 1] ?? null,
      next: queue[found + 1] ?? null,
      nextUndecided:
        queue.slice(found + 1).find((item) => item.stateId === patternStates.new) ??
        queue.slice(0, found).find((item) => item.stateId === patternStates.new) ??
        null,
    }
  }

  const slot = lastIndex === null ? 0 : Math.min(lastIndex, queue.length)
  const others = queue.filter((item) => item.id !== patternId)

  return {
    index: null,
    previous: queue[slot - 1] ?? null,
    next: queue[slot] ?? null,
    nextUndecided:
      queue.slice(slot).find((item) => item.stateId === patternStates.new) ??
      others.find((item) => item.stateId === patternStates.new) ??
      null,
  }
}

export function allowedDecisions(pattern: GraphPattern | null): number[] {
  if (!pattern || pattern.stateId === patternStates.cased) return []

  const allowed: number[] = [patternStates.cased]

  if (pattern.stateId === patternStates.new) allowed.push(patternStates.seen)
  if (pattern.stateId !== patternStates.dismissed) allowed.push(patternStates.dismissed)

  return allowed
}

function numericId(id: string | null): number | null {
  if (id === null || isCombo(id)) return null

  const numeric = Number(id)

  return Number.isSafeInteger(numeric) && numeric > 0 ? numeric : null
}

export interface GraphFindingsInput {
  guid: Ref<string>
  address: Ref<GraphAddress>
  enabled: Ref<boolean>
  canResolve: Ref<boolean>
}

export function useGraphFindings(input: GraphFindingsInput) {
  const { t } = useI18n()
  const route = useRoute()
  const router = useRouter()
  const toasts = useToasts()
  const queryClient = useQueryClient()

  const address = input.address
  const seeded = computed(() => address.value.seedKey !== '' && address.value.seedValue !== '')

  const patternLimit = ref(discoveryLimit)

  watch(
    () => [address.value.patternState, address.value.patternKind, address.value.patternDays],
    () => {
      patternLimit.value = discoveryLimit
    },
  )

  const discovery = useGraphDiscoveryQueries({
    enabled: input.enabled,
    patternState: computed(() => address.value.patternState),
    patternKind: computed(() => address.value.patternKind),
    patternDays: computed(() => address.value.patternDays),
    patternLimit,
  })

  const patternCount = computed<GraphCount | null>(() =>
    discovery.patterns.data.value
      ? cappedCount(discovery.patterns.data.value, patternLimit.value)
      : null,
  )

  const canShowMore = computed(
    () => (patternCount.value?.capped ?? false) && patternLimit.value < maximumPatternLimit,
  )

  function showMore(): void {
    patternLimit.value = Math.min(patternLimit.value * 2, maximumPatternLimit)
  }

  const explorations = useQuery({
    queryKey: queryKeys.graphExplorations(),
    queryFn: () => graphApi.explorations(),
    enabled: input.enabled,
    staleTime: 30_000,
    retry: false,
  })

  const mine = computed<GraphExploration[]>(() =>
    (explorations.data.value ?? [])
      .filter((exploration) => exploration.graphRegistryGuid === input.guid.value)
      .sort((a, b) => (a.name ?? '').localeCompare(b.name ?? '')),
  )

  const queue = computed(() => orderQueue(discovery.patterns.data.value ?? []))

  const patternId = computed(() => numericId(address.value.pattern))
  const communityId = computed(() => numericId(address.value.community))
  const selectedId = computed(() => numericId(address.value.selected))

  const pattern = useQuery({
    queryKey: computed(() => queryKeys.graphPattern(patternId.value ?? 0)),
    queryFn: () => graphApi.pattern(patternId.value ?? 0),
    enabled: computed(() => input.enabled.value && patternId.value !== null),
    staleTime: 60_000,
    retry: false,
  })

  const community = useQuery({
    queryKey: computed(() => queryKeys.graphCommunity(communityId.value ?? 0)),
    queryFn: () => graphApi.community(communityId.value ?? 0),
    enabled: computed(() => input.enabled.value && communityId.value !== null),
    staleTime: 60_000,
    retry: false,
  })

  const selected = useQuery({
    queryKey: computed(() => queryKeys.graphNode(selectedId.value ?? 0)),
    queryFn: ({ signal }) => graphApi.node({ nodeId: selectedId.value ?? 0 }, signal),
    enabled: computed(() => input.enabled.value && seeded.value && selectedId.value !== null),
    staleTime: 30_000,
    retry: false,
  })

  const activePattern = computed<GraphPattern | null>(() => {
    if (patternId.value === null) return null

    return pattern.data.value ?? queue.value.find((item) => item.id === patternId.value) ?? null
  })

  const activeCommunity = computed<GraphCommunity | null>(() =>
    communityId.value === null ? null : (community.data.value ?? null),
  )

  const selectedNode = computed<GraphNode | null>(() =>
    selectedId.value === null ? null : (selected.data.value?.node ?? null),
  )

  const lastIndex = ref<number | null>(null)
  const place = computed(() => queuePlace(queue.value, patternId.value, lastIndex.value))

  watch(
    () => place.value.index,
    (index) => {
      if (index !== null) lastIndex.value = index
    },
    { immediate: true },
  )

  const decidedId = ref<number | null>(null)

  watch(patternId, (id) => {
    if (id !== decidedId.value) decidedId.value = null
  })

  const justDecided = computed(
    () => decidedId.value !== null && decidedId.value === patternId.value,
  )

  const decideTarget = shallowRef<{ pattern: GraphPattern; stateId: number | null } | null>(null)
  const hubTarget = shallowRef<GraphNode | null>(null)
  const removeTarget = shallowRef<GraphExploration | null>(null)
  const saveOpen = ref(false)
  const decideProblem = ref('')
  const overrideProblem = ref('')
  const saveProblem = ref('')
  const refused = (error: unknown): string => refusalText(error, t('caseDetail.decide.refused'))

  watch(decideTarget, () => {
    decideProblem.value = ''
  })

  watch(hubTarget, () => {
    overrideProblem.value = ''
  })

  watch(saveOpen, () => {
    saveProblem.value = ''
  })
  const inspectorHost = shallowRef<HTMLElement | null>(null)

  function write(next: GraphAddress): void {
    void router.replace({ query: mergeGraphAddress(route.query, next) })
  }

  function reseed(seedKey: string, seedValue: string, extra: Partial<GraphAddress> = {}): void {
    const next: GraphAddress = {
      ...address.value,
      registry: input.guid.value,
      seedKey,
      seedValue,
      selected: null,
      expanded: [],
      cursor: null,
      pathsTo: null,
      pattern: null,
      community: null,
      ...extra,
    }

    void router.push({ query: mergeGraphAddress(route.query, next) })
  }

  const findingsRoute = computed<RouteLocationRaw>(() => ({
    name: 'graphView',
    params: { guid: input.guid.value },
    query: mergeGraphAddress(
      {},
      {
        ...defaultGraphAddress,
        tab: address.value.tab,
        patternState: address.value.patternState,
        patternKind: address.value.patternKind,
        patternDays: address.value.patternDays,
      },
    ),
  }))

  function toFindings(): void {
    void router.push(findingsRoute.value)
  }

  function setTab(tab: GraphFindingsTab): void {
    write({ ...address.value, tab })
  }

  function setPatternState(patternState: number | null): void {
    write({ ...address.value, patternState })
  }

  function setPatternDays(patternDays: number): void {
    write({ ...address.value, patternDays })
  }

  function clearPatternFilters(): void {
    write({
      ...address.value,
      patternState: defaultGraphAddress.patternState,
      patternKind: defaultGraphAddress.patternKind,
      patternDays: defaultGraphAddress.patternDays,
    })
  }

  function setPatternKind(patternKind: number | null): void {
    write({ ...address.value, patternKind })
  }

  function openPattern(target: GraphPattern): void {
    const anchor = target.anchor ?? target.members[0]?.node ?? null

    if (!anchor?.key || !anchor.value) {
      toasts.error(t('graph.findings.noAnchor'))

      return
    }

    reseed(anchor.key, anchor.value, { pattern: String(target.id), selected: String(anchor.id) })
  }

  async function openCommunity(target: GraphCommunity | number): Promise<void> {
    const id = typeof target === 'number' ? target : target.id

    try {
      const full =
        typeof target !== 'number' && target.members.length > 0
          ? target
          : await graphApi.community(id)
      const member = full.members[0]

      if (!member?.key || !member.value) {
        toasts.error(t('graph.findings.noMembers'))

        return
      }

      reseed(member.key, member.value, { community: String(id), selected: String(member.id) })
    } catch (error) {
      toasts.apiError(error)
    }
  }

  function openNode(node: GraphNode): void {
    if (node.key && node.value) reseed(node.key, node.value, { selected: String(node.id) })
  }

  function restore(exploration: GraphExploration): void {
    const restored = parseGraphAddressText(exploration.address ?? '')

    write({ ...restored, registry: input.guid.value })
  }

  const decide = useMutation({
    mutationFn: (change: { pattern: GraphPattern; stateId: number; caseId: number | null }) =>
      graphApi.patternDecide(change.pattern.id, {
        stateId: change.stateId,
        caseId: change.caseId ?? undefined,
      }),
    onSuccess: async (_result, change) => {
      decideTarget.value = null
      if (patternId.value === change.pattern.id) decidedId.value = change.pattern.id
      await queryClient.invalidateQueries({ queryKey: ['graph', 'patterns'] })
      await queryClient.invalidateQueries({ queryKey: ['graph', 'pattern'] })
      await queryClient.invalidateQueries({ queryKey: ['graph', 'node'] })
      toasts.success(t('graph.findings.decided'))
    },
    onMutate: () => {
      decideProblem.value = ''
    },
    onError: (error) => {
      toasts.apiError(error)
      decideProblem.value = refused(error)
    },
  })

  const override = useMutation({
    mutationFn: (change: { node: GraphNode; overrideId: number }) =>
      graphApi.hubOverride({ nodeId: change.node.id, overrideId: change.overrideId }),
    onSuccess: async () => {
      hubTarget.value = null
      await queryClient.invalidateQueries({ queryKey: queryKeys.graphHubs() })
      await queryClient.invalidateQueries({ queryKey: ['graph', 'render'] })
      await queryClient.invalidateQueries({ queryKey: ['graph', 'node'] })
      toasts.success(t('graph.findings.overridden'))
    },
    onMutate: () => {
      overrideProblem.value = ''
    },
    onError: (error) => {
      toasts.apiError(error)
      overrideProblem.value = refused(error)
    },
  })

  const save = useMutation({
    mutationFn: (name: string) =>
      graphApi.saveExploration({
        id: 0,
        name,
        graphRegistryGuid: input.guid.value,
        address: graphAddressText({ ...address.value, registry: input.guid.value }),
        pinned: null,
      }),
    onSuccess: async () => {
      saveOpen.value = false
      await queryClient.invalidateQueries({ queryKey: queryKeys.graphExplorations() })
      toasts.success(t('graph.findings.saved'))
    },
    onMutate: () => {
      saveProblem.value = ''
    },
    onError: (error) => {
      toasts.apiError(error)
      saveProblem.value = refused(error)
    },
  })

  const remove = useMutation({
    mutationFn: (id: number) => graphApi.deleteExploration(id),
    onSuccess: async () => {
      removeTarget.value = null
      await queryClient.invalidateQueries({ queryKey: queryKeys.graphExplorations() })
      toasts.success(t('graph.findings.removed'))
    },
    onError: (error) => toasts.apiError(error),
  })

  function askDecide(target: GraphPattern, stateId: number | null = null): void {
    decideTarget.value = { pattern: target, stateId }
  }

  function askHub(node: GraphNode): void {
    hubTarget.value = node
  }

  function refresh(): void {
    void queryClient.invalidateQueries({ queryKey: ['graph', 'patterns'] })
    void queryClient.invalidateQueries({ queryKey: ['graph', 'communities'] })
    void queryClient.invalidateQueries({ queryKey: queryKeys.graphHubs() })
    void queryClient.invalidateQueries({ queryKey: queryKeys.graphExplorations() })
  }

  const refreshing = computed(
    () =>
      discovery.patterns.isFetching.value ||
      discovery.toReview.isFetching.value ||
      discovery.communities.isFetching.value ||
      discovery.hubs.isFetching.value ||
      explorations.isFetching.value,
  )

  const atRisk = computed(() =>
    (discovery.communities.data.value ?? []).filter(
      (item) => item.tenantRateRatio !== null && item.tenantRateRatio >= communityRiskRatio,
    ),
  )

  return {
    guid: input.guid,
    address,
    canResolve: input.canResolve,
    seeded,
    patterns: discovery.patterns,
    toReview: discovery.toReview,
    communities: discovery.communities,
    hubs: discovery.hubs,
    explorations,
    mine,
    atRisk,
    queue,
    place,
    activePattern,
    activeCommunity,
    selectedNode,
    justDecided,
    decideTarget,
    hubTarget,
    removeTarget,
    saveOpen,
    decideProblem,
    overrideProblem,
    saveProblem,
    inspectorHost,
    findingsRoute,
    decide,
    override,
    save,
    remove,
    refreshing,
    reseed,
    toFindings,
    setTab,
    setPatternState,
    setPatternDays,
    clearPatternFilters,
    patternCount,
    canShowMore,
    showMore,
    setPatternKind,
    openPattern,
    openCommunity,
    openNode,
    restore,
    askDecide,
    askHub,
    refresh,
  }
}

export type GraphFindings = ReturnType<typeof useGraphFindings>

const findingsKey: InjectionKey<GraphFindings> = Symbol('graphFindings')

export function provideGraphFindings(findings: GraphFindings): void {
  provide(findingsKey, findings)
}

export function injectGraphFindings(): GraphFindings {
  const findings = inject(findingsKey)

  if (!findings) throw new Error('Graph findings are not provided')

  return findings
}
