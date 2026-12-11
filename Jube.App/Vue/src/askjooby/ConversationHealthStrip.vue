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
import { duration, healthClass, tokens, type RunRow } from './askJoobyRunMonitorApi'
import { conversationHealth } from './conversationHealth'
import { levelClass } from './turnHealth'

const props = defineProps<{ turns: RunRow[] }>()

const { t } = useI18n()

const health = computed(() => conversationHealth(props.turns))

const states = computed(() =>
  health.value.states
    .map((entry) => `${entry.count} ${t(`askJoobyRuns.states.${entry.state}`)}`)
    .join(' · '),
)

const reliability = computed(() =>
  [
    ...(health.value.failedToolCalls > 0
      ? [t('askJoobyConversations.runs.failedCalls', { count: health.value.failedToolCalls })]
      : []),
    ...(health.value.repeatedToolCalls > 0
      ? [t('askJoobyConversations.runs.repeatedCalls', { count: health.value.repeatedToolCalls })]
      : []),
    ...(health.value.guardRejections > 0
      ? [t('askJoobyConversations.runs.guardRejections', { count: health.value.guardRejections })]
      : []),
  ].join(' · '),
)
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="conversation-health">
    <div class="grid w-full gap-3 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6">
      <StatCard
        :title="t('askJoobyRuns.col.turnHealth')"
        :help="t('askJoobyConversations.strip.healthHelp')"
        small
      >
        <span
          class="badge whitespace-nowrap"
          :class="levelClass(health.level)"
          data-testid="conversation-health-level"
          >{{ t(`turnHealth.levels.${health.level}`) }}</span
        >
        <template #more>
          <div class="stat-desc" data-testid="conversation-health-effort">
            {{ t(`turnHealth.efforts.${health.effort}`) }}
          </div>
        </template>
      </StatCard>
      <StatCard
        :title="t('askJoobyConversations.col.turns')"
        value-testid="conversation-health-turns"
        small
      >
        {{ health.turns }}
        <template #more>
          <div class="stat-desc whitespace-normal" data-testid="conversation-health-states">
            {{ states }}
          </div>
        </template>
      </StatCard>
      <StatCard
        :title="t('askJoobyRuns.col.tokens')"
        value-testid="conversation-health-tokens"
        small
      >
        {{ tokens(health.inputTokens) }} / {{ tokens(health.outputTokens) }} /
        {{ tokens(health.cachedInputTokens) }}
        <template #more>
          <div class="stat-desc whitespace-normal">
            {{ t('askJoobyConversations.strip.cachedShare', { percent: health.cachedPercent }) }}
          </div>
        </template>
      </StatCard>
      <StatCard :title="t('askJoobyRuns.col.cost')" value-testid="conversation-health-cost" small>
        {{ health.cost === null ? '—' : health.cost.toFixed(4) }}
      </StatCard>
      <StatCard
        :title="t('askJoobyRuns.col.duration')"
        value-testid="conversation-health-time"
        small
      >
        {{ duration(health.durationMs) }}
        <template #more>
          <div
            v-if="health.modelMs + health.toolMs > 0"
            class="stat-desc whitespace-normal"
            data-testid="conversation-health-split"
          >
            {{
              t('askJoobyConversations.runs.timeSplit', {
                model: duration(health.modelMs),
                tools: duration(health.toolMs),
              })
            }}
          </div>
        </template>
      </StatCard>
      <StatCard
        :title="t('turnHealth.meters.ToolCalls')"
        value-testid="conversation-health-calls"
        small
      >
        {{ health.toolCalls }}
        <template #more>
          <div
            class="stat-desc whitespace-normal"
            :class="reliability === '' ? '' : 'text-error'"
            data-testid="conversation-health-reliability"
          >
            {{ reliability === '' ? t('askJoobyConversations.strip.clean') : reliability }}
          </div>
        </template>
      </StatCard>
    </div>

    <ul
      v-if="health.badges.length > 0 || health.unaddressed > 0 || health.flagged > 0"
      class="flex flex-wrap items-center gap-2 text-sm"
      :aria-label="t('askJoobyRuns.col.health')"
      data-testid="conversation-health-badges"
    >
      <li v-for="badge in health.badges" :key="badge.flag" class="flex items-center gap-1">
        <span class="badge badge-sm whitespace-nowrap" :class="healthClass(badge.flag)">{{
          t(`askJoobyRuns.health.${badge.flag}`)
        }}</span>
        <span class="font-mono text-xs tabular-nums text-base-content/70">{{
          t('askJoobyConversations.strip.times', { count: badge.count })
        }}</span>
      </li>
      <li v-if="health.unaddressed > 0" key="unaddressed" class="text-base-content/80">
        {{ t('askJoobyConversations.strip.unaddressed', { count: health.unaddressed }) }}
      </li>
      <li v-if="health.flagged > 0" key="flagged" class="text-base-content/80">
        {{ t('askJoobyConversations.strip.flagged', { count: health.flagged }) }}
      </li>
    </ul>
  </div>
</template>
