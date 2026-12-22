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
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { hasPermission, meQueryOptions } from '../auth/me'
import WaitingPanel from '../components/WaitingPanel.vue'
import {
  instruction,
  instructionTitle,
  ordered,
  processName,
  taskHolder,
  type WaitingItem,
} from '../components/waitingGrid'
import { completePermission, taskApi, taskListKey, type ProcessTask } from '../process/taskApi'
import { useProcessEngine } from '../process/useProcessEngine'
import { caseActionLocation } from './detail/caseLink'

const { t } = useI18n()
const router = useRouter()
const me = useQuery(meQueryOptions)
const client = useQueryClient()
const refreshing = ref(false)
const engine = useProcessEngine()
const allowed = computed(() => hasPermission(me.data.value, completePermission))

const tasks = useQuery({
  queryKey: taskListKey,
  queryFn: () => taskApi.list(),
  enabled: computed(() => allowed.value && engine.on.value),
  refetchInterval: 30_000,
  staleTime: 15_000,
  retry: false,
})

function caseRoute(task: ProcessTask) {
  return caseActionLocation(task.caseId as number, 'step', task.taskId)
}

const rows = computed<WaitingItem[]>(() =>
  ordered((tasks.data.value ?? []).filter((task) => task.caseId !== null)).map((task) => ({
    rowId: task.taskId,
    kind: 'task',
    key: task.caseKeyValue ?? String(task.caseId),
    href: router.resolve(caseRoute(task)).href,
    what: instruction(task),
    title: instructionTitle(task),
    kindLabel: '',
    process: processName(task),
    dueIso: task.dueDate,
    overdue: task.overdue,
    sinceIso: task.created,
    who: taskHolder(task, t),
    taskId: task.taskId,
    modelId: null,
  })),
)

const visible = computed(() => allowed.value && rows.value.length > 0)

async function refresh(): Promise<void> {
  if (refreshing.value) return

  refreshing.value = true

  try {
    await client.invalidateQueries({ queryKey: taskListKey }, { cancelRefetch: false })
  } finally {
    refreshing.value = false
  }
}

function open(item: WaitingItem): void {
  const task = (tasks.data.value ?? []).find((candidate) => candidate.taskId === item.taskId)

  if (task) void router.push(caseRoute(task))
}
</script>

<template>
  <WaitingPanel
    v-if="visible"
    :title="t('cases.needsAction.title')"
    mode="cases"
    :rows="rows"
    count-testid="cases-needs-action-count"
    grid-testid="cases-needs-action"
    toggle-testid="cases-needs-action-toggle"
    refresh-testid="cases-needs-action-refresh"
    :refreshing="refreshing"
    @open="open"
    @refresh="refresh"
  />
</template>
