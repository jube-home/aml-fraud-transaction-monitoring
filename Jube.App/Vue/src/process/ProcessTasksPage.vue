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
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {ListTodo} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import {useToasts} from '../stores/toasts'
import BpmnPreview from './BpmnPreview.vue'
import TaskActions from './TaskActions.vue'
import {definitionLabel} from './definitionName'
import {formatWhen, instanceApi, instanceDetailKey, startPermission} from './instanceApi'
import {buildInstanceDetails, taskDetails} from './useDiagramDetails'
import {
  completePermission,
  reassignPermission,
  heldByOther,
  taskApi,
  taskKey,
  taskListKey,
  type ProcessTask,
} from './taskApi'

const {t, locale} = useI18n()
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

const selected = ref<ProcessTask | null>(null)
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

const claim = useMutation({
  mutationFn: () => taskApi.claim(selected.value!.taskId),
  onSuccess: (task) => {
    toasts.success(t('processTasks.claimedToast'))
    selected.value = task
    void client.invalidateQueries({queryKey: taskKey})
    void client.invalidateQueries({queryKey: ['service', 'Case']})
  },
  onError: (error) => {
    toasts.apiError(error)
    void client.invalidateQueries({queryKey: taskKey})
  },
})

const release = useMutation({
  mutationFn: () => taskApi.release(selected.value!.taskId),
  onSuccess: (task) => {
    toasts.success(t('processTasks.releasedToast'))
    selected.value = task
    void client.invalidateQueries({queryKey: taskKey})
    void client.invalidateQueries({queryKey: ['service', 'Case']})
  },
  onError: (error) => toasts.apiError(error),
})

const reassignUser = ref('')
const reassignReason = ref('')
const canReassign = computed(() => selected.value !== null && hasPermission(me.data.value, reassignPermission))

const reassign = useMutation({
  mutationFn: () => taskApi.reassign(selected.value!.taskId, reassignUser.value.trim(), reassignReason.value.trim()),
  onSuccess: (task) => {
    toasts.success(t('processTasks.reassignedToast'))
    selected.value = task
    reassignUser.value = ''
    reassignReason.value = ''
    void client.invalidateQueries({queryKey: taskKey})
    void client.invalidateQueries({queryKey: ['service', 'Case']})
  },
  onError: (error) => toasts.apiError(error),
})

function finished(): void {
  selected.value = null
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="processTasks-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <ListTodo class="size-4" aria-hidden="true"/>
      {{ t('processTasks.title') }}
      <FieldHelp :label="t('processTasks.title')" :text="t('processTasks.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="tasks-denied">
      {{ t('processTasks.denied') }}
    </p>

    <template v-else-if="allowed">
      <p v-if="tasks.isError.value" role="alert" class="text-sm" data-testid="tasks-failed">
        {{ t('processTasks.failed') }}
      </p>

      <p v-else-if="(tasks.data.value ?? []).length === 0 && !tasks.isPending.value"
         class="text-base-content/70 text-sm" data-testid="tasks-empty">
        {{ t('processTasks.none') }}
      </p>

      <div v-if="(tasks.data.value ?? []).length > 0" class="min-w-0 overflow-auto">
        <table class="table table-sm" data-testid="tasks-table">
          <thead class="text-base-content">
          <tr>
            <th>{{ t('processTasks.task') }}</th>
            <th>{{ t('processTasks.process') }}</th>
            <th>{{ t('processTasks.about') }}</th>
            <th>{{ t('processTasks.heldBy') }}</th>
            <th>{{ t('processTasks.created') }}</th>
            <th>{{ t('processTasks.due') }}</th>
            <th><span class="sr-only">{{ t('processTasks.open') }}</span></th>
          </tr>
          </thead>
          <tbody>
          <tr v-for="row in tasks.data.value" :key="row.taskId">
            <td>
              <RouterLink v-if="row.caseId !== null" class="btn btn-xs btn-primary h-auto min-h-6 whitespace-normal text-start"
                          :to="{name: 'caseDetail', params: {caseId: row.caseId}}" :data-testid="`task-case-${row.taskId}`">
                {{ t('processTasks.openCaseTask', {task: row.name, key: row.caseKeyValue ?? row.caseId}) }}
              </RouterLink>
              <template v-else>{{ row.name }}</template>
            </td>
            <td :title="row.definitionKey">{{ definitionLabel(row.definitionName, row.definitionKey) }}</td>
            <td>
              <RouterLink v-if="row.caseId !== null" class="link" :to="{name: 'caseDetail', params: {caseId: row.caseId}}">
                {{ t('processTasks.caseNumber', {id: row.caseId}) }}
              </RouterLink>
              <span v-else>{{ row.subject ?? row.businessKey }}</span>
            </td>
            <td>{{ row.assignee ?? t('processTasks.unclaimed') }}</td>
            <td>{{ formatWhen(row.created, locale) }}</td>
            <td>
              <span v-if="row.dueDate !== null" :class="row.overdue ? 'badge badge-error badge-sm' : ''"
                    :data-testid="`task-due-${row.taskId}`">
                {{ row.overdue ? t('processTasks.overdue') : formatWhen(row.dueDate, locale) }}
              </span>
            </td>
            <td>
              <button type="button" class="btn btn-xs" :data-testid="`task-open-${row.taskId}`" @click="selected = row">
                {{ t('processTasks.open') }}
              </button>
            </td>
          </tr>
          </tbody>
        </table>
      </div>

      <section v-if="selected" class="flex min-w-0 flex-col gap-2" data-testid="task-panel">
        <h2 class="text-base font-semibold">{{ selected.name }}</h2>

        <BpmnPreview v-if="diagram.data.value" :xml="diagram.data.value.diagramXml" :markers="markers"
                     :details="details" :partial="!instance.data.value"/>

        <div class="flex flex-wrap items-center gap-2" data-testid="task-holder">
          <p class="text-sm">
            {{
              selected.claimedByMe
                ? t('processTasks.youHold')
                : selected.assignee !== null
                  ? t('processTasks.heldByOther', {name: selected.assignee})
                  : t('processTasks.unclaimed')
            }}
          </p>
          <button v-if="selected.assignee === null" type="button" class="btn btn-xs" :disabled="claim.isPending.value"
                  data-testid="task-claim" @click="claim.mutate()">
            {{ t('processTasks.claim') }}
          </button>
          <button v-else type="button" class="btn btn-xs" :disabled="release.isPending.value"
                  data-testid="task-release" @click="release.mutate()">
            {{ t('processTasks.release') }}
          </button>
        </div>

        <form v-if="canReassign" class="flex flex-wrap items-center gap-2" data-testid="task-reassign"
              @submit.prevent="reassign.mutate()">
          <input v-model="reassignUser" type="text" maxlength="100" class="input input-sm w-48"
                 :placeholder="t('processTasks.reassignTo')" :aria-label="t('processTasks.reassignTo')"
                 data-testid="task-reassign-user"/>
          <input v-model="reassignReason" type="text" maxlength="1000" class="input input-sm w-64"
                 :placeholder="t('processTasks.reassignReason')" :aria-label="t('processTasks.reassignReason')"
                 data-testid="task-reassign-reason"/>
          <button type="submit" class="btn btn-xs"
                  :disabled="reassign.isPending.value || reassignUser.trim() === '' || reassignReason.trim() === ''"
                  data-testid="task-reassign-submit">
            {{ t('processTasks.reassign') }}
          </button>
        </form>

        <TaskActions :task="selected" cancellable @done="finished" @cancel="selected = null"/>
      </section>
    </template>
  </section>
</template>
