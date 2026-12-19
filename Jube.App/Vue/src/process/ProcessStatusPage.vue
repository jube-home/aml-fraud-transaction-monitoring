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
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import FieldHelp from '../components/FieldHelp.vue'
import GridSection from '../components/GridSection.vue'
import LoadingBlock from '../components/LoadingBlock.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import { directionFor } from '../i18n'
import * as grids from './statusGrid'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { Activity, ClipboardCheck, Gauge, Inbox, ListChecks } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import DecisionWaitingPanel from '../models/DecisionWaitingPanel.vue'
import PanelCard from '../components/PanelCard.vue'
import StatCard from '../components/StatCard.vue'
import { useToasts } from '../stores/toasts'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { formatWhen } from './instanceApi'
import type { ProcessMapLink } from './mapApi'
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

defineProps<{ instances?: ProcessMapLink }>()

const { t, locale } = useI18n()
const toasts = useToasts()
const expandLabels = useGridExpandLabels()
const pagerLabels = usePagerLabels()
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

const router = useRouter()
const backlogRows = computed(() => (status.data.value?.backlog ?? []).map((row) => ({ ...row })))
const deadRows = computed(() => (dead.data.value ?? []).map((row) => ({ ...row })))
const emissionRows = computed(() => (emissions.data.value ?? []).map((row) => ({ ...row })))

const direction = computed(() => directionFor(locale.value))
const gridContext = computed(() => ({ t, locale: locale.value }))

function statisticLink(row: StepStatistic, extra: Parameters<typeof searchLink>[0]) {
  const to = target(row, extra)

  return { href: router.resolve(to).href, open: () => void router.push(to) }
}

const backlogColumns = computed(() => grids.backlogColumns(gridContext.value, span))
const deadColumns = computed(() =>
  grids.deadColumns(gridContext.value, mayRequeue.value, requeue.isPending.value),
)
const emissionColumns = computed(() => grids.emissionColumns(gridContext.value))
const definitionColumns = computed(() => grids.definitionColumns(gridContext.value))
const definitionRows = computed(() => grids.definitionRows(status.data.value?.definitions ?? []))
const stepColumns = computed(() => grids.stepColumns(gridContext.value, statisticLink, minutes))
const childStepColumns = computed(() =>
  grids.stepColumns(gridContext.value, statisticLink, minutes, t('processStatus.stepColumn')),
)
const stepRows = computed(() => {
  const parents = new Map<string, StepStatistic & { key: string; steps: object[] }>()
  const rows = statistics.data.value ?? []

  for (const row of rows.filter((item) => item.stepName === ''))
    parents.set(row.definitionKey, { ...row, key: `${row.definitionKey}/`, steps: [] })

  for (const row of rows.filter((item) => item.stepName !== ''))
    parents
      .get(row.definitionKey)
      ?.steps.push({ ...row, key: `${row.definitionKey}/${row.stepName}` })

  return [...parents.values()]
})

function stepsOf(row: unknown): object[] {
  return (row as { steps?: object[] } | undefined)?.steps ?? []
}

function stepTestId(data: object): string {
  const row = data as StepStatistic

  return `status-process-${row.definitionKey}-${row.stepName}`
}

function onDeadAction(event: GridActionEvent): void {
  if (event.id === 'requeue') requeue.mutate((event.row as { id: number }).id)
}
</script>

