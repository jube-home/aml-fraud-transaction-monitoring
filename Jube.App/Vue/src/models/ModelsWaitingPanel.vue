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
import { useRouter } from 'vue-router'
import { useQueries, useQuery, useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { analyticsApi } from '../askJoobyAnalytics/api'
import { hasPermission, meQueryOptions } from '../auth/me'
import { ApiError, useApi } from '../api/useApi'
import PanelCard from '../components/PanelCard.vue'
import ProblemAlert from '../components/ProblemAlert.vue'
import { encodeAddress, modelArea, type StoryStep } from '../story/path'
import { useApprovalDecisions } from './useApprovalDecisions'
import WaitingApproval from './WaitingApproval.vue'
import { integrityApi } from '../integrity/api'
import { approvalKindLabel } from '../integrity/labels'
import { isOverrideKind } from '../overrides/pendingScope'
import { pendingGroups, type PendingEntity } from '../integrity/model'
import TaskActions from '../process/TaskActions.vue'
import { completePermission, taskApi, taskListKey, type ProcessTask } from '../process/taskApi'
import { useProcessEngine } from '../process/useProcessEngine'
import WaitingPanel from '../components/WaitingPanel.vue'
import {
  instruction,
  instructionTitle,
  ordered,
  processName,
  taskHolder,
  type WaitingItem,
} from '../components/waitingGrid'

const approvalPermissions = [44, 45]

const { t, te } = useI18n()
const router = useRouter()
const me = useQuery(meQueryOptions)
const client = useQueryClient()
const refreshing = ref(false)
const mayApprove = computed(() => hasPermission(me.data.value, ...approvalPermissions))
const engine = useProcessEngine()
const mayComplete = computed(
  () => hasPermission(me.data.value, completePermission) && engine.on.value,
)
const decisions = useApprovalDecisions()
const { problems, note, busyId } = decisions

const names = useQuery({
  queryKey: ['models', 'waiting', 'names'] as const,
  queryFn: () => analyticsApi.modelNames(),
  enabled: mayApprove,
  staleTime: 60_000,
  retry: false,
})

const models = computed(() => (Array.isArray(names.data.value) ? names.data.value : []))

const pending = useQueries({
  queries: computed(() =>
    models.value.map((model) => ({
      queryKey: queryKeys.integrityPending(model.id),
      queryFn: () => integrityApi.pending(model.id),
      retry: false,
      staleTime: 15_000,
      refetchInterval: 30_000,
    })),
  ),
})

const tasks = useQuery({
  queryKey: taskListKey,
  queryFn: () => taskApi.list(),
  enabled: mayComplete,
  refetchInterval: 30_000,
  staleTime: 15_000,
  retry: false,
})

function describe(entity: PendingEntity, modelName: string): string {
  const kind = approvalKindLabel(t, te, entity.kind, String(entity.kind))

  return entity.deleted
    ? t('models.waiting.deletion', { kind, name: entity.name, model: modelName })
    : t('models.waiting.change', {
        kind,
        name: entity.name,
        version: entity.version,
        model: modelName,
      })
}

const waiting = computed(() => {
  if (!mayApprove.value) return []

  const mine = me.data.value?.userName
  const found = models.value.flatMap((model, index) => {
    const rows = pending.value[index]?.data

    return pendingGroups(Array.isArray(rows) ? rows : [])
      .flatMap((group) => group.entities)
      .map((entity) => ({ rowId: `${model.id}-${entity.kind}-${entity.entityId}`, model, entity }))
  })

  return [
    ...found.filter((row) => row.entity.makerUser !== mine),
    ...found.filter((row) => row.entity.makerUser === mine),
  ]
})

const approvals = computed<WaitingItem[]>(() =>
  waiting.value.map(({ rowId, model, entity }) => ({
    rowId,
    kind: 'approval' as const,
    key: model.name,
    href: router.resolve(entityRoute(model.id, entity)).href,
    what: describe(entity, model.name),
    title: null,
    kindLabel: approvalKindLabel(t, te, entity.kind, String(entity.kind)),
    process: t('models.waiting.approval'),
    dueIso: null,
    overdue: false,
    sinceIso: null,
    who: entity.makerUser ? t('models.waiting.madeBy', { name: entity.makerUser }) : null,
    taskId: null,
    modelId: model.id,
  })),
)

const boundCandidates = computed(() =>
  engine.on.value
    ? [...new Map(waiting.value.map((row) => [row.model.id, row.model])).values()].flatMap(
        (model) => (model.guid ? [{ id: model.id, guid: model.guid }] : []),
      )
    : [],
)

const bindings = useQueries({
  queries: computed(() =>
    boundCandidates.value.map((model) => ({
      queryKey: ['service', 'ProcessBinding', 'guid', model.guid] as const,
      queryFn: () =>
        useApi<{ decisionKindId: number; enabled: boolean }[]>(
          `/api/ProcessBinding/ByEntityGuid/${model.guid}`,
        ),
      retry: false,
    })),
  ),
})

const boundModels = computed(
  () =>
    new Set(
      boundCandidates.value
        .filter((_, index) => {
          const found = bindings.value[index]?.data

          return Array.isArray(found) && found.some((b) => b.decisionKindId === 9 && b.enabled)
        })
        .map((model) => model.id),
    ),
)

const loadError = computed(() => {
  if (!mayApprove.value) return null

  const errors = pending.value.map((query) => query.error).filter((error) => error !== null)

  if (errors.length === 0) return null

  return errors.every((error) => error instanceof ApiError && error.kind === 'forbidden')
    ? t('integrity.pending.noView')
    : t('integrity.pending.loadFailed')
})

const handled = computed<ProcessTask[]>(() =>
  mayComplete.value
    ? (tasks.data.value ?? []).filter((task) => task.subject !== null && task.caseId === null)
    : [],
)

function taskItem(task: ProcessTask): WaitingItem {
  return {
    rowId: task.taskId,
    kind: 'task',
    key: '',
    href: null,
    what: instruction(task),
    title: instructionTitle(task),
    kindLabel: t('models.waiting.task'),
    process: processName(task),
    dueIso: task.dueDate,
    overdue: task.overdue,
    sinceIso: task.created,
    who: taskHolder(task, t),
    taskId: task.taskId,
    modelId: null,
  }
}

const rows = computed<WaitingItem[]>(() => {
  const sorted = ordered(handled.value)

  return [
    ...sorted.filter((task) => task.overdue).map(taskItem),
    ...approvals.value,
    ...sorted.filter((task) => !task.overdue).map(taskItem),
  ]
})

const visible = computed(
  () =>
    rows.value.length > 0 ||
    note.value !== '' ||
    problems.value.length > 0 ||
    loadError.value !== null,
)

function modelRoute(modelId: number) {
  return { name: 'models', query: { path: encodeAddress(addressOf(modelId, [])) } }
}

function entityRoute(modelId: number, entity: PendingEntity) {
  if (!isOverrideKind(entity.kind)) return modelRoute(modelId)

  return {
    name: 'models',
    query: {
      tab: 'overrides',
      key: entity.scopeKey || undefined,
      value: entity.scopeValue || undefined,
    },
  }
}

function addressOf(modelId: number, steps: StoryStep[]) {
  return { modelId, operate: undefined, steps }
}

function approvalOf(item: WaitingItem) {
  return waiting.value.find((row) => row.rowId === item.rowId)
}

function taskOf(item: WaitingItem): ProcessTask | undefined {
  return handled.value.find((task) => task.taskId === item.taskId)
}

function openModel(item: WaitingItem): void {
  const approval = approvalOf(item)

  if (approval) void router.push(entityRoute(approval.model.id, approval.entity))
  else if (item.modelId !== null) void router.push(modelRoute(item.modelId))
}

function openRecord(modelId: number, steps: StoryStep[]): void {
  const below = steps[0]?.area === modelArea ? steps.slice(1) : steps

  void router.push({
    name: 'models',
    query: { path: encodeAddress(addressOf(modelId, below)) },
  })
}

async function refresh(): Promise<void> {
  if (refreshing.value) return

  refreshing.value = true

  try {
    const options = { cancelRefetch: false }

    await Promise.all([
      client.invalidateQueries({ queryKey: taskListKey }, options),
      client.invalidateQueries({ queryKey: ['integrity', 'pending'] }, options),
    ])
  } finally {
    refreshing.value = false
  }
}
</script>

<template>
  <WaitingPanel
    v-if="visible"
    :title="t('models.waiting.title')"
    mode="models"
    :rows="rows"
    count-testid="models-waiting-count"
    grid-testid="models-waiting"
    toggle-testid="models-waiting-toggle"
    refresh-testid="models-waiting-refresh"
    :refreshing="refreshing"
    @open="openModel"
    @refresh="refresh"
  >
    <p class="text-xs text-base-content/70">{{ t('models.waiting.hint') }}</p>
    <p v-if="note" key="note" class="text-sm" role="status" data-testid="pending-note">
      {{ note }}
    </p>
    <ProblemAlert
      v-if="problems.length > 0"
      key="problems"
      :reasons="problems"
      data-testid="pending-problems"
    />
    <ProblemAlert
      v-if="loadError"
      key="failed"
      :reasons="[loadError]"
      data-testid="pending-error"
    />
    <template #summary="{ row }">
      <WaitingApproval
        v-if="row && approvalOf(row as WaitingItem)"
        key="approval"
        :entity="approvalOf(row as WaitingItem)!.entity"
        :bound="boundModels.has((row as WaitingItem).modelId!)"
        :busy="
          busyId ===
          `${approvalOf(row as WaitingItem)!.entity.kind}|${approvalOf(row as WaitingItem)!.entity.entityId}`
        "
        @decide="
          (action, checkerNote) =>
            decisions.act(action, approvalOf(row as WaitingItem)!.entity, checkerNote)
        "
        @changed="decisions.refresh()"
        @open="(steps) => openRecord((row as WaitingItem).modelId!, steps)"
      />
      <PanelCard
        v-else-if="row && taskOf(row as WaitingItem)"
        key="task"
        compact
        :title="taskOf(row as WaitingItem)!.subject ?? taskOf(row as WaitingItem)!.name"
      >
        <TaskActions :task="taskOf(row as WaitingItem)!" />
      </PanelCard>
    </template>
  </WaitingPanel>
</template>
