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
import {computed, ref} from 'vue'
import {useI18n} from 'vue-i18n'
import {RouterLink, useRoute} from 'vue-router'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {ArrowLeft, ListTree, Send, Square} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import {useToasts} from '../stores/toasts'
import RunPathView from './RunPathView.vue'
import TurnHealthPanel from './TurnHealthPanel.vue'
import {
  alignmentClass,
  buildTree,
  duration,
  flattenTree,
  healthClass,
  runKey,
  runMonitorApi,
  runsPermissions,
  stateClass,
  tokens,
  type RunEvent,
  type RunToolCall,
} from './askJoobyRunMonitorApi'

const {t, locale} = useI18n()
const route = useRoute()
const toasts = useToasts()
const queryClient = useQueryClient()
const me = useQuery(meQueryOptions)

const rootRunId = computed(() => Number(route.params.rootRunId))
const allowed = computed(() => runsPermissions.some((permission) => hasPermission(me.data.value, permission)))

const loaded = useQuery({
  queryKey: computed(() => runKey(rootRunId.value)),
  queryFn: () => runMonitorApi.get(rootRunId.value),
  enabled: computed(() => allowed.value && Number.isInteger(rootRunId.value) && rootRunId.value > 0),
  refetchInterval: (query) => (query.state.data?.summary.state === 'Live' ? 3000 : false),
  retry: false,
})

const tabs = ['path', 'tools', 'models', 'health', 'events'] as const

const tab = ref<(typeof tabs)[number]>('path')
const selected = ref<number | null>(null)
const full = ref<Record<number, RunToolCall>>({})

const detail = computed(() => loaded.data.value)
const nodes = computed(() => flattenTree(buildTree(detail.value?.nodes ?? [])))
const current = computed(() => nodes.value.find((node) => node.runId === selected.value) ?? nodes.value[0])
const calls = computed(() =>
  (detail.value?.toolCalls ?? []).filter((call) => selected.value === null || call.runId === selected.value),
)
const models = computed(() =>
  (detail.value?.modelCalls ?? []).filter((call) => selected.value === null || call.runId === selected.value),
)

const fetchFull = useMutation({
  mutationFn: (id: number) => runMonitorApi.toolCall(rootRunId.value, id),
  onSuccess: (call) => {
    full.value = {...full.value, [call.id]: call}
  },
  onError: (error) => toasts.apiError(error),
})

const confirming = ref(false)
const steerText = ref('')
const live = computed(() => detail.value?.summary.state === 'Live')
const stopping = computed(() => detail.value?.summary.stopRequestedDate != null)

function refresh(): void {
  void queryClient.invalidateQueries({queryKey: runKey(rootRunId.value)})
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
    toasts.success(t(`askJoobyRuns.control.result.${result.outcome === 'Accepted' ? 'steered' : result.outcome}`))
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

    if (event.kind === 'OnTaskVerdict') {
      const verdict = t('askJoobyRuns.events.onTaskNote', {
        verdict: t(`askJoobyRuns.events.onTaskVerdicts.${detail.addresses ?? 'Yes'}`),
      })

      return detail.unaddressedSteps?.length
        ? `${verdict} ${t('askJoobyRuns.events.unaddressedNote', {steps: detail.unaddressedSteps.join(', ')})}`
        : verdict
    }

    if (event.kind === 'UserFlag') {
      return t('askJoobyRuns.events.flagNote', {messageId: detail.messageId ?? ''})
    }

    if (event.kind === 'Resume') {
      return t('askJoobyRuns.events.resumeNote', {
        from: detail.fromRunId ?? '',
        reason: detail.stopReason ?? '',
        steps: detail.planSteps ?? 0,
      })
    }

    if (event.kind === 'SoftSteer') {
      return detail.reason
        ? t('askJoobyRuns.events.softSteerNote', {reason: t(`askJoobyRuns.stopReasons.${detail.reason}`).toLowerCase()})
        : ''
    }

    if (event.kind === 'DriftDetected') {
      const signals = (detail.signals ?? []).map((signal) => t(`askJoobyRuns.events.driftSignals.${signal}`)).join(', ')

      return t('askJoobyRuns.events.driftNote', {signals, action: t(`askJoobyRuns.events.driftActions.${detail.action ?? 'Observed'}`)})
    }

    if (event.kind === 'DriftSteer') {
      const signals = (detail.signals ?? []).map((signal) => t(`askJoobyRuns.events.driftSignals.${signal}`)).join(', ')

      return t('askJoobyRuns.events.driftNote', {signals, action: t('askJoobyRuns.events.driftActions.Steer')})
    }

    if (event.kind !== 'Compacted' && event.kind !== 'CompactionFailed') return ''

    return event.kind === 'Compacted'
      ? t('askJoobyRuns.events.compactedNote', {messages: detail.messages ?? 0, kept: detail.kept ?? 0})
      : t(`askJoobyRuns.events.failureReasons.${detail.reason ?? 'Error'}`, {seconds: detail.timeoutSeconds ?? 0})
  } catch {
    return ''
  }
}

