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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ClipboardCheck, Hand, ListTodo, ShieldAlert, Undo2, UserRoundCog } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import DataGrid from '../components/DataGrid.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import RefreshButton from '../components/RefreshButton.vue'
import type { GridActionEvent, GridColumn } from '../components/dataGridTypes'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useDirtyScope } from '../composables/useDirtyScope'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { useToasts } from '../stores/toasts'
import BpmnPreview from './BpmnPreview.vue'
import TaskActions from './TaskActions.vue'
import { gridLink, gridText } from './gridLink'
import { instanceApi, instanceDetailKey, startPermission } from './instanceApi'
import { taskColumns, taskRow, type TaskGridRow } from './taskGrid'
import { buildInstanceDetails, taskDetails } from './useDiagramDetails'
import {
  completePermission,
  reassignPermission,
  taskApi,
  taskKey,
  taskListKey,
  type ProcessTask,
} from './taskApi'
import ApiAlert from '../components/ApiAlert.vue'
import EmptyState from '../components/EmptyState.vue'
import { queryKeys } from '../api/queryKeys'

const { t, locale } = useI18n()
const router = useRouter()
const pagerLabels = usePagerLabels()
const direction = computed(() => directionFor(locale.value))
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, completePermission))

const tasks = useQuery({
  queryKey: taskListKey,
  queryFn: () => taskApi.list(),
  enabled: allowed,
  refetchInterval: 15_000,
  retry: false,
})

const rows = computed<ProcessTask[]>(() =>
  Array.isArray(tasks.data.value) ? tasks.data.value : [],
)

const selected = ref<ProcessTask | null>(null)
const actionsDirty = useDirtyScope()
const discard = useDiscardAsk()
const reassignUser = ref('')
const reassignReason = ref('')
const reassignDirty = computed(
  () =>
    selected.value !== null &&
    (reassignUser.value.trim() !== '' || reassignReason.value.trim() !== ''),
)

useDirtyGuard(reassignDirty, () => t('crud.leave'))

function select(task: ProcessTask | null): void {
  reassignUser.value = ''
  reassignReason.value = ''
  selected.value = task
}

function caseLink(row: TaskGridRow, text: string, className: string, testId?: string): Element {
  const to = { name: 'caseDetail', params: { caseId: row.caseId } }

  return gridLink({
    text,
    href: router.resolve(to).href,
    className,
    testId,
    open: () => void router.push(to),
  })
}

function taskCell(row: TaskGridRow): Element {
  if (row.caseId === null) return gridText(row.name)

  return caseLink(
    row,
    t('processTasks.openCaseTask', { task: row.name, key: row.caseKeyValue ?? row.caseId }),
    'link link-hover text-start',
    `task-case-${row.taskId}`,
  )
}

function aboutCell(row: TaskGridRow): Element {
  return row.caseId === null ? gridText(row.about) : caseLink(row, row.about, 'link')
}

const gridContext = computed(() => ({ t, locale: locale.value }))
const gridRows = computed(() => rows.value.map((row) => taskRow(row, gridContext.value)))
const gridColumns = computed<GridColumn[]>(() =>
  taskColumns(gridContext.value, { task: taskCell, about: aboutCell }),
)
const mark = computed(() => ({
  field: 'taskId',
  values: selected.value === null ? [] : [selected.value.taskId],
}))

async function onAction(event: GridActionEvent): Promise<void> {
  if (event.id !== 'open') return

  const taskId = (event.row as ProcessTask).taskId

  if (taskId === selected.value?.taskId) {
    selected.value = rows.value.find((row) => row.taskId === taskId) ?? null

    return
  }

  if ((reassignDirty.value || actionsDirty.value) && !(await discard())) return

  select(rows.value.find((row) => row.taskId === taskId) ?? null)
}

async function cancelSelected(): Promise<void> {
  if (reassignDirty.value && !(await discard())) return

  select(null)
}

