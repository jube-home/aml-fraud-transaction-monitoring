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
import { computed, ref, watchEffect } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import {
  Braces,
  Clock,
  GitBranch,
  ListChecks,
  OctagonX,
  TriangleAlert,
  Workflow,
} from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import PanelCard from '../components/PanelCard.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useBeatBack } from '../story/beatBack'
import { useToasts } from '../stores/toasts'
import BpmnPreview from './BpmnPreview.vue'
import CaseDecisionLog from '../cases/detail/CaseDecisionLog.vue'
import { definitionLabel } from './definitionName'
import { processApi, processListKey } from './processApi'
import { encodeProcessAddress } from './story/processStoryPath'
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
} from './instanceApi'
import ApiAlert from '../components/ApiAlert.vue'
import BackLink from '../components/BackLink.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import { directionFor } from '../i18n'
import {
  activityColumns,
  activityRows,
  incidentColumns,
  incidentRows,
  stepColumns,
  stepRows,
  variableColumns,
  variableRows,
} from './instanceDetailGrid'
import EmptyState from '../components/EmptyState.vue'
import LoadingBlock from '../components/LoadingBlock.vue'

const props = defineProps<{ instanceId?: number; hosted?: boolean }>()

const emit = defineEmits<{ back: [] }>()

const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()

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

const definitions = useQuery({
  queryKey: processListKey,
  queryFn: () => processApi.list(),
  enabled: computed(() => !props.hosted && detail.isSuccess.value),
  staleTime: 10_000,
  retry: false,
})

watchEffect(() => {
  if (props.hosted || !detail.data.value || !Array.isArray(definitions.data.value)) return

  const key = detail.data.value.instance.definitionKey
  const owner = definitions.data.value.find((candidate) => candidate.definitionKey === key)

  if (owner === undefined) return

  void router.replace({
    name: 'adminProcesses',
    query: {
      path: encodeProcessAddress({
        definitionId: owner.id,
        branch: 'instances',
        versionId: undefined,
        instanceId: id.value,
      }),
    },
  })
})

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

useDirtyGuard(
  computed(() => cancelReason.value.trim() !== ''),
  () => t('crud.leave'),
)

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

const direction = computed(() => directionFor(locale.value))
const gridContext = computed(() => ({ t, locale: locale.value }))

const incidentGridRows = computed(() =>
  incidentRows(detail.data.value?.incidents ?? [], gridContext.value),
)
const incidentGridColumns = computed(() =>
  incidentColumns(gridContext.value, retry.isPending.value),
)
const activityGridRows = computed(() =>
  activityRows(detail.data.value?.activities ?? [], gridContext.value),
)
const activityGridColumns = computed(() => activityColumns(gridContext.value))
const stepGridRows = computed(() => stepRows(detail.data.value?.steps ?? [], gridContext.value))
const stepGridColumns = computed(() => stepColumns(gridContext.value))
const variableGridRows = computed(() =>
  variableRows(detail.data.value?.variables ?? [], gridContext.value),
)
const variableGridColumns = computed(() => variableColumns(gridContext.value))

function onIncidentAction(event: GridActionEvent): void {
  if (event.id === 'retry') retry.mutate((event.row as { id: string }).id)
}
</script>

<template>
  <section
    class="flex min-w-0 flex-col gap-4 [--grid-port:24rem]"
    data-testid="adminProcessInstance-page"
  >
    <h1 v-if="!hosted" class="flex items-center gap-2 text-lg heading-title">
      <GitBranch class="size-4" aria-hidden="true" />
      {{ t('processInstances.detailTitle') }}
    </h1>

    <div v-if="!hosted">
      <BackLink :to="{ name: 'adminProcessInstances' }" data-testid="instance-back"
        >{{ t('processInstances.back') }}
      </BackLink>
    </div>

    <ApiAlert
      v-if="me.isSuccess.value && !allowed"
      key="denied"
      kind="denied"
      data-testid="instance-denied"
    >
      {{ t('processInstances.denied') }}
    </ApiAlert>

    <ApiAlert v-else-if="detail.isError.value" key="failed" data-testid="instance-failed">
      {{ t('processInstances.failed') }}
    </ApiAlert>

    <LoadingBlock
      v-else-if="detail.isPending.value"
      key="loading"
      :blocks="['h-24', 'h-64']"
      data-testid="instance-loading"
    />

    <template v-else-if="detail.data.value">
      <PanelCard :title="hosted ? undefined : t('processInstances.detailTitle')" compact :level="2">
        <template #icon>
          <GitBranch class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-sm"
            :class="stateClass(detail.data.value.instance.state)"
            data-testid="instance-state"
            >{{ t(`processInstances.states.${detail.data.value.instance.state}`) }}</span
          >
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
        <template #icon>
          <Workflow class="size-4" />
        </template>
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
        <template #icon>
          <OctagonX class="size-4" />
        </template>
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
        <template #icon>
          <TriangleAlert class="size-4" />
        </template>
        <EmptyState v-if="detail.data.value.incidents.length === 0"
          >{{ t('processInstances.noIncidents') }}
        </EmptyState>
        <div v-else class="min-w-0">
          <DataGrid
            :columns="incidentGridColumns"
            :rows="incidentGridRows"
            :direction="direction"
            :empty-text="t('processInstances.noIncidents')"
            :label="t('processInstances.incidents')"
            row-key="id"
            @action="onIncidentAction"
          />
        </div>
      </PanelCard>

      <PanelCard
        :title="t('processInstances.timeline')"
        compact
        :level="2"
        data-testid="instance-timeline"
      >
        <template #icon>
          <Clock class="size-4" />
        </template>
        <DataGrid
          :columns="activityGridColumns"
          :rows="activityGridRows"
          :direction="direction"
          :empty-text="t('processInstances.noActivities')"
          :label="t('processInstances.timeline')"
          row-key="index"
        />
      </PanelCard>

      <PanelCard
        :title="t('processInstances.steps')"
        compact
        :level="2"
        data-testid="instance-steps"
      >
        <template #icon>
          <ListChecks class="size-4" />
        </template>
        <EmptyState v-if="detail.data.value.steps.length === 0"
          >{{ t('processInstances.noSteps') }}
        </EmptyState>
        <div v-else class="min-w-0">
          <DataGrid
            :columns="stepGridColumns"
            :rows="stepGridRows"
            :direction="direction"
            :empty-text="t('processInstances.noSteps')"
            :label="t('processInstances.steps')"
            row-key="index"
          />
        </div>
      </PanelCard>

      <PanelCard
        :title="t('processInstances.variables')"
        compact
        :level="2"
        data-testid="instance-variables"
      >
        <template #icon>
          <Braces class="size-4" />
        </template>
        <RouterLink
          v-if="agentRunId !== null"
          class="link text-sm"
          :to="{ name: 'adminAskJoobyRun', params: { rootRunId: agentRunId } }"
          data-testid="instance-agent-run"
        >
          {{ t('processInstances.askJoobyRun') }}
        </RouterLink>
        <EmptyState v-if="detail.data.value.variables.length === 0"
          >{{ t('processInstances.noVariables') }}
        </EmptyState>
        <div v-else class="min-w-0">
          <DataGrid
            :columns="variableGridColumns"
            :rows="variableGridRows"
            :direction="direction"
            :empty-text="t('processInstances.noVariables')"
            :label="t('processInstances.variables')"
            row-key="name"
          />
        </div>
      </PanelCard>
    </template>
  </section>
</template>
