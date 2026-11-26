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
import { GitBranch, ShieldAlert } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import PanelCard from '../components/PanelCard.vue'
import { useBeatBack } from '../story/beatBack'
import { useToasts } from '../stores/toasts'
import BpmnPreview from './BpmnPreview.vue'
import CaseDecisionLog from '../cases/detail/CaseDecisionLog.vue'
import { definitionLabel } from './definitionName'
import { useDiagramDetails } from './useDiagramDetails'
import { searchApi, searchKey, type SearchRow } from './searchApi'
import { completePermission, taskApi, taskListKey } from './taskApi'
import {
  formatWhen,
  historyMarkers,
  instanceApi,
  instanceDetailKey,
  incidentPermission,
  instanceKey,
  startPermission,
  stateClass,
  variableTypeKeys,
} from './instanceApi'
import ApiAlert from '../components/ApiAlert.vue'
import BackLink from '../components/BackLink.vue'
import EmptyState from '../components/EmptyState.vue'

const props = defineProps<{ instanceId?: number; hosted?: boolean }>()

const emit = defineEmits<{ back: [] }>()

const { t, locale } = useI18n()
const route = useRoute()

useBeatBack(() =>
  props.hosted
    ? {
        label: t('nav.adminProcessInstances'),
        testid: 'instance-story-back',
        run: () => emit('back'),
      }
    : undefined,
)
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const id = computed(() => props.instanceId ?? Number(route.params.id))
const allowed = computed(() => hasPermission(me.data.value, startPermission))

const detail = useQuery({
  queryKey: computed(() => instanceDetailKey(id.value)),
  queryFn: () => instanceApi.get(id.value),
  enabled: computed(() => allowed.value && Number.isInteger(id.value) && id.value > 0),
  refetchInterval: 10_000,
  retry: false,
})

const markers = computed(() =>
  detail.data.value
    ? historyMarkers(detail.data.value)
    : { completed: [], active: [], incident: [] },
)

const mayComplete = computed(() => hasPermission(me.data.value, completePermission))

const agentRunId = computed(() => {
  const raw = detail.data.value?.variables.find(
    (variable) => variable.name === 'rootRunId' || variable.name.endsWith('_rootRunId'),
  )?.value
  const parsed = Number(raw)

  return raw !== undefined && Number.isInteger(parsed) && parsed > 0 ? parsed : null
})

const tasks = useQuery({
  queryKey: taskListKey,
  queryFn: () => taskApi.list(),
  enabled: mayComplete,
  staleTime: 10_000,
  retry: false,
})

const running = computed(() => detail.data.value?.instance.state === 'ACTIVE')

const waitingRows = useQuery({
  queryKey: computed(() => [...searchKey, 'instance', id.value] as const),
  queryFn: () =>
    searchApi.search({
      businessKey: detail.data.value!.instance.businessKey,
      state: 'running',
      limit: 20,
    }),
  enabled: computed(() => allowed.value && running.value),
  staleTime: 10_000,
  retry: false,
})

const details = useDiagramDetails(
  () => detail.data.value,
  () => (Array.isArray(tasks.data.value) ? tasks.data.value : undefined),
  () =>
    (Array.isArray(waitingRows.data.value?.rows)
      ? (waitingRows.data.value.rows as SearchRow[])
      : []
    ).find((row) => row.instanceId === id.value) ?? null,
)

const mayCancel = computed(() => hasPermission(me.data.value, incidentPermission))
const cancelReason = ref('')

const cancel = useMutation({
  mutationFn: () => instanceApi.cancel(id.value, cancelReason.value.trim()),
  onSuccess: () => {
    toasts.success(t('processInstances.cancelled'))
    cancelReason.value = ''
    void client.invalidateQueries({ queryKey: instanceKey })
  },
  onError: (error) => toasts.apiError(error),
})

