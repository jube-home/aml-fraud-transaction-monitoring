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
import {RouterLink} from 'vue-router'
import {ListTodo} from 'lucide-vue-next'
import {useQueries, useQuery} from '@tanstack/vue-query'
import {queryKeys} from '../api/queryKeys'
import {analyticsApi} from '../askJoobyAnalytics/api'
import DecideDialog from '../cases/detail/DecideDialog.vue'
import {hasPermission, meQueryOptions} from '../auth/me'
import {integrityApi} from '../integrity/api'
import {approvalKindLabel} from '../integrity/labels'
import {pendingGroups, type PendingEntity} from '../integrity/model'
import TaskActions from '../process/TaskActions.vue'
import {byUrgency, completePermission, heldByOther, taskApi, taskListKey, type ProcessTask} from '../process/taskApi'
import PanelCard from './PanelCard.vue'
import WaitingRow from './WaitingRow.vue'

const approvalPermissions = [44, 45]

interface Awaiting {
  rowId: string
  text: string
  maker: string | null
  modelId: number
}

const {t, te} = useI18n()
const me = useQuery(meQueryOptions)
const mayApprove = computed(() => hasPermission(me.data.value, ...approvalPermissions))
const mayComplete = computed(() => hasPermission(me.data.value, completePermission))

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
    ? t('models.waiting.deletion', {kind, name: entity.name, model: modelName})
    : t('models.waiting.change', {kind, name: entity.name, version: entity.version, model: modelName})
}

const approvals = computed<Awaiting[]>(() => {
  if (!mayApprove.value) return []

  return models.value.flatMap((model, index) => {
    const rows = pending.value[index]?.data

    return pendingGroups(Array.isArray(rows) ? rows : [])
      .flatMap((group) => group.entities)
      .filter((entity) => entity.makerUser !== me.data.value?.userName)
      .map((entity) => ({
        rowId: `${model.id}-${entity.kind}-${entity.entityId}`,
        text: describe(entity, model.name),
        maker: entity.makerUser,
        modelId: model.id,
      }))
  })
})

const handled = computed<ProcessTask[]>(() =>
  mayComplete.value
    ? (tasks.data.value ?? []).filter((task) => task.subject !== null && task.caseId === null).sort(byUrgency)
    : [],
)

const overdue = computed(() => handled.value.filter((task) => task.overdue))
const later = computed(() => handled.value.filter((task) => !task.overdue))
const total = computed(() => approvals.value.length + handled.value.length)
const visible = computed(() => total.value > 0)

const openTaskId = ref('')
const open = computed(() => handled.value.find((task) => task.taskId === openTaskId.value) ?? null)

function review(task: ProcessTask): void {
  openTaskId.value = task.taskId
}

function close(): void {
  openTaskId.value = ''
}
</script>

<template>
  <PanelCard v-if="visible" :title="t('models.waiting.title')" compact>
    <template #actions>
      <span class="badge badge-primary badge-sm" data-testid="models-waiting-count"
            :aria-label="t('cases.needsAction.count', {count: total})">{{ total }}</span>
    </template>
    <p class="mb-2 text-xs text-base-content/70">{{ t('models.waiting.hint') }}</p>
    <ul class="flex flex-col divide-y divide-base-300" data-testid="models-waiting">
      <WaitingRow v-for="task in overdue" :key="task.taskId" prefix="waiting-task" :row-id="task.taskId"
                  :text="task.subject ?? task.name" :overdue="task.overdue" :due-date="task.dueDate"
                  :held-by="heldByOther(task) ? task.assignee : null">
        <button type="button" class="btn btn-xs btn-primary" :data-testid="`waiting-task-open-${task.taskId}`"
                :aria-label="t('models.waiting.reviewNamed', {name: task.subject ?? task.name})"
                @click="review(task)">
          {{ t('models.waiting.review') }}
        </button>
      </WaitingRow>
      <WaitingRow v-for="item in approvals" :key="item.rowId" prefix="waiting-approval" :row-id="item.rowId"
                  :text="item.text" :overdue="false" :due-date="null">
        <span v-if="item.maker" class="text-xs text-base-content/70"
              :data-testid="`waiting-approval-maker-${item.rowId}`">
          {{ t('models.waiting.madeBy', {name: item.maker}) }}
        </span>
        <RouterLink class="btn btn-xs btn-primary"
                    :to="{name: 'models', query: {path: `EntityAnalysisModel:${item.modelId},~integrity`}}"
                    :aria-label="t('models.waiting.reviewNamed', {name: item.text})"
                    :data-testid="`waiting-approval-open-${item.rowId}`">
          {{ t('models.waiting.review') }}
        </RouterLink>
      </WaitingRow>
      <WaitingRow v-for="task in later" :key="task.taskId" prefix="waiting-task" :row-id="task.taskId"
                  :text="task.subject ?? task.name" :overdue="task.overdue" :due-date="task.dueDate"
                  :held-by="heldByOther(task) ? task.assignee : null">
        <button type="button" class="btn btn-xs btn-primary" :data-testid="`waiting-task-open-${task.taskId}`"
                :aria-label="t('models.waiting.reviewNamed', {name: task.subject ?? task.name})"
                @click="review(task)">
          {{ t('models.waiting.review') }}
        </button>
      </WaitingRow>
    </ul>
    <DecideDialog :open="open !== null" :title="open?.subject ?? open?.name ?? ''" :icon="ListTodo"
                  testid="models-waiting-dialog" wide @close="close">
      <TaskActions v-if="open" :task="open" cancellable @done="close" @cancel="close"/>
    </DecideDialog>
  </PanelCard>
</template>
