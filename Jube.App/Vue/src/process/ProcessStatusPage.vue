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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import {
  Activity,
  ClipboardCheck,
  Gauge,
  GitBranch,
  Inbox,
  Layers,
  ListChecks,
  MailX,
  RotateCcw,
  Send,
  ShieldAlert,
  Workflow,
} from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import DecisionWaitingPanel from '../models/DecisionWaitingPanel.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useToasts } from '../stores/toasts'
import { definitionLabel } from './definitionName'
import { formatWhen } from './instanceApi'
import {
  searchApi,
  searchLink,
  searchPermission,
  statisticsKey,
  type StepStatistic,
} from './searchApi'
import {
  deadKey,
  emissionsKey,
  duration,
  engineHealthy,
  monitoringPermission,
  requeuePermission,
  statusApi,
  statusKey,
  statusQueryKey,
  type Duration,
} from './statusApi'

const { t, locale } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const allowed = computed(() => hasPermission(me.data.value, monitoringPermission))
const mayRequeue = computed(() => hasPermission(me.data.value, requeuePermission))

const status = useQuery({
  queryKey: statusQueryKey,
  queryFn: () => statusApi.status(),
  enabled: allowed,
  refetchInterval: 15_000,
  retry: false,
})

const dead = useQuery({
  queryKey: deadKey,
  queryFn: () => statusApi.dead(),
  enabled: allowed,
  refetchInterval: 15_000,
  retry: false,
})

const emissions = useQuery({
  queryKey: emissionsKey,
  queryFn: () => statusApi.emissionProblems(),
  enabled: allowed,
  refetchInterval: 15_000,
  retry: false,
})

const mayStatistics = computed(
  () => allowed.value && hasPermission(me.data.value, searchPermission),
)

const statistics = useQuery({
  queryKey: statisticsKey,
  queryFn: () => searchApi.statistics(),
  enabled: mayStatistics,
  refetchInterval: 30_000,
  retry: false,
})

function minutes(value: number | null): string {
  return value === null
    ? t('processStatus.none')
    : t('processStatus.durations.minutes', { n: Math.round(value) })
}

function target(row: StepStatistic, extra: Parameters<typeof searchLink>[0]) {
  return searchLink({
    state: 'running',
    definitionKey: row.definitionKey,
    stepKey: row.stepName,
    ...extra,
  })
}

const requeue = useMutation({
  mutationFn: (id: number) => statusApi.requeue(id),
  onSuccess: () => {
    toasts.success(t('processStatus.requeued'))
    void client.invalidateQueries({ queryKey: statusKey })
  },
  onError: (error) => toasts.apiError(error),
})

