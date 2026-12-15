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
import { RouterLink } from 'vue-router'
import { ChevronLeft, ChevronRight, Inbox, Search, Users } from 'lucide-vue-next'
import { useFormat } from '../composables/useFormat'
import { patternKind, unknownPatternIcon } from './patternKinds'
import { patternStateKey } from './state'
import type { GraphCommunity, GraphPattern } from './types'
import { communityRiskRatio, type GraphCount } from './useGraphFindings'

const props = withDefaults(
  defineProps<{
    pattern: GraphPattern | null
    community: GraphCommunity | null
    seedKey: string
    seedValue: string
    index?: number | null
    total?: GraphCount | null
    hasPrevious?: boolean
    hasNext?: boolean
    decided?: boolean
  }>(),
  { index: null, total: null, hasPrevious: false, hasNext: false, decided: false },
)

const emit = defineEmits<{ previous: []; next: []; findings: [] }>()

const { t } = useI18n()
const { fixed, number, dateTime } = useFormat()

const kind = computed(() => (props.pattern ? patternKind(props.pattern.kindId) : null))

const subject = computed(() => {
  if (props.pattern) return t('graph.band.subject.pattern')

  return props.community ? t('graph.band.subject.community') : t('graph.band.subject.entity')
})

const icon = computed(() => {
  if (props.pattern) return kind.value?.icon ?? unknownPatternIcon

  return props.community ? Users : Search
})

const name = computed(() => {
  if (props.pattern) return kind.value ? t(kind.value.nameKey) : (props.pattern.kind ?? '')
  if (props.community)
    return props.community.label ?? t('graph.band.communityName', { id: props.community.id })

  return ''
})

const state = computed(() => (props.pattern ? patternStateKey(props.pattern.stateId) : null))

const stateTone: Record<'new' | 'seen' | 'dismissed' | 'cased', string> = {
  new: 'status-warning',
  seen: 'status-info',
  dismissed: 'status-neutral',
  cased: 'status-success',
}

const stateLabels = computed<Record<'new' | 'seen' | 'dismissed' | 'cased', string>>(() => ({
  new: t('graph.pattern.state.new'),
  seen: t('graph.pattern.state.seen'),
  dismissed: t('graph.pattern.state.dismissed'),
  cased: t('graph.pattern.state.cased'),
}))

const demanded = computed(() => {
  if (props.pattern) {
    if (props.decided)
      return props.hasNext ? t('graph.band.demand.decidedNext') : t('graph.band.demand.decidedLast')
    if (state.value === 'seen') return t('graph.band.demand.seen')
    if (state.value === 'dismissed') return t('graph.band.demand.dismissed')
    if (state.value === 'cased')
      return t('graph.band.demand.cased', { id: props.pattern.caseId ?? '' })

    return t('graph.band.demand.new')
  }

  return props.community ? t('graph.band.demand.community') : t('graph.band.demand.entity')
})

const position = computed(() => {
  if (!props.total || props.total.count === 0) return ''

  const total = props.total.capped
    ? t('graph.findings.capped', { count: number(props.total.count) })
    : number(props.total.count)

  return props.index === null
    ? t('graph.band.queue', { total })
    : t('graph.band.position', { position: number(props.index + 1), total })
})

const atRisk = computed(
  () =>
    props.community !== null &&
    props.community.tenantRateRatio !== null &&
    props.community.tenantRateRatio >= communityRiskRatio,
)
</script>