const retry = useMutation({
  mutationFn: (incidentId: string) => instanceApi.retry(id.value, incidentId),
  onSuccess: () => {
    toasts.success(t('processInstances.retried'))
    void client.invalidateQueries({ queryKey: instanceKey })
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminProcessInstance-page">
    <h1 v-if="!hosted" class="flex items-center gap-2 text-lg font-semibold">
      <GitBranch class="size-4" aria-hidden="true" />
      {{ t('processInstances.detailTitle') }}
    </h1>

    <div v-if="!hosted">
      <BackLink :to="{ name: 'adminProcessInstances' }" data-testid="instance-back">{{
        t('processInstances.back')
      }}</BackLink>
    </div>

    <div
      v-if="me.isSuccess.value && !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="instance-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('processInstances.denied') }}</span>
    </div>

    <ApiAlert v-else-if="detail.isError.value" key="failed" data-testid="instance-failed">
      {{ t('processInstances.failed') }}
    </ApiAlert>

    <div
      v-else-if="detail.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="instance-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-24 w-full"></div>
      <div class="skeleton h-64 w-full"></div>
    </div>

    <template v-else-if="detail.data.value">
      <PanelCard :title="t('processInstances.detailTitle')" compact :level="2">
        <template #icon>
          <GitBranch class="size-4" />
        </template>
        <template #actions>
          <span class="badge badge-sm" :class="stateClass(detail.data.value.instance.state)">{{
            t(`processInstances.states.${detail.data.value.instance.state}`)
          }}</span>
        </template>
        <dl
          class="grid grid-cols-[max-content_1fr] gap-x-4 gap-y-1 text-sm"
          data-testid="instance-summary"
        >
          <dt class="text-secondary">{{ t('processInstances.definition') }}</dt>
          <dd :title="detail.data.value.instance.definitionKey">
            {{
              definitionLabel(
                detail.data.value.instance.definitionName,
                detail.data.value.instance.definitionKey,
              )
            }}
            {{ t('process.versionLabel', { version: detail.data.value.versionNumber }) }}
          </dd>
          <dt class="text-secondary">{{ t('processInstances.businessKey') }}</dt>
          <dd>{{ detail.data.value.instance.businessKey }}</dd>
          <dt class="text-secondary">{{ t('processInstances.state') }}</dt>
          <dd>
            <span class="badge badge-sm" :class="stateClass(detail.data.value.instance.state)">{{
              t(`processInstances.states.${detail.data.value.instance.state}`)
            }}</span>
          </dd>
          <dt class="text-secondary">{{ t('processInstances.startedBy') }}</dt>
          <dd>{{ detail.data.value.instance.startedUser }}</dd>
          <dt class="text-secondary">{{ t('processInstances.started') }}</dt>
          <dd>{{ formatWhen(detail.data.value.instance.createdDate, locale) }}</dd>
        </dl>
      </PanelCard>

      <CaseDecisionLog
        v-if="/^\d+$/.test(detail.data.value.instance.businessKey)"
        :case-id="Number(detail.data.value.instance.businessKey)"
        :process-instance-id="detail.data.value.instance.instanceId"
      />

      <ApiAlert
        v-if="!detail.data.value.engineReachable"
        kind="warning"
        data-testid="instance-engine-down"
      >
        {{ t('processInstances.engineDown') }}
      </ApiAlert>

      <PanelCard
        v-if="detail.data.value.diagramXml"
        :title="t('processInstances.diagram')"
        compact
        :level="2"
      >
        <p class="text-base-content/70 flex gap-3 text-xs">
          <span class="inline-flex items-center gap-1"
            ><span class="bg-success inline-block size-2 rounded-full" aria-hidden="true"></span
            >{{ t('processInstances.legendCompleted') }}</span
          >
          <span class="inline-flex items-center gap-1"
            ><span class="bg-info inline-block size-2 rounded-full" aria-hidden="true"></span
            >{{ t('processInstances.legendActive') }}</span
          >
          <span class="inline-flex items-center gap-1"
            ><span class="bg-error inline-block size-2 rounded-full" aria-hidden="true"></span
            >{{ t('processInstances.legendIncident') }}</span
          >
        </p>
        <BpmnPreview :xml="detail.data.value.diagramXml" :markers="markers" :details="details" />
      </PanelCard>

      <PanelCard
        v-if="mayCancel && detail.data.value.instance.state === 'ACTIVE'"
        :title="t('processInstances.cancelTitle')"
        compact
        :level="2"
        data-testid="instance-cancel"
      >
        <p class="text-sm text-secondary">{{ t('processInstances.cancelHint') }}</p>
        <div class="flex flex-wrap items-end gap-2">
          <label class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('processInstances.cancelReason') }}</span>
            <input
              v-model="cancelReason"
              type="text"
              maxlength="2000"
              class="input input-sm w-96"
              data-testid="instance-cancel-reason"
            />
          </label>
          <button
            type="button"
            class="btn btn-sm btn-warning"
            :disabled="cancel.isPending.value || cancelReason.trim() === ''"
            data-testid="instance-cancel-button"
            @click="cancel.mutate()"
          >
            {{ t('processInstances.cancel') }}
          </button>
        </div>
      </PanelCard>

      <PanelCard
        :title="t('processInstances.incidents')"
        compact
        :level="2"
        data-testid="instance-incidents"
      >
        <EmptyState v-if="detail.data.value.incidents.length === 0">{{
          t('processInstances.noIncidents')
        }}</EmptyState>
        <div v-else class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm table-zebra">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processInstances.activity') }}</th>
                <th>{{ t('processInstances.type') }}</th>
                <th>{{ t('processInstances.message') }}</th>
                <th>{{ t('processInstances.raised') }}</th>
                <th>{{ t('processInstances.status') }}</th>
                <th>
                  <span class="sr-only">{{ t('processInstances.retry') }}</span>
                </th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="incident in detail.data.value.incidents" :key="incident.id">
                <td>{{ incident.activityId }}</td>
                <td>{{ incident.type }}</td>
                <td>{{ incident.message }}</td>
                <td>{{ formatWhen(incident.timestamp, locale) }}</td>
                <td>
                  {{
                    incident.open
                      ? t('processInstances.incidentOpen')
                      : t('processInstances.incidentResolved')
                  }}
                </td>
                <td>
                  <button
                    v-if="incident.canRetry"
                    type="button"
                    class="btn btn-xs btn-warning"
                    :disabled="retry.isPending.value"
                    :data-testid="`incident-retry-${incident.id}`"
                    @click="retry.mutate(incident.id)"
                  >
                    {{ t('processInstances.retry') }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>

      <PanelCard
        :title="t('processInstances.timeline')"
        compact
        :level="2"
        data-testid="instance-timeline"
      >
        <div class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm table-zebra">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processInstances.activity') }}</th>
                <th>{{ t('processInstances.type') }}</th>
                <th>{{ t('processInstances.started') }}</th>
                <th>{{ t('processInstances.ended') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(activity, index) in detail.data.value.activities" :key="index">
                <td>{{ activity.name ?? activity.activityId }}</td>
                <td>
                  {{ activity.type
                  }}<span v-if="activity.cancelled"> ({{ t('processInstances.canceled') }})</span>
                </td>
                <td>{{ formatWhen(activity.startTime, locale) }}</td>
                <td>{{ formatWhen(activity.endTime, locale) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>

      <PanelCard
        :title="t('processInstances.steps')"
        compact
        :level="2"
        data-testid="instance-steps"
      >
        <EmptyState v-if="detail.data.value.steps.length === 0">{{
          t('processInstances.noSteps')
        }}</EmptyState>
        <div v-else class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm table-zebra">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processInstances.topic') }}</th>
                <th>{{ t('processInstances.status') }}</th>
                <th>{{ t('processInstances.attempts') }}</th>
                <th>{{ t('processInstances.code') }}</th>
                <th>{{ t('processInstances.acknowledged') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(step, index) in detail.data.value.steps" :key="index">
                <td>
                  {{ step.topic }}
                  <span v-if="step.correlationId" class="text-base-content/60 block text-xs">
                    {{ t('processInstances.agentRun', { key: step.correlationId }) }}
                  </span>
                </td>
                <td>{{ t(`processInstances.stepStatuses.${step.status}`) }}</td>
                <td>{{ step.attempts }}</td>
                <td>{{ step.errorCode }}</td>
                <td>
                  {{
                    step.acknowledgedDate
                      ? formatWhen(step.acknowledgedDate, locale)
                      : t('processInstances.notYet')
                  }}
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>

      <PanelCard
        :title="t('processInstances.variables')"
        compact
        :level="2"
        data-testid="instance-variables"
      >
        <RouterLink
          v-if="agentRunId !== null"
          class="link text-sm"
          :to="{ name: 'adminAskJoobyRun', params: { rootRunId: agentRunId } }"
          data-testid="instance-agent-run"
        >
          {{ t('processInstances.askJoobyRun') }}
        </RouterLink>
        <EmptyState v-if="detail.data.value.variables.length === 0">{{
          t('processInstances.noVariables')
        }}</EmptyState>
        <div v-else class="max-w-full min-w-0 overflow-x-auto">
          <table class="table table-sm table-zebra">
            <thead class="bg-base-200 text-base-content">
              <tr>
                <th>{{ t('processInstances.name') }}</th>
                <th>{{ t('processInstances.type') }}</th>
                <th>{{ t('processInstances.value') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="variable in detail.data.value.variables" :key="variable.name">
                <td>{{ variable.name }}</td>
                <td>{{ t(variableTypeKeys[variable.typeId] ?? variableTypeKeys[1]!) }}</td>
                <td class="max-w-md break-words">{{ variable.value }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </PanelCard>
    </template>
  </section>
</template>