const diagram = useQuery({
  queryKey: computed(() => [...taskKey, 'diagram', selected.value?.taskId] as const),
  queryFn: () => taskApi.diagram(selected.value!.taskId),
  enabled: computed(() => selected.value !== null),
  retry: false,
})

const instance = useQuery({
  queryKey: computed(() => instanceDetailKey(selected.value?.instanceId ?? 0)),
  queryFn: () => instanceApi.get(selected.value!.instanceId),
  enabled: computed(() => selected.value !== null && hasPermission(me.data.value, startPermission)),
  staleTime: 10_000,
  retry: false,
})

const details = computed(() => {
  if (selected.value === null || !diagram.data.value) return undefined

  if (instance.data.value) return buildInstanceDetails(instance.data.value, [selected.value])

  return taskDetails(selected.value, diagram.data.value.activityId)
})

const markers = computed(() => ({
  completed: [],
  active: diagram.data.value ? [diagram.data.value.activityId] : [],
  incident: [],
}))

function settled(taskId: string, task: ProcessTask): boolean {
  if (selected.value?.taskId !== taskId) return false

  selected.value = task

  return true
}

const claim = useMutation({
  mutationFn: (taskId: string) => taskApi.claim(taskId),
  onSuccess: (task, taskId) => {
    toasts.success(t('processTasks.claimedToast'))
    settled(taskId, task)
    void client.invalidateQueries({ queryKey: taskKey })
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
  },
  onError: (error) => {
    toasts.apiError(error)
    void client.invalidateQueries({ queryKey: taskKey })
  },
})

const release = useMutation({
  mutationFn: (taskId: string) => taskApi.release(taskId),
  onSuccess: (task, taskId) => {
    toasts.success(t('processTasks.releasedToast'))
    settled(taskId, task)
    void client.invalidateQueries({ queryKey: taskKey })
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
  },
  onError: (error) => toasts.apiError(error),
})

const canReassign = computed(
  () => selected.value !== null && hasPermission(me.data.value, reassignPermission),
)

const reassign = useMutation({
  mutationFn: (request: { taskId: string; user: string; reason: string }) =>
    taskApi.reassign(request.taskId, request.user, request.reason),
  onSuccess: (task, request) => {
    toasts.success(t('processTasks.reassignedToast'))

    if (settled(request.taskId, task)) {
      reassignUser.value = ''
      reassignReason.value = ''
    }

    void client.invalidateQueries({ queryKey: taskKey })
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
  },
  onError: (error) => toasts.apiError(error),
})

function submitReassign(): void {
  if (selected.value === null) return

  reassign.mutate({
    taskId: selected.value.taskId,
    user: reassignUser.value.trim(),
    reason: reassignReason.value.trim(),
  })
}