<template>
  <section
    class="flex min-w-0 flex-col gap-2 border-b border-base-300 pb-3 outline-none"
    tabindex="-1"
    :aria-label="t('graph.band.label')"
    data-testid="graph-context-band"
  >
    <div class="flex min-w-0 flex-wrap items-center gap-x-4 gap-y-1">
      <span class="flex min-w-0 items-center gap-2">
        <span
          class="grid size-8 shrink-0 place-items-center rounded-field bg-base-200"
          aria-hidden="true"
        >
          <component :is="icon" class="size-4" />
        </span>
        <span class="flex min-w-0 flex-col">
          <span class="text-xs text-base-content/70" data-testid="graph-band-subject">{{
            subject
          }}</span>
          <span class="flex min-w-0 flex-wrap items-baseline gap-x-2 text-sm font-semibold">
            <span v-if="name" key="name" dir="auto" data-testid="graph-band-name">{{ name }}</span>
            <span class="font-normal text-base-content/70">{{
              pattern?.anchor?.key ?? seedKey
            }}</span>
            <span dir="ltr" class="font-mono break-all" data-testid="graph-band-anchor">{{
              pattern?.anchor?.value ?? seedValue
            }}</span>
          </span>
        </span>
      </span>

      <span
        v-if="state"
        key="state"
        class="flex items-center gap-1.5 text-xs font-medium"
        data-testid="graph-band-state"
      >
        <span class="status" :class="stateTone[state]" aria-hidden="true"></span>
        {{ stateLabels[state] }}
      </span>

      <dl
        v-if="pattern"
        key="patternFacts"
        class="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs"
      >
        <div class="flex items-baseline gap-1">
          <dt class="text-base-content/70">{{ t('graph.findings.pattern.score') }}</dt>
          <dd class="font-mono tabular-nums">{{ fixed(pattern.score) }}</dd>
        </div>
        <div class="flex items-baseline gap-1">
          <dt class="text-base-content/70">{{ t('graph.findings.pattern.members') }}</dt>
          <dd class="font-mono tabular-nums">{{ number(pattern.memberCount) }}</dd>
        </div>
        <div class="flex items-baseline gap-1">
          <dt class="text-base-content/70">{{ t('graph.findings.pattern.window') }}</dt>
          <dd class="font-mono tabular-nums">
            {{ dateTime(pattern.windowFrom) }}
            <span class="text-base-content/70">{{ t('graph.findings.pattern.to') }}</span>
            {{ dateTime(pattern.windowTo) }}
          </dd>
        </div>
      </dl>
      <dl
        v-else-if="community"
        key="communityFacts"
        class="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs"
      >
        <div class="flex items-baseline gap-1">
          <dt class="text-base-content/70">{{ t('graph.findings.community.size') }}</dt>
          <dd class="font-mono tabular-nums">{{ number(community.size) }}</dd>
        </div>
        <div class="flex items-baseline gap-1">
          <dt class="text-base-content/70">{{ t('graph.findings.community.confirmed') }}</dt>
          <dd class="font-mono tabular-nums">{{ number(community.confirmedCount) }}</dd>
        </div>
        <div
          v-if="community.tenantRateRatio !== null"
          key="ratio"
          class="flex items-baseline gap-1"
        >
          <dt class="text-base-content/70">{{ t('graph.findings.community.ratio') }}</dt>
          <dd class="font-mono tabular-nums" :class="atRisk ? 'font-semibold text-error' : ''">
            {{
              atRisk
                ? t('graph.findings.community.ratioAtRisk', {
                    ratio: fixed(community.tenantRateRatio, 1),
                  })
                : t('graph.findings.community.ratioValue', {
                    ratio: fixed(community.tenantRateRatio, 1),
                  })
            }}
          </dd>
        </div>
      </dl>
    </div>

    <div class="flex min-w-0 flex-wrap items-center gap-x-4 gap-y-2">
      <p class="min-w-0 flex-1 text-sm" role="status" data-testid="graph-band-demand">
        {{ demanded }}
      </p>

      <div
        v-if="pattern"
        key="queue"
        class="flex flex-wrap items-center gap-2"
        data-testid="graph-band-queue"
      >
        <span
          v-if="position"
          key="position"
          class="font-mono text-xs tabular-nums text-base-content/70"
          data-testid="graph-band-position"
          >{{ position }}</span
        >
        <button
          type="button"
          class="btn btn-sm"
          :disabled="!hasPrevious"
          data-testid="graph-band-previous"
          @click="emit('previous')"
        >
          <ChevronLeft class="size-4 rtl:rotate-180" aria-hidden="true" />
          {{ t('graph.band.previous') }}
        </button>
        <button
          type="button"
          class="btn btn-sm"
          :class="decided && hasNext ? 'btn-primary' : ''"
          :disabled="!hasNext"
          data-testid="graph-band-next"
          @click="emit('next')"
        >
          {{ decided ? t('graph.band.nextFinding') : t('graph.band.next') }}
          <ChevronRight class="size-4 rtl:rotate-180" aria-hidden="true" />
        </button>
        <button
          v-if="decided && !hasNext"
          key="findings"
          type="button"
          class="btn btn-sm btn-primary"
          data-testid="graph-band-findings"
          @click="emit('findings')"
        >
          <Inbox class="size-4" aria-hidden="true" />
          {{ t('graph.band.backToFindings') }}
        </button>
      </div>
      <RouterLink
        v-if="pattern && pattern.caseId !== null"
        key="case"
        :to="{ name: 'caseDetail', params: { caseId: pattern.caseId } }"
        class="link text-xs"
        data-testid="graph-band-case"
      >
        {{ t('graph.findings.pattern.inCase', { id: pattern.caseId }) }}
      </RouterLink>
    </div>
  </section>
</template>
