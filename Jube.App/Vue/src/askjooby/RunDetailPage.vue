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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRoute } from 'vue-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import {
  Activity,
  Bot,
  HeartPulse,
  ListTree,
  MessageSquareText,
  Network,
  Route,
  Send,
  ShieldAlert,
  SlidersHorizontal,
  Square,
} from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useToasts } from '../stores/toasts'
import { useBeatBack } from '../story/beatBack'
import RunPathView from './RunPathView.vue'
import TurnHealthPanel from './TurnHealthPanel.vue'
import { levelClass } from './turnHealth'
import {
  alignmentClass,
  buildTree,
  callStatusKeys,
  duration,
  flattenTree,
  healthClass,
  nodeStateKeys,
  runEventKind,
  runEventKindNames,
  runKey,
  runMonitorApi,
  runsPermissions,
  runStateIds,
  runStateNames,
  stateClass,
  tokens,
  type RunEvent,
  type RunToolCall,
} from './askJoobyRunMonitorApi'
import ApiAlert from '../components/ApiAlert.vue'
import BackLink from '../components/BackLink.vue'

const props = defineProps<{ rootRunId?: number; hosted?: boolean }>()

const emit = defineEmits<{ back: [] }>()

const { t, locale } = useI18n()
const route = useRoute()

useBeatBack(() =>
  props.hosted
    ? { label: t('askJoobyRuns.title'), testid: 'run-story-back', run: () => emit('back') }
    : undefined,
)
const toasts = useToasts()
const queryClient = useQueryClient()
const me = useQuery(meQueryOptions)

const rootRunId = computed(() => props.rootRunId ?? Number(route.params.rootRunId))
const allowed = computed(() =>
  runsPermissions.some((permission) => hasPermission(me.data.value, permission)),
)

const loaded = useQuery({
  queryKey: computed(() => runKey(rootRunId.value)),
  queryFn: () => runMonitorApi.get(rootRunId.value),
  enabled: computed(
    () => allowed.value && Number.isInteger(rootRunId.value) && rootRunId.value > 0,
  ),
  refetchInterval: (query) =>
    query.state.data?.summary.stateId === runStateIds.Live ? 3000 : false,
  retry: false,
})

const tabs = ['path', 'tools', 'models', 'health', 'events'] as const

const tab = ref<(typeof tabs)[number]>('path')
const selected = ref<number | null>(null)
const full = ref<Record<number, RunToolCall>>({})

const detail = computed(() => loaded.data.value)
const nodes = computed(() => flattenTree(buildTree(detail.value?.nodes ?? [])))
const current = computed(
  () => nodes.value.find((node) => node.runId === selected.value) ?? nodes.value[0],
)
const calls = computed(() =>
  (detail.value?.toolCalls ?? []).filter(
    (call) => selected.value === null || call.runId === selected.value,
  ),
)
const models = computed(() =>
  (detail.value?.modelCalls ?? []).filter(
    (call) => selected.value === null || call.runId === selected.value,
  ),
)

const fetchFull = useMutation({
  mutationFn: (id: number) => runMonitorApi.toolCall(rootRunId.value, id),
  onSuccess: (call) => {
    full.value = { ...full.value, [call.id]: call }
  },
  onError: (error) => toasts.apiError(error),
})

const confirming = ref(false)
const steerText = ref('')
const live = computed(() => detail.value?.summary.stateId === runStateIds.Live)
const stopping = computed(() => detail.value?.summary.stopRequestedDate != null)

function refresh(): void {
  void queryClient.invalidateQueries({ queryKey: runKey(rootRunId.value) })
}

const stopTurn = useMutation({
  mutationFn: () => runMonitorApi.stop(rootRunId.value),
  onSuccess: (result) => {
    confirming.value = false
    toasts.success(t(`askJoobyRuns.control.result.${result.outcome}`))
    refresh()
  },
  onError: (error) => toasts.apiError(error),
})

const steerTurn = useMutation({
  mutationFn: (text: string) => runMonitorApi.steer(rootRunId.value, text),
  onSuccess: (result) => {
    steerText.value = ''
    toasts.success(
      t(
        `askJoobyRuns.control.result.${result.outcome === 'Accepted' ? 'steered' : result.outcome}`,
      ),
    )
    refresh()
  },
  onError: (error) => toasts.apiError(error),
})

function sendSteer(): void {
  const text = steerText.value.trim()

  if (text !== '') steerTurn.mutate(text)
}