function finished(): void {
  select(null)
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="processTasks-page">
    <div class="flex items-center gap-2">
      <h1 class="flex items-center gap-2 text-lg heading-title">
        <ListTodo class="size-4" aria-hidden="true" />
        {{ t('processTasks.title') }}
      </h1>
      <FieldHelp :label="t('processTasks.title')" :text="t('processTasks.hint')" />
    </div>

    <div
      v-if="me.isPending.value"
      key="checking"
      class="flex flex-col gap-3"
      role="status"
      data-testid="tasks-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-48 w-full"></div>
    </div>

    <div
      v-else-if="!allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="tasks-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('processTasks.denied') }}</span>
    </div>

    <template v-else>
      <PanelCard :title="t('processTasks.title')" :level="2" data-testid="tasks-panel">
        <template #icon>
          <ListTodo class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-primary badge-sm font-mono tabular-nums"
            data-testid="tasks-count"
          >
            {{ rows.length }}
          </span>
          <div class="ms-auto flex items-center gap-1">
            <RefreshButton
              :busy="tasks.isFetching.value"
              testid="tasks-refresh"
              @refresh="tasks.refetch()"
            />
          </div>
        </template>

        <ApiAlert v-if="tasks.isError.value" key="failed" data-testid="tasks-failed">
          {{ t('processTasks.failed') }}
        </ApiAlert>

        <div
          v-else-if="tasks.isPending.value"
          key="loading"
          class="skeleton h-32 w-full"
          role="status"
          :aria-label="t('crud.loading')"
        ></div>

        <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="tasks-empty">
          {{ t('processTasks.none') }}
        </EmptyState>

        <div v-if="rows.length > 0" class="min-w-0" data-testid="tasks-table">
          <DataGrid
            :columns="gridColumns"
            :rows="gridRows"
            :direction="direction"
            :page-size="25"
            :pager-labels="pagerLabels"
            :empty-text="t('processTasks.none')"
            :label="t('processTasks.title')"
            :mark="mark"
            row-key="taskId"
            @action="onAction"
          />
        </div>
      </PanelCard>

      <PanelCard v-if="selected" :title="selected.name" :level="2" data-testid="task-panel">
        <template #icon>
          <ClipboardCheck class="size-4" />
        </template>
        <template #actions>
          <div class="ms-auto flex flex-wrap items-center gap-2" data-testid="task-holder">
            <span class="text-sm">
              {{
                selected.claimedByMe
                  ? t('processTasks.youHold')
                  : selected.assignee !== null
                    ? t('processTasks.heldByOther', { name: selected.assignee })
                    : t('processTasks.unclaimed')
              }}
            </span>
            <button
              v-if="selected.assignee === null"
              key="claim"
              type="button"
              class="btn btn-xs btn-primary"
              :disabled="claim.isPending.value"
              data-testid="task-claim"
              @click="claim.mutate(selected.taskId)"
            >
              <Hand class="size-3" aria-hidden="true" />
              {{ t('processTasks.claim') }}
            </button>
            <button
              v-else
              key="release"
              type="button"
              class="btn btn-xs"
              :disabled="release.isPending.value"
              data-testid="task-release"
              @click="release.mutate(selected.taskId)"
            >
              <Undo2 class="size-3" aria-hidden="true" />
              {{ t('processTasks.release') }}
            </button>
          </div>
        </template>

        <BpmnPreview
          v-if="diagram.data.value"
          :xml="diagram.data.value.diagramXml"
          :markers="markers"
          :details="details"
          :partial="!instance.data.value"
        />

        <PanelCard v-if="canReassign" :title="t('processTasks.reassign')" compact>
          <template #icon>
            <UserRoundCog class="size-4" />
          </template>
          <form
            class="flex flex-wrap items-end gap-3"
            data-testid="task-reassign"
            @submit.prevent="submitReassign"
          >
            <label class="flex flex-col gap-1">
              <span class="label text-xs">{{ t('processTasks.reassignTo') }}</span>
              <input
                v-model="reassignUser"
                type="text"
                maxlength="100"
                class="input input-sm w-48"
                data-testid="task-reassign-user"
              />
            </label>
            <label class="flex flex-col gap-1">
              <span class="label text-xs">{{ t('processTasks.reassignReason') }}</span>
              <input
                v-model="reassignReason"
                type="text"
                maxlength="1000"
                class="input input-sm w-64"
                data-testid="task-reassign-reason"
              />
            </label>
            <button
              type="submit"
              class="btn btn-sm"
              :disabled="
                reassign.isPending.value ||
                reassignUser.trim() === '' ||
                reassignReason.trim() === ''
              "
              data-testid="task-reassign-submit"
            >
              <UserRoundCog class="size-4" aria-hidden="true" />
              {{ t('processTasks.reassign') }}
            </button>
          </form>
        </PanelCard>

        <TaskActions
          :key="selected.taskId"
          :task="selected"
          cancellable
          @done="finished"
          @cancel="cancelSelected"
        />
      </PanelCard>
    </template>
  </section>
</template>
