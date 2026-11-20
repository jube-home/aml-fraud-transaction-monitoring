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
import {computed} from 'vue'
import {useI18n} from 'vue-i18n'
import {RouterLink} from 'vue-router'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {Activity} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import DecisionWaitingPanel from '../components/DecisionWaitingPanel.vue'
import FieldHelp from '../components/FieldHelp.vue'
import {useToasts} from '../stores/toasts'
import {definitionLabel} from './definitionName'
import {formatWhen} from './instanceApi'
import {searchApi, searchLink, searchPermission, statisticsKey, type StepStatistic} from './searchApi'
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

const {t, locale} = useI18n()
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

const mayStatistics = computed(() => allowed.value && hasPermission(me.data.value, searchPermission))

const statistics = useQuery({
  queryKey: statisticsKey,
  queryFn: () => searchApi.statistics(),
  enabled: mayStatistics,
  refetchInterval: 30_000,
  retry: false,
})

function minutes(value: number | null): string {
  return value === null ? t('processStatus.none') : t('processStatus.durations.minutes', {n: Math.round(value)})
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
    void client.invalidateQueries({queryKey: statusKey})
  },
  onError: (error) => toasts.apiError(error),
})

function span(seconds: number | null): string {
  if (seconds === null) return t('processStatus.none')

  const {unit, value}: Duration = duration(seconds)

  return t(`processStatus.durations.${unit}`, {n: value})
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcessStatus-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <Activity class="size-4" aria-hidden="true"/>
      {{ t('processStatus.title') }}
      <FieldHelp :label="t('processStatus.title')" :text="t('processStatus.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="status-denied">
      {{ t('processStatus.denied') }}
    </p>

    <p v-else-if="status.isError.value" role="alert" class="alert alert-error text-sm" data-testid="status-failed">
      {{ t('processStatus.loadFailed') }}
    </p>

    <template v-else-if="status.data.value">
      <section class="flex min-w-0 flex-col gap-1" data-testid="status-engine">
        <h2 class="text-base font-semibold">{{ t('processStatus.engine') }}</h2>
        <p class="flex flex-wrap items-center gap-2 text-sm">
          <span class="badge badge-sm" :class="engineHealthy(status.data.value.engine) ? 'badge-success' : 'badge-error'">
            {{ engineHealthy(status.data.value.engine) ? t('processStatus.healthy') : t('processStatus.unhealthy') }}
          </span>
          <span v-if="status.data.value.engine.version">
            {{ t('processStatus.version') }}: {{ status.data.value.engine.version }}
          </span>
          <span>{{ t('processStatus.roundTrip', {ms: status.data.value.engine.roundTripMilliseconds}) }}</span>
        </p>
        <p v-if="status.data.value.engine.problem" role="alert" class="text-sm" data-testid="status-problem">
          {{ status.data.value.engine.problem }}
        </p>
      </section>

      <section class="flex min-w-0 flex-col gap-1" data-testid="status-load">
        <h2 class="text-base font-semibold">{{ t('processStatus.load') }}</h2>
        <p v-if="status.data.value.load === null" class="text-base-content/70 text-sm">
          {{ t('processStatus.loadMissing') }}
        </p>
        <dl v-else class="grid grid-cols-[max-content_1fr] gap-x-3 gap-y-1 text-sm">
          <dt>{{ t('processStatus.active') }}</dt>
          <dd>{{ status.data.value.load.activeInstances }}</dd>
          <dt>{{ t('processStatus.completedDay') }}</dt>
          <dd>{{ status.data.value.load.completedLastDay }}</dd>
          <dt>{{ t('processStatus.openIncidents') }}</dt>
          <dd>
            {{ status.data.value.load.openIncidents }}
            <RouterLink v-if="status.data.value.load.openIncidents > 0" class="link text-xs"
                        :to="{name: 'adminProcessInstances'}">{{ t('processStatus.viewInstances') }}
            </RouterLink>
          </dd>
        </dl>
      </section>

      <DecisionWaitingPanel/>

      <section class="flex min-w-0 flex-col gap-1" data-testid="status-backlog">
        <h2 class="text-base font-semibold">{{ t('processStatus.backlog') }}</h2>
        <p v-if="status.data.value.backlog.length === 0" class="text-base-content/70 text-sm">
          {{ t('processStatus.noBacklog') }}
        </p>
        <div v-else class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="text-base-content">
            <tr>
              <th>{{ t('processStatus.topic') }}</th>
              <th>{{ t('processStatus.waiting') }}</th>
              <th>{{ t('processStatus.locked') }}</th>
              <th>{{ t('processStatus.oldestWait') }}</th>
            </tr>
            </thead>
            <tbody>
            <tr v-for="row in status.data.value.backlog" :key="row.topic">
              <td>{{ row.topic }}</td>
              <td>{{ row.waiting }}</td>
              <td>{{ row.locked }}</td>
              <td>{{ span(row.oldestWaitingSeconds) }}</td>
            </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="flex min-w-0 flex-col gap-1" data-testid="status-queue">
        <h2 class="text-base font-semibold">{{ t('processStatus.queue') }}</h2>
        <dl class="grid grid-cols-[max-content_1fr] gap-x-3 gap-y-1 text-sm">
          <dt>{{ t('processStatus.pending') }}</dt>
          <dd>{{ status.data.value.outbox.pending }}</dd>
          <dt>{{ t('processStatus.processing') }}</dt>
          <dd>{{ status.data.value.outbox.processing }}</dd>
          <dt>{{ t('processStatus.done') }}</dt>
          <dd>{{ status.data.value.outbox.done }}</dd>
          <dt>{{ t('processStatus.dead') }}</dt>
          <dd data-testid="status-dead-count">{{ status.data.value.outbox.dead }}</dd>
          <dt>{{ t('processStatus.oldestPending') }}</dt>
          <dd>{{ span(status.data.value.outbox.oldestPendingSeconds) }}</dd>
        </dl>
      </section>

      <section class="flex min-w-0 flex-col gap-1" data-testid="status-dead">
        <h2 class="text-base font-semibold">{{ t('processStatus.deadLetters') }}</h2>
        <p v-if="(dead.data.value ?? []).length === 0" class="text-base-content/70 text-sm">
          {{ t('processStatus.noDead') }}
        </p>
        <div v-else class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="text-base-content">
            <tr>
              <th>{{ t('processStatus.event') }}</th>
              <th>{{ t('processStatus.businessKey') }}</th>
              <th>{{ t('processStatus.attempts') }}</th>
              <th>{{ t('processStatus.reason') }}</th>
              <th>{{ t('processStatus.created') }}</th>
              <th><span class="sr-only">{{ t('processStatus.requeue') }}</span></th>
            </tr>
            </thead>
            <tbody>
            <tr v-for="row in dead.data.value" :key="row.id">
              <td>{{ t(`processStatus.eventKinds.${row.eventKind}`) }}</td>
              <td>{{ row.businessKey }}</td>
              <td>{{ row.attempts }}</td>
              <td>{{ row.reasonCode }}</td>
              <td>{{ formatWhen(row.createdDate, locale) }}</td>
              <td>
                <button v-if="mayRequeue" type="button" class="btn btn-xs btn-warning"
                        :disabled="requeue.isPending.value" :data-testid="`requeue-${row.id}`"
                        @click="requeue.mutate(row.id)">
                  {{ t('processStatus.requeue') }}
                </button>
              </td>
            </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section v-if="(status.data.value.decisionLog?.outstanding ?? 0) > 0" class="flex min-w-0 flex-col gap-1"
               data-testid="status-decision-log">
        <h2 class="text-base font-semibold">{{ t('decisionLog.statusTitle') }}</h2>
        <p role="alert" class="text-warning text-sm" data-testid="status-decision-log-outstanding">
          {{
            t('decisionLog.statusOutstanding', {
              count: status.data.value.decisionLog.outstanding,
              exhausted: status.data.value.decisionLog.exhausted,
            })
          }}
        </p>
      </section>

      <section class="flex min-w-0 flex-col gap-1" data-testid="status-emissions">
        <h2 class="text-base font-semibold">{{ t('processStatus.emissions') }}</h2>
        <p class="text-sm">
          {{
            t('processStatus.emissionCounts', {
              recorded: status.data.value.emissions.recorded,
              failed: status.data.value.emissions.failed,
              skipped: status.data.value.emissions.skipped,
            })
          }}
        </p>
        <p v-if="(emissions.data.value ?? []).length === 0" class="text-base-content/70 text-sm">
          {{ t('processStatus.noEmissionProblems') }}
        </p>
        <div v-else class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="text-base-content">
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
              <td>{{ row.businessKey }}</td>
              <td>{{ t(`processStatus.emissionStatuses.${row.status}`) }}</td>
              <td>{{ row.reasonCode }}</td>
              <td>{{ formatWhen(row.createdDate, locale) }}</td>
            </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="flex min-w-0 flex-col gap-1" data-testid="status-steps">
        <h2 class="text-base font-semibold">{{ t('processStatus.steps') }}</h2>
        <dl class="grid grid-cols-[max-content_1fr] gap-x-3 gap-y-1 text-sm">
          <dt>{{ t('processStatus.completed') }}</dt>
          <dd>{{ status.data.value.steps.completed }}</dd>
          <dt>{{ t('processStatus.modelledErrors') }}</dt>
          <dd>{{ status.data.value.steps.modelledErrors }}</dd>
          <dt>{{ t('processStatus.failedLabel') }}</dt>
          <dd>{{ status.data.value.steps.failed }}</dd>
          <dt>{{ t('processStatus.running') }}</dt>
          <dd>{{ status.data.value.steps.running }}</dd>
          <dt>{{ t('processStatus.unacknowledged') }}</dt>
          <dd>{{ status.data.value.steps.unacknowledged }}</dd>
        </dl>
        <p class="text-base-content/70 text-sm">{{ t('processStatus.hooks', {count: status.data.value.enabledHooks}) }}</p>
      </section>

      <section class="flex min-w-0 flex-col gap-1" data-testid="status-definitions">
        <h2 class="text-base font-semibold">{{ t('processStatus.definitions') }}</h2>
        <div class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="text-base-content">
            <tr>
              <th>{{ t('processStatus.process') }}</th>
              <th>{{ t('processStatus.approvedVersion') }}</th>
              <th>{{ t('processStatus.instancesStarted') }}</th>
              <th>{{ t('processStatus.lastStarted') }}</th>
            </tr>
            </thead>
            <tbody>
            <tr v-for="row in status.data.value.definitions" :key="row.definitionKey">
              <td :title="row.definitionKey">{{ definitionLabel(row.definitionName, row.definitionKey) }}</td>
              <td>{{ row.approvedVersion ?? '' }}</td>
              <td>{{ row.instancesStarted }}</td>
              <td>{{ formatWhen(row.lastStarted, locale) }}</td>
            </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section v-if="mayStatistics" class="flex min-w-0 flex-col gap-1" data-testid="status-processes">
        <h2 class="text-base font-semibold">{{ t('processStatus.processSteps') }}</h2>
        <p v-if="statistics.isError.value" role="alert" class="alert alert-error text-sm" data-testid="status-processes-failed">
          {{ t('processStatus.processStepsFailed') }}
        </p>
        <p v-else-if="(statistics.data.value ?? []).length === 0" class="text-base-content/70 text-sm">
          {{ t('processStatus.noProcessSteps') }}
        </p>
        <div v-else class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm">
            <thead class="text-base-content">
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
            <tr v-for="row in statistics.data.value" :key="`${row.definitionKey}/${row.stepName}`"
                :class="{'font-semibold': row.stepName === ''}"
                :data-testid="`status-process-${row.definitionKey}-${row.stepName}`">
              <td>{{ row.stepName === '' ? (row.definitionName ?? row.definitionKey) : '' }}</td>
              <td :class="{'ps-6': row.stepName !== ''}">{{ row.stepName }}</td>
              <td>
                <RouterLink v-if="row.running > 0" class="link" :to="target(row, {})">{{ row.running }}</RouterLink>
                <span v-else>{{ row.running }}</span>
              </td>
              <td>{{ row.completedLast24Hours }}</td>
              <td>
                <RouterLink v-if="row.overdue > 0" class="link" :to="target(row, {overdue: true})">{{ row.overdue }}</RouterLink>
                <span v-else>{{ row.overdue }}</span>
              </td>
              <td>
                <RouterLink v-if="row.incidents > 0" class="link" :to="target(row, {hasIncident: true})">{{ row.incidents }}</RouterLink>
                <span v-else>{{ row.incidents }}</span>
              </td>
              <td>{{ minutes(row.averageMinutesInStep) }}</td>
            </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="flex min-w-0 flex-col gap-1" data-testid="status-metrics">
        <h2 class="text-base font-semibold">{{ t('processStatus.counters') }}</h2>
        <p class="text-base-content/70 text-xs">
          {{ t('processStatus.since', {when: formatWhen(status.data.value.metrics.since, locale)}) }}
        </p>
        <dl class="grid grid-cols-[max-content_1fr] gap-x-3 gap-y-1 text-sm">
          <dt>{{ t('processStatus.instancesStarted') }}</dt>
          <dd>{{ status.data.value.metrics.instancesStarted }}</dd>
          <dt>{{ t('processStatus.completed') }}</dt>
          <dd>{{ status.data.value.metrics.stepsCompleted }}</dd>
          <dt>{{ t('processStatus.modelledErrors') }}</dt>
          <dd>{{ status.data.value.metrics.stepsModelledError }}</dd>
          <dt>{{ t('processStatus.failedLabel') }}</dt>
          <dd>{{ status.data.value.metrics.stepsFailed }}</dd>
          <dt>{{ t('processStatus.eventsHandled') }}</dt>
          <dd>{{ status.data.value.metrics.eventsDone }}</dd>
          <dt>{{ t('processStatus.eventsDeferred') }}</dt>
          <dd>{{ status.data.value.metrics.eventsDeferred }}</dd>
          <dt>{{ t('processStatus.eventsRetried') }}</dt>
          <dd>{{ status.data.value.metrics.eventsRetried }}</dd>
          <dt>{{ t('processStatus.dead') }}</dt>
          <dd>{{ status.data.value.metrics.eventsDead }}</dd>
        </dl>
      </section>
    </template>
  </section>
</template>