function span(seconds: number | null): string {
  if (seconds === null) return t('processStatus.none')

  const { unit, value }: Duration = duration(seconds)

  return t(`processStatus.durations.${unit}`, { n: value })
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcessStatus-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <Activity class="size-4" aria-hidden="true" />
      {{ t('processStatus.title') }}
      <FieldHelp :label="t('processStatus.title')" :text="t('processStatus.hint')" />
    </h1>

    <div
      v-if="me.isSuccess.value && !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="status-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('processStatus.denied') }}</span>
    </div>

    <p
      v-else-if="status.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="status-failed"
    >
      {{ t('processStatus.loadFailed') }}
    </p>

    <div
      v-else-if="me.isPending.value || (allowed && status.isPending.value)"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="status-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-24 w-full"></div>
      <div class="skeleton h-48 w-full"></div>
    </div>

    <template v-else-if="status.data.value">
      <div class="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <div class="min-w-0" data-testid="status-engine">
          <StatCard :title="t('processStatus.engine')" small>
            <span class="inline-flex items-center gap-2">
              <span
                class="inline-block size-3 rounded-full"
                :class="engineHealthy(status.data.value.engine) ? 'bg-success' : 'bg-error'"
                aria-hidden="true"
              ></span>
              {{
                engineHealthy(status.data.value.engine)
                  ? t('processStatus.healthy')
                  : t('processStatus.unhealthy')
              }}
            </span>
            <template #more>
              <div class="stat-desc flex flex-wrap gap-x-2 whitespace-normal">
                <span v-if="status.data.value.engine.version">
                  {{ t('processStatus.version') }}: {{ status.data.value.engine.version }}
                </span>
                <span>{{
                  t('processStatus.roundTrip', {
                    ms: status.data.value.engine.roundTripMilliseconds,
                  })
                }}</span>
              </div>
              <p
                v-if="status.data.value.engine.problem"
                role="alert"
                class="text-xs text-error"
                data-testid="status-problem"
              >
                {{ status.data.value.engine.problem }}
              </p>
            </template>
          </StatCard>
        </div>

        <div class="contents" data-testid="status-load">
          <StatCard
            v-if="status.data.value.load === null"
            key="missing"
            :title="t('processStatus.load')"
            small
          >
            {{ t('processStatus.none') }}
            <template #more>
              <div class="stat-desc whitespace-normal">{{ t('processStatus.loadMissing') }}</div>
            </template>
          </StatCard>
          <template v-else>
            <StatCard :title="t('processStatus.active')">{{
              status.data.value.load.activeInstances
            }}</StatCard>
            <StatCard :title="t('processStatus.completedDay')">
              {{ status.data.value.load.completedLastDay }}
            </StatCard>
            <StatCard :title="t('processStatus.openIncidents')">
              <span :class="status.data.value.load.openIncidents > 0 ? 'text-error' : ''">
                {{ status.data.value.load.openIncidents }}
              </span>
              <template #more>
                <div v-if="status.data.value.load.openIncidents > 0" class="stat-desc">
                  <RouterLink class="link" :to="{ name: 'adminProcessInstances' }">
                    {{ t('processStatus.viewInstances') }}
                  </RouterLink>
                </div>
              </template>
            </StatCard>
          </template>
        </div>
      </div>

      <DecisionWaitingPanel />

      <PanelCard
        :title="t('processStatus.backlog')"
        :level="2"
        compact
        data-testid="status-backlog"
      >
        <template #icon>
          <Layers class="size-4" />
        </template>
        <template #actions>
          <span class="badge badge-primary badge-sm font-mono tabular-nums">{{
            status.data.value.backlog.length
          }}</span>
        </template>
        <p v-if="status.data.value.backlog.length === 0" key="none" class="text-sm text-secondary">
          {{ t('processStatus.noBacklog') }}
        </p>
        <div v-else key="table" class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processStatus.topic') }}</th>
                <th>{{ t('processStatus.waiting') }}</th>
                <th>{{ t('processStatus.locked') }}</th>
                <th>{{ t('processStatus.oldestWait') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in status.data.value.backlog" :key="row.topic">
                <td class="font-mono">{{ row.topic }}</td>
                <td class="font-mono tabular-nums">{{ row.waiting }}</td>
                <td class="font-mono tabular-nums">{{ row.locked }}</td>
                <td>{{ span(row.oldestWaitingSeconds) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>

      <div class="grid min-w-0 grid-cols-1 gap-4 lg:grid-cols-3">
        <PanelCard :title="t('processStatus.queue')" :level="2" compact data-testid="status-queue">
          <template #icon>
            <Inbox class="size-4" />
          </template>
          <dl class="grid grid-cols-[max-content_1fr] gap-x-4 gap-y-1 text-sm">
            <dt class="text-secondary">{{ t('processStatus.pending') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.outbox.pending }}</dd>
            <dt class="text-secondary">{{ t('processStatus.processing') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.outbox.processing }}</dd>
            <dt class="text-secondary">{{ t('processStatus.done') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.outbox.done }}</dd>
            <dt class="text-secondary">{{ t('processStatus.dead') }}</dt>
            <dd class="font-mono tabular-nums" data-testid="status-dead-count">
              {{ status.data.value.outbox.dead }}
            </dd>
            <dt class="text-secondary">{{ t('processStatus.oldestPending') }}</dt>
            <dd>{{ span(status.data.value.outbox.oldestPendingSeconds) }}</dd>
          </dl>
        </PanelCard>

        <PanelCard :title="t('processStatus.steps')" :level="2" compact data-testid="status-steps">
          <template #icon>
            <ListChecks class="size-4" />
          </template>
          <dl class="grid grid-cols-[max-content_1fr] gap-x-4 gap-y-1 text-sm">
            <dt class="text-secondary">{{ t('processStatus.completed') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.steps.completed }}</dd>
            <dt class="text-secondary">{{ t('processStatus.modelledErrors') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.steps.modelledErrors }}</dd>
            <dt class="text-secondary">{{ t('processStatus.failedLabel') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.steps.failed }}</dd>
            <dt class="text-secondary">{{ t('processStatus.running') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.steps.running }}</dd>
            <dt class="text-secondary">{{ t('processStatus.unacknowledged') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.steps.unacknowledged }}</dd>
          </dl>
          <p class="text-sm text-secondary">
            {{ t('processStatus.hooks', { count: status.data.value.enabledHooks }) }}
          </p>
        </PanelCard>

        <PanelCard
          :title="t('processStatus.counters')"
          :level="2"
          compact
          data-testid="status-metrics"
        >
          <template #icon>
            <Gauge class="size-4" />
          </template>
          <p class="text-xs text-secondary">
            {{
              t('processStatus.since', {
                when: formatWhen(status.data.value.metrics.since, locale),
              })
            }}
          </p>
          <dl class="grid grid-cols-[max-content_1fr] gap-x-4 gap-y-1 text-sm">
            <dt class="text-secondary">{{ t('processStatus.instancesStarted') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.metrics.instancesStarted }}</dd>
            <dt class="text-secondary">{{ t('processStatus.completed') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.metrics.stepsCompleted }}</dd>
            <dt class="text-secondary">{{ t('processStatus.modelledErrors') }}</dt>
            <dd class="font-mono tabular-nums">
              {{ status.data.value.metrics.stepsModelledError }}
            </dd>
            <dt class="text-secondary">{{ t('processStatus.failedLabel') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.metrics.stepsFailed }}</dd>
            <dt class="text-secondary">{{ t('processStatus.eventsHandled') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.metrics.eventsDone }}</dd>
            <dt class="text-secondary">{{ t('processStatus.eventsDeferred') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.metrics.eventsDeferred }}</dd>
            <dt class="text-secondary">{{ t('processStatus.eventsRetried') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.metrics.eventsRetried }}</dd>
            <dt class="text-secondary">{{ t('processStatus.dead') }}</dt>
            <dd class="font-mono tabular-nums">{{ status.data.value.metrics.eventsDead }}</dd>
          </dl>
        </PanelCard>
      </div>

      <PanelCard
        :title="t('processStatus.deadLetters')"
        :level="2"
        compact
        data-testid="status-dead"
      >
        <template #icon>
          <MailX class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-sm font-mono tabular-nums"
            :class="(dead.data.value ?? []).length > 0 ? 'badge-error' : 'badge-primary'"
          >
            {{ (dead.data.value ?? []).length }}
          </span>
        </template>
        <p v-if="(dead.data.value ?? []).length === 0" key="none" class="text-sm text-secondary">
          {{ t('processStatus.noDead') }}
        </p>
        <div v-else key="table" class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processStatus.event') }}</th>
                <th>{{ t('processStatus.businessKey') }}</th>
                <th>{{ t('processStatus.attempts') }}</th>
                <th>{{ t('processStatus.reason') }}</th>
                <th>{{ t('processStatus.created') }}</th>
                <th>
                  <span class="sr-only">{{ t('processStatus.requeue') }}</span>
                </th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in dead.data.value" :key="row.id">
                <td>{{ t(`processStatus.eventKinds.${row.eventKind}`) }}</td>
                <td class="font-mono">{{ row.businessKey }}</td>
                <td class="font-mono tabular-nums">{{ row.attempts }}</td>
                <td>{{ row.reasonCode }}</td>
                <td>{{ formatWhen(row.createdDate, locale) }}</td>
                <td class="text-end">
                  <button
                    v-if="mayRequeue"
                    type="button"
                    class="btn btn-xs btn-warning"
                    :disabled="requeue.isPending.value"
                    :data-testid="`requeue-${row.id}`"
                    @click="requeue.mutate(row.id)"
                  >
                    <RotateCcw class="size-3" aria-hidden="true" />
                    {{ t('processStatus.requeue') }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>

      <PanelCard
        v-if="(status.data.value.decisionLog?.outstanding ?? 0) > 0"
        :title="t('decisionLog.statusTitle')"
        :level="2"
        compact
        data-testid="status-decision-log"
      >
        <template #icon>
          <ClipboardCheck class="size-4" />
        </template>
        <p
          role="alert"
          class="alert alert-warning text-sm"
          data-testid="status-decision-log-outstanding"
        >
          {{
            t('decisionLog.statusOutstanding', {
              count: status.data.value.decisionLog.outstanding,
              exhausted: status.data.value.decisionLog.exhausted,
            })
          }}
        </p>
      </PanelCard>

      <PanelCard
        :title="t('processStatus.emissions')"
        :level="2"
        compact
        data-testid="status-emissions"
      >
        <template #icon>
          <Send class="size-4" />
        </template>
        <p class="text-sm">
          {{
            t('processStatus.emissionCounts', {
              recorded: status.data.value.emissions.recorded,
              failed: status.data.value.emissions.failed,
              skipped: status.data.value.emissions.skipped,
            })
          }}
        </p>
        <p
          v-if="(emissions.data.value ?? []).length === 0"
          key="none"
          class="text-sm text-secondary"
        >
          {{ t('processStatus.noEmissionProblems') }}
        </p>
        <div v-else key="table" class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processStatus.event') }}</th>
                <th>{{ t('processStatus.businessKey') }}</th>
                <th>{{ t('processStatus.outcome') }}</th>
                <th>{{ t('processStatus.reason') }}</th>
                <th>{{ t('processStatus.created') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in emissions.data.value" :key="row.id">
                <td>{{ t(`processStatus.eventKinds.${row.eventKind}`) }}</td>
                <td class="font-mono">{{ row.businessKey }}</td>
                <td>{{ t(`processStatus.emissionStatuses.${row.status}`) }}</td>
                <td>{{ row.reasonCode }}</td>
                <td>{{ formatWhen(row.createdDate, locale) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>

      <PanelCard
        :title="t('processStatus.definitions')"
        :level="2"
        compact
        data-testid="status-definitions"
      >
        <template #icon>
          <Workflow class="size-4" />
        </template>
        <template #actions>
          <span class="badge badge-primary badge-sm font-mono tabular-nums">
            {{ status.data.value.definitions.length }}
          </span>
        </template>
        <div class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processStatus.process') }}</th>
                <th>{{ t('processStatus.approvedVersion') }}</th>
                <th>{{ t('processStatus.instancesStarted') }}</th>
                <th>{{ t('processStatus.lastStarted') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in status.data.value.definitions" :key="row.definitionKey">
                <td :title="row.definitionKey">
                  {{ definitionLabel(row.definitionName, row.definitionKey) }}
                </td>
                <td class="font-mono tabular-nums">{{ row.approvedVersion ?? '' }}</td>
                <td class="font-mono tabular-nums">{{ row.instancesStarted }}</td>
                <td>{{ formatWhen(row.lastStarted, locale) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>

      <PanelCard
        v-if="mayStatistics"
        :title="t('processStatus.processSteps')"
        :level="2"
        compact
        data-testid="status-processes"
      >
        <template #icon>
          <GitBranch class="size-4" />
        </template>
        <p
          v-if="statistics.isError.value"
          key="failed"
          role="alert"
          class="alert alert-error text-sm"
          data-testid="status-processes-failed"
        >
          {{ t('processStatus.processStepsFailed') }}
        </p>
        <div
          v-else-if="statistics.isPending.value"
          key="loading"
          class="skeleton h-32 w-full"
          role="status"
          :aria-label="t('crud.loading')"
        ></div>
        <p
          v-else-if="(statistics.data.value ?? []).length === 0"
          key="none"
          class="text-sm text-secondary"
        >
          {{ t('processStatus.noProcessSteps') }}
        </p>
        <div v-else key="table" class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processStatus.process') }}</th>
                <th>{{ t('processStatus.stepColumn') }}</th>
                <th>{{ t('processStatus.running') }}</th>
                <th>{{ t('processStatus.completedDay') }}</th>
                <th>{{ t('processStatus.overdueColumn') }}</th>
                <th>{{ t('processStatus.incidentsColumn') }}</th>
                <th>{{ t('processStatus.averageInStep') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="row in statistics.data.value"
                :key="`${row.definitionKey}/${row.stepName}`"
                :class="{ 'font-semibold': row.stepName === '' }"
                :data-testid="`status-process-${row.definitionKey}-${row.stepName}`"
              >
                <td>{{ row.stepName === '' ? (row.definitionName ?? row.definitionKey) : '' }}</td>
                <td :class="{ 'ps-6': row.stepName !== '' }">{{ row.stepName }}</td>
                <td class="font-mono tabular-nums">
                  <RouterLink v-if="row.running > 0" class="link" :to="target(row, {})">{{
                    row.running
                  }}</RouterLink>
                  <span v-else>{{ row.running }}</span>
                </td>
                <td class="font-mono tabular-nums">{{ row.completedLast24Hours }}</td>
                <td class="font-mono tabular-nums">
                  <RouterLink
                    v-if="row.overdue > 0"
                    class="link"
                    :to="target(row, { overdue: true })"
                    >{{ row.overdue }}</RouterLink
                  >
                  <span v-else>{{ row.overdue }}</span>
                </td>
                <td class="font-mono tabular-nums">
                  <RouterLink
                    v-if="row.incidents > 0"
                    class="link"
                    :to="target(row, { hasIncident: true })"
                    >{{ row.incidents }}</RouterLink
                  >
                  <span v-else>{{ row.incidents }}</span>
                </td>
                <td>{{ minutes(row.averageMinutesInStep) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>
    </template>
  </section>
</template>