function select(runId: number): void {
  selected.value = selected.value === runId ? null : runId
}

function shown(call: RunToolCall): RunToolCall {
  return full.value[call.id] ?? call
}

function eventNote(event: RunEvent): string {
  try {
    const detail = JSON.parse(event.detail ?? '{}') as {
      reason?: string
      messages?: number
      kept?: number
      timeoutSeconds?: number
      signals?: string[]
      action?: string
      addresses?: string
      unaddressedSteps?: number[]
      fromRunId?: number
      stopReason?: string
      planSteps?: number
      messageId?: number
    }

    if (event.kindId === runEventKind.onTaskVerdict) {
      const verdict = t('askJoobyRuns.events.onTaskNote', {
        verdict: t(`askJoobyRuns.events.onTaskVerdicts.${detail.addresses ?? 'Yes'}`),
      })

      return detail.unaddressedSteps?.length
        ? `${verdict} ${t('askJoobyRuns.events.unaddressedNote', { steps: detail.unaddressedSteps.join(', ') })}`
        : verdict
    }

    if (event.kindId === runEventKind.userFlag) {
      return t('askJoobyRuns.events.flagNote', { messageId: detail.messageId ?? '' })
    }

    if (event.kindId === runEventKind.resume) {
      return t('askJoobyRuns.events.resumeNote', {
        from: detail.fromRunId ?? '',
        reason: detail.stopReason ?? '',
        steps: detail.planSteps ?? 0,
      })
    }

    if (event.kindId === runEventKind.softSteer) {
      return detail.reason
        ? t('askJoobyRuns.events.softSteerNote', {
            reason: t(`askJoobyRuns.stopReasons.${detail.reason}`).toLowerCase(),
          })
        : ''
    }

    if (event.kindId === runEventKind.driftDetected) {
      const signals = (detail.signals ?? [])
        .map((signal) => t(`askJoobyRuns.events.driftSignals.${signal}`))
        .join(', ')

      return t('askJoobyRuns.events.driftNote', {
        signals,
        action: t(`askJoobyRuns.events.driftActions.${detail.action ?? 'Observed'}`),
      })
    }

    if (event.kindId === runEventKind.driftSteer) {
      const signals = (detail.signals ?? [])
        .map((signal) => t(`askJoobyRuns.events.driftSignals.${signal}`))
        .join(', ')

      return t('askJoobyRuns.events.driftNote', {
        signals,
        action: t('askJoobyRuns.events.driftActions.Steer'),
      })
    }

    if (event.kindId !== runEventKind.compacted && event.kindId !== runEventKind.compactionFailed)
      return ''

    return event.kindId === runEventKind.compacted
      ? t('askJoobyRuns.events.compactedNote', {
          messages: detail.messages ?? 0,
          kept: detail.kept ?? 0,
        })
      : t(`askJoobyRuns.events.failureReasons.${detail.reason ?? 'Error'}`, {
          seconds: detail.timeoutSeconds ?? 0,
        })
  } catch {
    return ''
  }
}

