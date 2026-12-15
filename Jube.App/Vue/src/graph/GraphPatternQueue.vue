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
import EmptyState from '../components/EmptyState.vue'
import GraphPatternCard from './GraphPatternCard.vue'
import { patternKinds } from './patternKinds'
import { patternDayChoices } from './address'
import { patternStates } from './state'
import type { GraphPattern } from './types'

const props = withDefaults(
  defineProps<{
    patterns?: GraphPattern[]
    pending?: boolean
    failed?: boolean
    state: number | null
    kind: number | null
    days?: number
    canShowMore?: boolean
    fetching?: boolean
    canResolve?: boolean
    busy?: boolean
  }>(),
  {
    patterns: undefined,
    pending: false,
    failed: false,
    days: 0,
    canShowMore: false,
    fetching: false,
    canResolve: false,
    busy: false,
  },
)

const emit = defineEmits<{
  'update:state': [stateId: number | null]
  'update:kind': [kindId: number | null]
  'update:days': [days: number]
  more: []
  clear: []
  investigate: [pattern: GraphPattern]
  decide: [pattern: GraphPattern]
  retry: []
}>()

const { t } = useI18n()

const stateChoices = computed(() => [
  { id: patternStates.new, key: 'new', label: t('graph.pattern.state.new') },
  { id: patternStates.seen, key: 'seen', label: t('graph.pattern.state.seen') },
  { id: patternStates.dismissed, key: 'dismissed', label: t('graph.pattern.state.dismissed') },
  { id: patternStates.cased, key: 'cased', label: t('graph.pattern.state.cased') },
])

const filtered = computed(() => props.state !== patternStates.new || props.kind !== null)

function onKind(event: Event): void {
  const value = (event.target as HTMLSelectElement).value

  emit('update:kind', value === '' ? null : Number(value))
}

function onDays(event: Event): void {
  emit('update:days', Number((event.target as HTMLSelectElement).value))
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-3" data-testid="graph-pattern-queue">
    <div class="flex min-w-0 flex-wrap items-center gap-x-4 gap-y-2">
      <div class="flex min-w-0 flex-wrap items-center gap-2">
        <span class="text-xs text-base-content/70">{{ t('graph.findings.filter.state') }}</span>
        <div class="join" role="group" :aria-label="t('graph.findings.filter.state')">
          <button
            type="button"
            class="btn btn-sm join-item"
            :class="state === null ? 'btn-active' : ''"
            :aria-pressed="state === null"
            data-testid="graph-pattern-state-all"
            @click="emit('update:state', null)"
          >
            {{ t('graph.findings.filter.allStates') }}
          </button>
          <button
            v-for="choice in stateChoices"
            :key="choice.id"
            type="button"
            class="btn btn-sm join-item"
            :class="state === choice.id ? 'btn-active' : ''"
            :aria-pressed="state === choice.id"
            :data-testid="`graph-pattern-state-${choice.key}`"
            @click="emit('update:state', choice.id)"
          >
            {{ choice.label }}
          </button>
        </div>
      </div>
      <label class="flex min-w-0 items-center gap-2 text-xs">
        <span class="text-base-content/70">{{ t('graph.findings.filter.kind') }}</span>
        <select
          class="select select-sm w-auto"
          :value="kind === null ? '' : String(kind)"
          data-testid="graph-pattern-kind"
          @change="onKind"
        >
          <option value="">{{ t('graph.findings.filter.allKinds') }}</option>
          <option v-for="entry in patternKinds" :key="entry.id" :value="String(entry.id)">
            {{ t(entry.nameKey) }}
          </option>
        </select>
      </label>
      <label
        v-if="state !== patternStates.new"
        key="period"
        class="flex min-w-0 items-center gap-2 text-xs"
      >
        <span class="text-base-content/70">{{ t('graph.findings.filter.period') }}</span>
        <select
          class="select select-sm w-auto"
          :value="String(days)"
          data-testid="graph-pattern-days"
          @change="onDays"
        >
          <option v-for="choice in patternDayChoices" :key="choice" :value="String(choice)">
            {{
              choice === 0
                ? t('graph.findings.filter.anyTime')
                : t('graph.findings.filter.periodDays', { count: choice })
            }}
          </option>
        </select>
      </label>
    </div>

    <div
      v-if="pending && !patterns"
      key="loading"
      class="grid min-w-0 gap-3 @3xl:grid-cols-2 @6xl:grid-cols-3"
      role="status"
      data-testid="graph-patterns-loading"
    >
      <span class="sr-only">{{ t('graph.findings.loading') }}</span>
      <div v-for="index in 3" :key="index" class="skeleton h-44 w-full" aria-hidden="true"></div>
    </div>

    <div
      v-else-if="failed && !patterns"
      key="failed"
      role="alert"
      class="alert alert-error alert-soft text-sm"
      data-testid="graph-patterns-failed"
    >
      <span>{{ t('graph.findings.patternsFailed') }}</span>
      <button
        type="button"
        class="btn btn-sm"
        data-testid="graph-patterns-retry"
        @click="emit('retry')"
      >
        {{ t('graph.findings.retry') }}
      </button>
    </div>

    <div
      v-else-if="!patterns || patterns.length === 0"
      key="empty"
      class="flex flex-col items-center"
      data-testid="graph-patterns-empty"
    >
      <EmptyState>
        {{ filtered ? t('graph.findings.patternsNoMatch') : t('graph.findings.patternsEmpty') }}
      </EmptyState>
      <button
        v-if="filtered"
        key="clear"
        type="button"
        class="btn btn-sm"
        data-testid="graph-patterns-clear"
        @click="emit('clear')"
      >
        {{ t('graph.findings.filter.clear') }}
      </button>
    </div>

    <ul
      v-else
      key="list"
      class="grid min-w-0 gap-3 @3xl:grid-cols-2 @6xl:grid-cols-3"
      data-testid="graph-patterns"
    >
      <li v-for="pattern in patterns" :key="pattern.id" class="flex min-w-0">
        <GraphPatternCard
          class="w-full"
          :pattern="pattern"
          :can-resolve="canResolve"
          :busy="busy"
          @investigate="emit('investigate', $event)"
          @decide="emit('decide', $event)"
        />
      </li>
    </ul>

    <button
      v-if="canShowMore && patterns && patterns.length > 0"
      key="more"
      type="button"
      class="btn btn-sm self-center"
      :disabled="fetching"
      data-testid="graph-patterns-more"
      @click="emit('more')"
    >
      {{ t('graph.findings.showMore') }}
    </button>
  </section>
</template>
