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
import { ListTodo } from 'lucide-vue-next'
import { useQueries, useQuery, useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { analyticsApi } from '../askJoobyAnalytics/api'
import DecideDialog from '../cases/detail/DecideDialog.vue'
import { hasPermission, meQueryOptions } from '../auth/me'
import { integrityApi } from '../integrity/api'
import { approvalKindLabel } from '../integrity/labels'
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

const approvals = computed<WaitingItem[]>(() => {
  if (!mayApprove.value) return []

  return models.value.flatMap((model, index) => {
    const rows = pending.value[index]?.data

    return pendingGroups(Array.isArray(rows) ? rows : [])
      .flatMap((group) => group.entities)
      .filter((entity) => entity.makerUser !== me.data.value?.userName)
      .map((entity) => ({
        rowId: `${model.id}-${entity.kind}-${entity.entityId}`,
        kind: 'approval' as const,
        key: model.name,
        href: router.resolve(approvalRoute(model.id)).href,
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
      }))
  })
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

const visible = computed(() => rows.value.length > 0)

function approvalRoute(modelId: number) {
  return { name: 'models', query: { path: `EntityAnalysisModel:${modelId},~integrity` } }
}

const openTaskId = ref('')
const open = computed(() => handled.value.find((task) => task.taskId === openTaskId.value) ?? null)

function review(item: WaitingItem): void {
  if (item.kind === 'approval') {
    void router.push(approvalRoute(item.modelId as number))

    return
  }

  openTaskId.value = item.taskId ?? ''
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

function close(): void {
  openTaskId.value = ''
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
    @open="review"
    @refresh="refresh"
  >
    <p class="text-xs text-base-content/70">{{ t('models.waiting.hint') }}</p>
    <DecideDialog
      :open="open !== null"
      :title="open?.subject ?? open?.name ?? ''"
      :icon="ListTodo"
      testid="models-waiting-dialog"
      wide
      @close="close"
    >
      <TaskActions v-if="open" :task="open" cancellable @done="close" @cancel="close" />
    </DecideDialog>
  </WaitingPanel>
</template>