function when(value: string | null): string {
  if (value === null) return ''

  const date = new Date(value.endsWith('Z') ? value : `${value}Z`)

  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat(locale.value, {dateStyle: 'medium', timeStyle: 'medium'}).format(date)
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobyRun-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <ListTree class="size-4" aria-hidden="true"/>
      {{ t('askJoobyRuns.detail.title', {id: rootRunId}) }}
      <FieldHelp :label="t('askJoobyRuns.title')" :text="t('askJoobyRuns.detail.hint')"/>
    </h1>

    <div>
      <RouterLink class="btn btn-sm" :to="{name: 'adminAskJoobyRuns'}" data-testid="run-back">
        <ArrowLeft class="size-4 rtl:rotate-180" aria-hidden="true"/>
        {{ t('askJoobyRuns.detail.back') }}
      </RouterLink>
    </div>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="run-denied">{{ t('askJoobyRuns.denied') }}</p>

    <p v-else-if="loaded.isError.value" role="alert" class="alert alert-error text-sm" data-testid="run-failed">{{ t('askJoobyRuns.detail.failed') }}</p>

    <template v-else-if="detail">
      <div class="border-base-300 flex flex-col gap-2 rounded-lg border p-3" data-testid="run-summary">
        <dl class="grid grid-cols-2 gap-x-4 gap-y-2 text-sm sm:grid-cols-3 lg:grid-cols-6">
          <div>
            <dt class="text-base-content/60 text-xs">{{ t('askJoobyRuns.col.state') }}</dt>
            <dd class="flex flex-wrap items-center gap-1">
              <span class="badge badge-sm whitespace-nowrap" :class="stateClass(detail.summary.state)">{{ t(`askJoobyRuns.states.${detail.summary.state}`) }}</span>
              <span v-if="detail.summary.stopReason && detail.summary.state !== 'Completed'" data-testid="run-stop-reason">
                {{ t(`askJoobyRuns.stopReasons.${detail.summary.stopReason}`) }}
              </span>
            </dd>
          </div>
          <div>
            <dt class="text-base-content/60 text-xs">{{ t('askJoobyRuns.col.started') }}</dt>
            <dd>{{ when(detail.summary.createdDate) }}<span class="text-base-content/70 block text-xs">{{ detail.summary.createdUser }}</span></dd>
          </div>
          <div>
            <dt class="text-base-content/60 text-xs">{{ t('askJoobyRuns.col.duration') }}</dt>
            <dd>{{ duration(detail.summary.durationMs) }}</dd>
          </div>
          <div data-testid="run-tokens">
            <dt class="text-base-content/60 text-xs">{{ t('askJoobyRuns.col.tokens') }}</dt>
            <dd>{{ tokens(detail.summary.inputTokens) }} / {{ tokens(detail.summary.outputTokens) }} / {{ tokens(detail.summary.cachedInputTokens) }}</dd>
          </div>
          <div v-if="detail.summary.cost !== null">
            <dt class="text-base-content/60 text-xs">{{ t('askJoobyRuns.col.cost') }}</dt>
            <dd>{{ detail.summary.cost.toFixed(4) }}</dd>
          </div>
          <div v-if="detail.summary.routingStage && detail.summary.agent" data-testid="run-routing">
            <dt class="text-base-content/60 text-xs">{{ t('askJoobyRuns.col.agent') }}</dt>
            <dd>{{ t('askJoobyRuns.detail.routedBy', {agent: detail.summary.agent, stage: t(`askJoobyRuns.stages.${detail.summary.routingStage}`)}) }}</dd>
          </div>
          <div v-if="detail.summary.processInstanceId !== null" data-testid="run-process">
            <dt class="text-base-content/60 text-xs">{{ t('nav.adminProcessInstances') }}</dt>
            <dd>
              <RouterLink class="link" :to="{name: 'adminProcessInstance', params: {id: detail.summary.processInstanceId}}">
                {{ t('askJoobyRuns.detail.fromProcess', {id: detail.summary.processInstanceId}) }}
              </RouterLink>
            </dd>
          </div>
          <div v-if="detail.summary.settingsStamp" data-testid="run-stamp">
            <dt class="text-base-content/60 text-xs">{{ t('askJoobyRuns.detail.stamp') }}</dt>
            <dd><code>{{ detail.summary.settingsStamp }}</code></dd>
          </div>
        </dl>
        <p class="text-sm">{{ detail.summary.ask }}</p>
        <section class="border-base-300 flex flex-col gap-1 rounded border p-2" data-testid="run-turn-health" :aria-label="t('turnHealth.title')">
          <h2 class="text-sm font-semibold">{{ t('turnHealth.title') }}</h2>
          <TurnHealthPanel :health="detail.turnHealth"/>
        </section>
        <ul v-if="detail.summary.health.length > 0" class="flex flex-col gap-1" data-testid="run-health">
          <li v-for="flag in detail.summary.health" :key="flag" class="flex flex-wrap items-center gap-2 text-sm">
            <span class="badge badge-sm" :class="healthClass(flag)">{{ t(`askJoobyRuns.health.${flag}`) }}</span>
            <span class="text-base-content/80">{{ t(`askJoobyRuns.healthExplain.${flag}`) }}</span>
          </li>
        </ul>
        <p v-else class="text-base-content/70 text-sm" data-testid="run-healthy">{{ t('askJoobyRuns.detail.noFlags') }}</p>
      </div>

      <div v-if="detail.canControl && live" class="border-base-300 flex flex-col gap-2 rounded-lg border p-3" data-testid="run-controls">
        <div class="flex flex-wrap items-center gap-2">
          <span v-if="stopping" class="badge badge-sm badge-warning" data-testid="run-stopping">{{ t('askJoobyRuns.control.stopping') }}</span>
          <button v-if="!confirming" type="button" class="btn btn-sm" data-testid="run-stop" :disabled="stopTurn.isPending.value" @click="confirming = true">
            <Square class="size-4" aria-hidden="true"/>
            {{ stopping ? t('askJoobyRuns.control.forceStop') : t('askJoobyRuns.control.stop') }}
          </button>
          <template v-else>
            <span class="text-sm" data-testid="run-stop-confirm-text">{{ stopping ? t('askJoobyRuns.control.forceConfirm') : t('askJoobyRuns.control.stopConfirm') }}</span>
            <button type="button" class="btn btn-sm btn-warning" data-testid="run-stop-confirm" :disabled="stopTurn.isPending.value" @click="stopTurn.mutate()">
              {{ t('askJoobyRuns.control.confirm') }}
            </button>
            <button type="button" class="btn btn-sm btn-ghost" data-testid="run-stop-cancel" @click="confirming = false">{{ t('askJoobyRuns.control.cancel') }}</button>
          </template>
        </div>
        <form class="flex flex-col gap-1" @submit.prevent="sendSteer">
          <label class="text-sm font-medium" for="run-steer-text">{{ t('askJoobyRuns.control.steerLabel') }}</label>
          <div class="flex flex-wrap items-start gap-2">
            <textarea id="run-steer-text" v-model="steerText" class="textarea textarea-sm min-w-0 flex-1" rows="2" maxlength="2000"
                      :placeholder="t('askJoobyRuns.control.steerPlaceholder')" data-testid="run-steer-text"></textarea>
            <button type="submit" class="btn btn-sm" data-testid="run-steer-send" :disabled="steerText.trim() === '' || steerTurn.isPending.value">
              <Send class="size-4" aria-hidden="true"/>
              {{ t('askJoobyRuns.control.steer') }}
            </button>
          </div>
          <p class="text-base-content/70 text-xs">{{ t('askJoobyRuns.control.steerHint') }}</p>
        </form>
      </div>

      <div class="flex min-w-0 flex-col gap-4 lg:flex-row">
        <nav class="lg:w-72 lg:shrink-0" :aria-label="t('askJoobyRuns.detail.tree')" data-testid="run-tree">
          <h2 class="mb-1 text-sm font-semibold">{{ t('askJoobyRuns.detail.tree') }}</h2>
          <ul class="flex flex-col gap-1">
            <li v-for="node in nodes" :key="node.runId" :style="{paddingInlineStart: `${node.depth * 16}px`}">
              <button type="button" class="hover:bg-base-200 flex w-full flex-wrap items-center gap-1 rounded px-1 py-0.5 text-start text-sm"
                      :class="current?.runId === node.runId && selected !== null ? 'bg-base-200' : ''"
                      :aria-pressed="selected === node.runId" :data-testid="`run-node-${node.runId}`" @click="select(node.runId)">
                <span class="font-medium">{{ node.agent }}</span>
                <span v-if="node.alignment !== 'None'" class="badge badge-xs" :class="alignmentClass(node.alignment)">{{ t(`askJoobyRuns.alignment.${node.alignment}`) }}</span>
                <span class="text-base-content/70 text-xs">{{ node.state }} {{ duration(node.durationMs) }} {{ tokens(node.inputTokens + node.outputTokens) }}</span>
              </button>
            </li>
          </ul>
        </nav>

        <div class="flex min-w-0 flex-1 flex-col gap-3">
          <div role="tablist" class="tabs tabs-border">
            <button v-for="name in tabs" :key="name" role="tab" type="button" class="tab" :class="tab === name ? 'tab-active' : ''"
                    :aria-selected="tab === name" :data-testid="`run-tab-${name}`" @click="tab = name">
              {{ t(`askJoobyRuns.tabs.${name}`) }}
            </button>
          </div>

          <RunPathView v-if="tab === 'path'" :path="detail.path" @select="select"/>

          <div v-else-if="tab === 'tools'" class="flex flex-col gap-2" data-testid="run-tools">
            <p v-if="calls.length === 0" class="text-base-content/70 text-sm">{{ t('askJoobyRuns.detail.noToolCalls') }}</p>
            <article v-for="call in calls" :key="call.id" class="border-base-300 rounded border p-2 text-sm" :data-testid="`run-tool-${call.id}`">
              <div class="flex flex-wrap items-center gap-2">
                <span class="font-medium">{{ call.tool }}</span>
                <span class="badge badge-sm badge-outline">{{ call.status }}</span>
                <span class="text-base-content/70 text-xs">{{ duration(call.durationMs) }}</span>
                <span class="text-base-content/70 text-xs">{{ when(call.createdDate) }}</span>
                <button v-if="detail.canControl && shown(call).truncated" type="button" class="btn btn-xs"
                        :data-testid="`run-tool-full-${call.id}`" @click="fetchFull.mutate(call.id)">
                  {{ t('askJoobyRuns.detail.showFull') }}
                </button>
              </div>
              <pre class="bg-base-200 mt-1 max-h-40 overflow-auto rounded p-1 text-xs whitespace-pre-wrap" :data-testid="`run-tool-args-${call.id}`">{{ shown(call).arguments }}</pre>
              <pre class="bg-base-200 mt-1 max-h-40 overflow-auto rounded p-1 text-xs whitespace-pre-wrap">{{ shown(call).result }}</pre>
              <p v-if="shown(call).truncated" class="text-base-content/60 text-xs">{{ t('askJoobyRuns.detail.cut', {limit: detail.payloadLimit}) }}</p>
            </article>
          </div>

          <div v-else-if="tab === 'models'" class="overflow-auto" data-testid="run-models">
            <table class="table table-sm">
              <thead class="text-base-content">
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
                <td>{{ when(call.createdDate) }}</td>
                <td>{{ call.inputTokens }}</td>
                <td>{{ call.outputTokens }}</td>
                <td>{{ call.cachedInputTokens }}</td>
                <td>{{ call.finishReason }}</td>
                <td>{{ duration(call.durationMs) }}</td>
                <td>{{ duration(call.firstChunkMs) }}</td>
              </tr>
              </tbody>
            </table>
          </div>

          <div v-else-if="tab === 'events'" class="flex flex-col gap-2 text-sm" data-testid="run-events">
            <p v-if="detail.events.length === 0" class="text-base-content/70">{{ t('askJoobyRuns.events.none') }}</p>
            <p v-for="event in detail.events" :key="event.id" :data-testid="`run-event-${event.id}`">
              <span class="badge badge-sm badge-outline me-2">{{ t(`askJoobyRuns.events.${event.kind}`) }}</span>
              <span>{{ event.createdUser }}</span>
              <span class="text-base-content/70 ms-2">{{ when(event.createdDate) }}</span>
              <span v-if="eventNote(event)" class="ms-2" :data-testid="`run-event-note-${event.id}`">{{ eventNote(event) }}</span>
            </p>
          </div>

          <div v-else class="flex flex-col gap-2 text-sm" data-testid="run-findings">
            <p v-if="detail.findings.length === 0" class="text-base-content/70">{{ t('askJoobyRuns.detail.noFlags') }}</p>
            <p v-for="(finding, index) in detail.findings" :key="index">
              <span class="badge badge-sm me-2" :class="healthClass(finding.flag)">{{ t(`askJoobyRuns.health.${finding.flag}`) }}</span>
              <span class="font-medium">{{ finding.subject }}</span>
              <span v-if="finding.runId !== null" class="text-base-content/70 ms-2">{{ t('askJoobyRuns.detail.runNumber', {id: finding.runId}) }}</span>
              <span v-if="finding.count > 1" class="ms-2">{{ `x${finding.count}` }}</span>
            </p>
            <h3 v-if="detail.guardRejections.length > 0" class="mt-2 font-semibold">{{ t('askJoobyRuns.detail.guard') }}</h3>
            <p v-for="(rejection, index) in detail.guardRejections" :key="`g${index}`">
              {{ rejection.ruleName }} {{ when(rejection.createdDate) }}
            </p>
          </div>

          <div v-if="current && tab !== 'path'" class="border-base-300 rounded border p-2 text-sm" data-testid="run-task">
            <h3 class="font-semibold">{{ t('askJoobyRuns.detail.task') }}</h3>
            <p class="whitespace-pre-wrap">{{ current.task }}</p>
            <h3 class="mt-2 font-semibold">{{ t('askJoobyRuns.detail.result') }}</h3>
            <p class="whitespace-pre-wrap">{{ current.result }}</p>
            <p v-if="current.truncated" class="text-base-content/60 text-xs">{{ t('askJoobyRuns.detail.cutText') }}</p>
          </div>
        </div>
      </div>
    </template>
  </section>
</template>