function when(value: string | null): string {
  if (value === null) return ''

  const date = new Date(value.endsWith('Z') ? value : `${value}Z`)

  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat(locale.value, { dateStyle: 'medium', timeStyle: 'medium' }).format(
        date,
      )
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobyRun-page">
    <h1 v-if="!hosted" key="title" class="flex items-center gap-2 text-lg font-semibold">
      <ListTree class="size-4" aria-hidden="true" />
      {{ t('askJoobyRuns.detail.title', { id: rootRunId }) }}
      <FieldHelp :label="t('askJoobyRuns.title')" :text="t('askJoobyRuns.detail.hint')" />
    </h1>

    <div v-if="!hosted" key="back">
      <BackLink :to="{ name: 'adminAskJoobyRuns' }" data-testid="run-back">{{
        t('askJoobyRuns.detail.back')
      }}</BackLink>
    </div>

    <div
      v-if="me.isSuccess.value && !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="run-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('askJoobyRuns.denied') }}</span>
    </div>

    <ApiAlert v-else-if="loaded.isError.value" key="failed" data-testid="run-failed">
      {{ t('askJoobyRuns.detail.failed') }}
    </ApiAlert>

    <div
      v-else-if="me.isPending.value || loaded.isLoading.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="run-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-24 w-full"></div>
      <div class="skeleton h-64 w-full"></div>
    </div>

    <div v-else-if="detail" key="detail" class="flex min-w-0 flex-col gap-4">
      <div class="grid w-full gap-3 sm:grid-cols-2 xl:grid-cols-5">
        <StatCard :title="t('askJoobyRuns.col.state')" small>
          <span class="badge whitespace-nowrap" :class="stateClass(detail.summary.stateId)">{{
            t(`askJoobyRuns.states.${runStateNames[detail.summary.stateId]}`)
          }}</span>
          <template #more>
            <div
              v-if="detail.summary.stopReason && detail.summary.stateId !== runStateIds.Completed"
              class="stat-desc"
              data-testid="run-stop-reason"
            >
              {{ t(`askJoobyRuns.stopReasons.${detail.summary.stopReason}`) }}
            </div>
          </template>
        </StatCard>
        <StatCard :title="t('askJoobyRuns.col.duration')" small>
          {{ duration(detail.summary.durationMs) }}
        </StatCard>
        <StatCard :title="t('askJoobyRuns.col.tokens')" value-testid="run-tokens" small>
          {{ tokens(detail.summary.inputTokens) }} / {{ tokens(detail.summary.outputTokens) }} /
          {{ tokens(detail.summary.cachedInputTokens) }}
        </StatCard>
        <StatCard v-if="detail.summary.cost !== null" :title="t('askJoobyRuns.col.cost')" small>
          {{ detail.summary.cost.toFixed(4) }}
        </StatCard>
        <StatCard :title="t('askJoobyRuns.col.turnHealth')" small>
          <span class="badge whitespace-nowrap" :class="levelClass(detail.turnHealth.level)">{{
            t(`turnHealth.levels.${detail.turnHealth.level}`)
          }}</span>
          <template #more>
            <div class="stat-desc">{{ t(`turnHealth.efforts.${detail.turnHealth.effort}`) }}</div>
          </template>
        </StatCard>
      </div>

      <PanelCard :title="t('askJoobyRuns.col.ask')" :level="2" data-testid="run-summary">
        <template #icon>
          <MessageSquareText class="size-4" />
        </template>
        <p class="text-sm" dir="auto">{{ detail.summary.ask }}</p>
        <dl class="grid grid-cols-[max-content_1fr] gap-x-4 gap-y-1 text-sm">
          <dt class="text-secondary">{{ t('askJoobyRuns.col.started') }}</dt>
          <dd>{{ when(detail.summary.createdDate) }}</dd>
          <dt class="text-secondary">{{ t('askJoobyRuns.filters.user') }}</dt>
          <dd>{{ detail.summary.createdUser }}</dd>
          <template v-if="detail.summary.routingStage && detail.summary.agent">
            <dt class="text-secondary">{{ t('askJoobyRuns.col.agent') }}</dt>
            <dd data-testid="run-routing">
              {{
                t('askJoobyRuns.detail.routedBy', {
                  agent: detail.summary.agent,
                  stage: t(`askJoobyRuns.stages.${detail.summary.routingStage}`),
                })
              }}
            </dd>
          </template>
          <template v-if="detail.summary.processInstanceId !== null">
            <dt class="text-secondary">{{ t('nav.adminProcessInstances') }}</dt>
            <dd data-testid="run-process">
              <RouterLink
                class="link"
                :to="{
                  name: 'adminProcessInstance',
                  params: { id: detail.summary.processInstanceId },
                }"
              >
                {{ t('askJoobyRuns.detail.fromProcess', { id: detail.summary.processInstanceId }) }}
              </RouterLink>
            </dd>
          </template>
          <template v-if="detail.summary.settingsStamp">
            <dt class="text-secondary">{{ t('askJoobyRuns.detail.stamp') }}</dt>
            <dd data-testid="run-stamp">
              <code class="font-mono">{{ detail.summary.settingsStamp }}</code>
            </dd>
          </template>
          <template v-if="detail.summary.promptAdditionsHash">
            <dt class="text-secondary">{{ t('askJoobyRuns.detail.promptAdditions') }}</dt>
            <dd data-testid="run-prompt-additions">
              <code class="font-mono">{{ detail.summary.promptAdditionsHash }}</code>
            </dd>
          </template>
        </dl>
      </PanelCard>

      <div class="grid min-w-0 gap-4 lg:grid-cols-2">
        <PanelCard :title="t('turnHealth.title')" :level="2" compact data-testid="run-turn-health">
          <template #icon>
            <HeartPulse class="size-4" />
          </template>
          <TurnHealthPanel :health="detail.turnHealth" />
        </PanelCard>

        <PanelCard :title="t('askJoobyRuns.col.health')" :level="2" compact>
          <template #icon>
            <Activity class="size-4" />
          </template>
          <template #actions>
            <span class="badge badge-sm font-mono tabular-nums">{{
              detail.summary.health.length
            }}</span>
          </template>
          <ul
            v-if="detail.summary.health.length > 0"
            key="flags"
            class="flex flex-col gap-2"
            data-testid="run-health"
          >
            <li
              v-for="flag in detail.summary.health"
              :key="flag"
              class="flex flex-wrap items-center gap-2 text-sm"
            >
              <span class="badge badge-sm" :class="healthClass(flag)">{{
                t(`askJoobyRuns.health.${flag}`)
              }}</span>
              <span class="text-base-content/80">{{
                t(`askJoobyRuns.healthExplain.${flag}`)
              }}</span>
            </li>
          </ul>
          <p v-else key="healthy" class="text-sm text-base-content/70" data-testid="run-healthy">
            {{ t('askJoobyRuns.detail.noFlags') }}
          </p>
        </PanelCard>
      </div>

      <PanelCard
        v-if="detail.canControl && live"
        :title="t('crud.actions')"
        :level="2"
        compact
        data-testid="run-controls"
      >
        <template #icon>
          <SlidersHorizontal class="size-4" />
        </template>
        <template #actions>
          <span v-if="stopping" class="badge badge-sm badge-warning" data-testid="run-stopping">{{
            t('askJoobyRuns.control.stopping')
          }}</span>
        </template>
        <div class="flex flex-wrap items-center gap-2">
          <button
            v-if="!confirming"
            key="stop"
            type="button"
            class="btn btn-sm btn-outline btn-error"
            data-testid="run-stop"
            :disabled="stopTurn.isPending.value"
            @click="confirming = true"
          >
            <Square class="size-4" aria-hidden="true" />
            {{ stopping ? t('askJoobyRuns.control.forceStop') : t('askJoobyRuns.control.stop') }}
          </button>
          <div v-else key="confirm" class="flex flex-wrap items-center gap-2">
            <span class="text-sm" data-testid="run-stop-confirm-text">{{
              stopping
                ? t('askJoobyRuns.control.forceConfirm')
                : t('askJoobyRuns.control.stopConfirm')
            }}</span>
            <button
              type="button"
              class="btn btn-sm btn-warning"
              data-testid="run-stop-confirm"
              :disabled="stopTurn.isPending.value"
              @click="stopTurn.mutate()"
            >
              {{ t('askJoobyRuns.control.confirm') }}
            </button>
            <button
              type="button"
              class="btn btn-sm btn-ghost"
              data-testid="run-stop-cancel"
              @click="confirming = false"
            >
              {{ t('askJoobyRuns.control.cancel') }}
            </button>
          </div>
        </div>
        <form class="flex flex-col gap-1" @submit.prevent="sendSteer">
          <label class="label text-xs" for="run-steer-text">{{
            t('askJoobyRuns.control.steerLabel')
          }}</label>
          <div class="flex flex-wrap items-start gap-2">
            <textarea
              id="run-steer-text"
              v-model="steerText"
              class="textarea textarea-sm min-w-0 flex-1"
              rows="2"
              maxlength="2000"
              :placeholder="t('askJoobyRuns.control.steerPlaceholder')"
              data-testid="run-steer-text"
            ></textarea>
            <button
              type="submit"
              class="btn btn-sm btn-primary"
              data-testid="run-steer-send"
              :disabled="steerText.trim() === '' || steerTurn.isPending.value"
            >
              <Send class="size-4" aria-hidden="true" />
              {{ t('askJoobyRuns.control.steer') }}
            </button>
          </div>
          <p class="text-xs text-base-content/70">{{ t('askJoobyRuns.control.steerHint') }}</p>
        </form>
      </PanelCard>

      <div class="flex min-w-0 flex-col gap-4 lg:flex-row lg:items-start">
        <PanelCard
          class="lg:w-80 lg:shrink-0"
          :title="t('askJoobyRuns.detail.tree')"
          :level="2"
          compact
          flush
        >
          <template #icon>
            <Network class="size-4" />
          </template>
          <template #actions>
            <span class="badge badge-sm font-mono tabular-nums">{{ nodes.length }}</span>
          </template>
          <nav :aria-label="t('askJoobyRuns.detail.tree')" data-testid="run-tree">
            <ul class="flex flex-col gap-1">
              <li v-for="node in nodes" :key="node.runId" class="flex min-w-0">
                <span
                  v-for="level in node.depth"
                  :key="level"
                  class="w-4 shrink-0"
                  aria-hidden="true"
                ></span>
                <button
                  type="button"
                  class="flex min-w-0 flex-1 cursor-pointer flex-wrap items-center gap-1 rounded-field px-2 py-1 text-start text-sm hover:bg-base-200"
                  :class="current?.runId === node.runId && selected !== null ? 'bg-base-200' : ''"
                  :aria-pressed="selected === node.runId"
                  :data-testid="`run-node-${node.runId}`"
                  @click="select(node.runId)"
                >
                  <span class="font-medium">{{ node.agent }}</span>
                  <span
                    v-if="node.alignment !== 'None'"
                    class="badge badge-xs"
                    :class="alignmentClass(node.alignment)"
                    >{{ t(`askJoobyRuns.alignment.${node.alignment}`) }}</span
                  >
                  <span class="text-xs text-base-content/70"
                    >{{ t(nodeStateKeys[node.stateId] ?? nodeStateKeys[1]!) }}
                    {{ duration(node.durationMs) }}
                    {{ tokens(node.inputTokens + node.outputTokens) }}</span
                  >
                </button>
              </li>
            </ul>
          </nav>
        </PanelCard>

        <div class="flex min-w-0 flex-1 flex-col gap-4">
          <PanelCard :title="t(`askJoobyRuns.tabs.${tab}`)" :level="2" compact>
            <template #icon>
              <Route class="size-4" />
            </template>
            <div role="tablist" class="tabs tabs-border">
              <button
                v-for="name in tabs"
                :key="name"
                role="tab"
                type="button"
                class="tab"
                :class="tab === name ? 'tab-active' : ''"
                :aria-selected="tab === name"
                :data-testid="`run-tab-${name}`"
                @click="tab = name"
              >
                {{ t(`askJoobyRuns.tabs.${name}`) }}
              </button>
            </div>

            <RunPathView v-if="tab === 'path'" key="path" :path="detail.path" @select="select" />

            <div
              v-else-if="tab === 'tools'"
              key="tools"
              class="flex flex-col"
              data-testid="run-tools"
            >
              <p v-if="calls.length === 0" class="text-sm text-base-content/70">
                {{ t('askJoobyRuns.detail.noToolCalls') }}
              </p>
              <article
                v-for="call in calls"
                :key="call.id"
                class="flex flex-col gap-1 border-t border-base-300 py-3 text-sm first:border-t-0 first:pt-0"
                :data-testid="`run-tool-${call.id}`"
              >
                <div class="flex flex-wrap items-center gap-2">
                  <span class="font-mono font-medium">{{ call.tool }}</span>
                  <span class="badge badge-sm badge-outline">{{
                    t(callStatusKeys[call.statusId] ?? callStatusKeys[1]!)
                  }}</span>
                  <span class="text-xs text-base-content/70">{{ duration(call.durationMs) }}</span>
                  <span class="text-xs text-base-content/70">{{ when(call.createdDate) }}</span>
                  <button
                    v-if="detail.canControl && shown(call).truncated"
                    type="button"
                    class="btn btn-xs"
                    :data-testid="`run-tool-full-${call.id}`"
                    @click="fetchFull.mutate(call.id)"
                  >
                    {{ t('askJoobyRuns.detail.showFull') }}
                  </button>
                </div>
                <pre
                  class="max-h-40 overflow-auto rounded-field bg-base-200 p-2 font-mono text-xs whitespace-pre-wrap"
                  :data-testid="`run-tool-args-${call.id}`"
                  >{{ shown(call).arguments }}</pre>
                <pre
                  class="max-h-40 overflow-auto rounded-field bg-base-200 p-2 font-mono text-xs whitespace-pre-wrap"
                  >{{ shown(call).result }}</pre>
                <p v-if="shown(call).truncated" class="text-xs text-base-content/60">
                  {{ t('askJoobyRuns.detail.cut', { limit: detail.payloadLimit }) }}
                </p>
              </article>
            </div>

            <div
              v-else-if="tab === 'models'"
              key="models"
              class="max-w-full min-w-0 overflow-x-auto"
              data-testid="run-models"
            >
              <table class="table table-sm table-zebra">
                <thead class="bg-base-200 text-base-content">
                  <tr>
                    <th>{{ t('askJoobyRuns.col.started') }}</th>
                    <th>{{ t('askJoobyRuns.detail.input') }}</th>
                    <th>{{ t('askJoobyRuns.detail.output') }}</th>
                    <th>{{ t('askJoobyRuns.detail.cached') }}</th>
                    <th>{{ t('askJoobyRuns.detail.finish') }}</th>
                    <th>{{ t('askJoobyRuns.col.duration') }}</th>
                    <th>{{ t('askJoobyRuns.detail.firstChunk') }}</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="call in models" :key="call.id">
                    <td class="whitespace-nowrap">{{ when(call.createdDate) }}</td>
                    <td class="font-mono tabular-nums">{{ call.inputTokens }}</td>
                    <td class="font-mono tabular-nums">{{ call.outputTokens }}</td>
                    <td class="font-mono tabular-nums">{{ call.cachedInputTokens }}</td>
                    <td>{{ call.finishReason }}</td>
                    <td class="font-mono tabular-nums">{{ duration(call.durationMs) }}</td>
                    <td class="font-mono tabular-nums">{{ duration(call.firstChunkMs) }}</td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div
              v-else-if="tab === 'events'"
              key="events"
              class="flex flex-col gap-2 text-sm"
              data-testid="run-events"
            >
              <p v-if="detail.events.length === 0" class="text-base-content/70">
                {{ t('askJoobyRuns.events.none') }}
              </p>
              <p
                v-for="event in detail.events"
                :key="event.id"
                :data-testid="`run-event-${event.id}`"
              >
                <span class="badge badge-sm badge-outline me-2">{{
                  t(`askJoobyRuns.events.${runEventKindNames[event.kindId]}`)
                }}</span>
                <span>{{ event.createdUser }}</span>
                <span class="ms-2 text-base-content/70">{{ when(event.createdDate) }}</span>
                <span
                  v-if="eventNote(event)"
                  class="ms-2"
                  :data-testid="`run-event-note-${event.id}`"
                  >{{ eventNote(event) }}</span
                >
              </p>
            </div>

            <div
              v-else
              key="findings"
              class="flex flex-col gap-2 text-sm"
              data-testid="run-findings"
            >
              <p v-if="detail.findings.length === 0" class="text-base-content/70">
                {{ t('askJoobyRuns.detail.noFlags') }}
              </p>
              <p v-for="(finding, index) in detail.findings" :key="index">
                <span class="badge badge-sm me-2" :class="healthClass(finding.flag)">{{
                  t(`askJoobyRuns.health.${finding.flag}`)
                }}</span>
                <span class="font-medium">{{ finding.subject }}</span>
                <span v-if="finding.runId !== null" class="ms-2 text-base-content/70">{{
                  t('askJoobyRuns.detail.runNumber', { id: finding.runId })
                }}</span>
                <span v-if="finding.count > 1" class="ms-2">{{ `x${finding.count}` }}</span>
              </p>
              <h3 v-if="detail.guardRejections.length > 0" class="mt-2 font-semibold text-primary">
                {{ t('askJoobyRuns.detail.guard') }}
              </h3>
              <p v-for="(rejection, index) in detail.guardRejections" :key="`g${index}`">
                {{ rejection.ruleName }} {{ when(rejection.createdDate) }}
              </p>
            </div>
          </PanelCard>

          <PanelCard
            v-if="current && tab !== 'path'"
            :title="current.agent ?? t('askJoobyRuns.detail.task')"
            compact
            data-testid="run-task"
          >
            <template #icon>
              <Bot class="size-4" />
            </template>
            <dl class="grid grid-cols-[max-content_1fr] gap-x-4 gap-y-2 text-sm">
              <dt class="text-secondary">{{ t('askJoobyRuns.detail.task') }}</dt>
              <dd class="whitespace-pre-wrap" dir="auto">{{ current.task }}</dd>
              <dt class="text-secondary">{{ t('askJoobyRuns.detail.result') }}</dt>
              <dd class="whitespace-pre-wrap" dir="auto">{{ current.result }}</dd>
            </dl>
            <p v-if="current.truncated" class="text-xs text-base-content/60">
              {{ t('askJoobyRuns.detail.cutText') }}
            </p>
          </PanelCard>
        </div>
      </div>
    </div>
  </section>
</template>
