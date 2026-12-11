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
import { Gavel, Search } from 'lucide-vue-next'
import { useFormat } from '../composables/useFormat'
import { patternKind, unknownPatternIcon } from './patternKinds'
import { patternStateKey, patternStates } from './state'
import type { GraphPattern } from './types'

const props = withDefaults(
  defineProps<{ pattern: GraphPattern; canResolve?: boolean; busy?: boolean }>(),
  { canResolve: false, busy: false },
)

const emit = defineEmits<{
  investigate: [pattern: GraphPattern]
  decide: [pattern: GraphPattern]
}>()

const { t } = useI18n()
const { fixed, number, dateTime } = useFormat()

const kind = computed(() => patternKind(props.pattern.kindId))
const name = computed(() => (kind.value ? t(kind.value.nameKey) : (props.pattern.kind ?? '')))
const state = computed(() => patternStateKey(props.pattern.stateId))
const isNew = computed(() => props.pattern.stateId === patternStates.new)
const decidable = computed(() => props.pattern.stateId !== patternStates.cased)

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
</script>

<template>
  <article
    class="card card-border card-sm min-w-0 border-base-300 bg-base-100"
    :aria-label="`${name} ${pattern.anchor?.value ?? ''}`"
    :data-testid="`graph-pattern-${pattern.id}`"
  >
    <div class="card-body gap-3">
      <header class="flex min-w-0 flex-wrap items-start gap-x-3 gap-y-1">
        <span
          class="grid size-8 shrink-0 place-items-center rounded-field bg-base-200"
          aria-hidden="true"
        >
          <component :is="kind?.icon ?? unknownPatternIcon" class="size-4" />
        </span>
        <div class="flex min-w-0 flex-1 flex-col">
          <h3 class="heading-title text-sm" data-testid="graph-pattern-name">{{ name }}</h3>
          <p v-if="pattern.anchor" key="anchor" class="flex flex-wrap gap-x-2 text-xs">
            <span class="text-base-content/70">{{ pattern.anchor.key }}</span>
            <span dir="ltr" class="font-mono font-semibold break-all">{{
              pattern.anchor.value
            }}</span>
          </p>
        </div>
        <span
          class="flex shrink-0 items-center gap-1.5 text-xs font-medium"
          data-testid="graph-pattern-state"
        >
          <span class="status" :class="stateTone[state]" aria-hidden="true"></span>
          {{ stateLabels[state] }}
        </span>
      </header>

      <dl class="grid grid-cols-3 gap-x-3 text-xs">
        <div class="flex min-w-0 flex-col">
          <dt class="text-base-content/70">{{ t('graph.findings.pattern.score') }}</dt>
          <dd class="font-mono tabular-nums">{{ fixed(pattern.score) }}</dd>
        </div>
        <div class="flex min-w-0 flex-col">
          <dt class="text-base-content/70">{{ t('graph.findings.pattern.members') }}</dt>
          <dd class="font-mono tabular-nums">{{ number(pattern.memberCount) }}</dd>
        </div>
        <div class="flex min-w-0 flex-col">
          <dt class="text-base-content/70">{{ t('graph.findings.pattern.window') }}</dt>
          <dd class="font-mono tabular-nums">
            {{ dateTime(pattern.windowFrom) }}
            <span class="text-base-content/70">{{ t('graph.findings.pattern.to') }}</span>
            {{ dateTime(pattern.windowTo) }}
          </dd>
        </div>
      </dl>

      <p v-if="kind" key="meaning" class="text-xs" data-testid="graph-pattern-meaning">
        {{ t(kind.meaningKey) }}
      </p>
      <p
        v-if="pattern.sentence && !kind"
        key="sentence"
        dir="auto"
        class="text-xs text-base-content/70"
        data-testid="graph-pattern-sentence"
      >
        {{ pattern.sentence }}
      </p>

      <div class="card-actions items-center">
        <button
          type="button"
          class="btn btn-sm"
          :class="isNew ? 'btn-primary' : ''"
          :data-testid="`graph-pattern-investigate-${pattern.id}`"
          @click="emit('investigate', pattern)"
        >
          <Search class="size-4" aria-hidden="true" />
          {{ t('graph.findings.pattern.investigate') }}
        </button>
        <button
          v-if="canResolve && decidable"
          key="decide"
          type="button"
          class="btn btn-sm"
          :disabled="busy"
          :data-testid="`graph-pattern-decide-${pattern.id}`"
          @click="emit('decide', pattern)"
        >
          <Gavel class="size-4" aria-hidden="true" />
          {{ t('graph.findings.pattern.decide') }}
        </button>
        <RouterLink
          v-if="pattern.caseId !== null"
          key="case"
          :to="{ name: 'caseDetail', params: { caseId: pattern.caseId } }"
          class="link ms-auto text-xs"
          :data-testid="`graph-pattern-case-link-${pattern.id}`"
        >
          {{ t('graph.findings.pattern.inCase', { id: pattern.caseId }) }}
        </RouterLink>
      </div>
    </div>
  </article>
</template>