<template>
  <section
    class="flex min-w-0 flex-col gap-4 [--grid-port:24rem]"
    data-testid="adminProcessStatus-page"
  >
    <h1 class="sr-only">{{ t('processStatus.title') }}</h1>

    <ApiAlert
      v-if="me.isSuccess.value && !allowed"
      key="denied"
      kind="denied"
      data-testid="status-denied"
    >
      {{ t('processStatus.denied') }}
    </ApiAlert>

    <ApiAlert v-else-if="status.isError.value" key="failed" data-testid="status-failed">
      {{ t('processStatus.loadFailed') }}
    </ApiAlert>

    <LoadingBlock
      v-else-if="me.isPending.value || (allowed && status.isPending.value)"
      key="loading"
      :blocks="['h-24', 'h-48']"
      data-testid="status-loading"
    />

    <template v-else-if="status.data.value">
      <PanelCard :level="2" compact data-testid="status-overview">
        <template #icon>
          <Activity class="size-4" />
        </template>
        <template #actions>
          <FieldHelp :label="t('processStatus.title')" :text="t('processStatus.hint')" />
        </template>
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
              <StatCard :title="t('processStatus.active')"
                >{{ status.data.value.load.activeInstances }}
              </StatCard>
              <StatCard :title="t('processStatus.completedDay')">
                {{ status.data.value.load.completedLastDay }}
              </StatCard>
              <StatCard :title="t('processStatus.openIncidents')">
                <span :class="status.data.value.load.openIncidents > 0 ? 'text-error' : ''">
                  {{ status.data.value.load.openIncidents }}
                </span>
                <template #more>
                  <div
                    v-if="instances && status.data.value.load.openIncidents > 0"
                    class="stat-desc"
                  >
                    <a
                      class="link"
                      :href="instances.href"
                      data-testid="status-view-instances"
                      @click.left.exact.prevent="instances.open()"
                    >
                      {{ t('processStatus.viewInstances') }}
                    </a>
                  </div>
                </template>
              </StatCard>
            </template>
          </div>
        </div>
      </PanelCard>

      <DecisionWaitingPanel />

      <GridSection :title="t('processStatus.backlog')" data-testid="status-backlog">
        <template #actions>
          <span class="badge badge-sm font-mono tabular-nums badge-primary">{{
            status.data.value.backlog.length
          }}</span>
        </template>
        <EmptyState v-if="status.data.value.backlog.length === 0" key="none">
          {{ t('processStatus.noBacklog') }}
        </EmptyState>
        <DataGrid
          v-else
          key="table"
          auto-height
          :columns="backlogColumns"
          :rows="backlogRows"
          :direction="direction"
          :empty-text="t('processStatus.noBacklog')"
          :label="t('processStatus.backlog')"
          row-key="topic"
        />
      </GridSection>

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

      <GridSection :title="t('processStatus.deadLetters')" data-testid="status-dead">
        <template #actions>
          <span
            class="badge badge-sm font-mono tabular-nums"
            :class="(dead.data.value ?? []).length > 0 ? 'badge-error' : 'badge-primary'"
          >
            {{ (dead.data.value ?? []).length }}
          </span>
        </template>
        <EmptyState v-if="(dead.data.value ?? []).length === 0" key="none">
          {{ t('processStatus.noDead') }}
        </EmptyState>
        <DataGrid
          v-else
          key="table"
          auto-height
          :columns="deadColumns"
          :rows="deadRows"
          :direction="direction"
          :empty-text="t('processStatus.noDead')"
          :label="t('processStatus.deadLetters')"
          row-key="id"
          @action="onDeadAction"
        />
      </GridSection>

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

      <GridSection :title="t('processStatus.emissions')" data-testid="status-emissions">
        <p class="text-sm">
          {{
            t('processStatus.emissionCounts', {
              recorded: status.data.value.emissions.recorded,
              failed: status.data.value.emissions.failed,
              skipped: status.data.value.emissions.skipped,
            })
          }}
        </p>
        <EmptyState v-if="(emissions.data.value ?? []).length === 0" key="none">
          {{ t('processStatus.noEmissionProblems') }}
        </EmptyState>
        <DataGrid
          v-else
          key="table"
          auto-height
          :columns="emissionColumns"
          :rows="emissionRows"
          :direction="direction"
          :empty-text="t('processStatus.noEmissionProblems')"
          :label="t('processStatus.emissions')"
          row-key="id"
        />
      </GridSection>

      <GridSection :title="t('processStatus.definitions')" data-testid="status-definitions">
        <template #actions>
          <span class="badge badge-sm font-mono tabular-nums badge-primary">{{
            status.data.value.definitions.length
          }}</span>
        </template>
        <DataGrid
          auto-height
          :page-size="10"
          :columns="definitionColumns"
          :rows="definitionRows"
          :direction="direction"
          :empty-text="t('processStatus.none')"
          :label="t('processStatus.definitions')"
          row-key="definitionKey"
        />
      </GridSection>

      <GridSection
        v-if="mayStatistics"
        :title="t('processStatus.processSteps')"
        data-testid="status-processes"
      >
        <ApiAlert
          v-if="statistics.isError.value"
          key="failed"
          data-testid="status-processes-failed"
        >
          {{ t('processStatus.processStepsFailed') }}
        </ApiAlert>
        <LoadingBlock v-else-if="statistics.isPending.value" key="loading" :blocks="['h-32']" />
        <EmptyState v-else-if="(statistics.data.value ?? []).length === 0" key="none">
          {{ t('processStatus.noProcessSteps') }}
        </EmptyState>
        <DataGrid
          v-else
          key="table"
          auto-height
          :page-size="25"
          :pager-labels="pagerLabels"
          :expand-labels="expandLabels"
          :columns="stepColumns"
          :rows="stepRows"
          :direction="direction"
          :empty-text="t('processStatus.noProcessSteps')"
          :label="t('processStatus.processSteps')"
          row-key="key"
          :row-test-id="stepTestId"
        >
          <template #summary="{ row }">
            <DataGrid
              v-if="stepsOf(row).length > 0"
              auto-height
              :columns="childStepColumns"
              :rows="stepsOf(row)"
              :direction="direction"
              :empty-text="t('processStatus.noProcessSteps')"
              :label="t('processStatus.processSteps')"
              row-key="key"
              :row-test-id="stepTestId"
            />
            <EmptyState v-else>{{ t('processStatus.noProcessSteps') }}</EmptyState>
          </template>
        </DataGrid>
      </GridSection>
    </template>
  </section>
</template>
