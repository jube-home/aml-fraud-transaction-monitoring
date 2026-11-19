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
import {useQuery} from '@tanstack/vue-query'
import {hasPermission, meQueryOptions} from '../auth/me'
import PanelCard from '../components/PanelCard.vue'
import WaitingRow from '../components/WaitingRow.vue'
import {completePermission, byUrgency, heldByOther, taskApi, taskListKey, type ProcessTask} from '../process/taskApi'

const {t} = useI18n()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, completePermission))

const tasks = useQuery({
  queryKey: taskListKey,
  queryFn: () => taskApi.list(),
  enabled: allowed,
  refetchInterval: 30_000,
  staleTime: 15_000,
  retry: false,
})

const ordered = computed<ProcessTask[]>(() =>
  (tasks.data.value ?? []).filter((task) => task.caseId !== null).sort(byUrgency),
)

const visible = computed(() => allowed.value && ordered.value.length > 0)

function instruction(task: ProcessTask): string {
  return task.description && task.description.trim() !== '' ? task.description : task.name
}
</script>

<template>
  <PanelCard v-if="visible" :title="t('cases.needsAction.title')" compact>
    <template #actions>
      <span class="badge badge-primary badge-sm" data-testid="cases-needs-action-count"
            :aria-label="t('cases.needsAction.count', {count: ordered.length})">{{ ordered.length }}</span>
    </template>
    <ul class="flex flex-col divide-y divide-base-300" data-testid="cases-needs-action">
      <WaitingRow v-for="task in ordered" :key="task.taskId" :row-id="task.taskId" :text="instruction(task)" :title="task.description && task.description.trim() !== '' ? task.name : null"
                  :overdue="task.overdue" :due-date="task.dueDate"
                  :held-by="heldByOther(task) ? task.assignee : null">
        <RouterLink class="link link-primary font-mono text-sm"
                    :to="{name: 'caseDetail', params: {caseId: task.caseId as number}}"
                    :data-testid="`needs-action-case-${task.taskId}`">
          {{ task.caseKeyValue ?? task.caseId }}
        </RouterLink>
      </WaitingRow>
    </ul>
  </PanelCard>
</template>
