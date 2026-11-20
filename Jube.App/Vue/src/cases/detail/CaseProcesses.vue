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
import {computed, ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {useQuery} from '@tanstack/vue-query'
import {ChevronDown, ChevronRight, GitBranch} from 'lucide-vue-next'
import {meQueryOptions} from '../../auth/me'
import {formatWhen, instanceApi, instanceListKey, startPermission} from '../../process/instanceApi'
import {searchApi, searchKey, waitKinds, type SearchRow} from '../../process/searchApi'
import {completePermission, heldByOther, taskApi, taskListKey} from '../../process/taskApi'
import RefreshButton from '../../components/RefreshButton.vue'
import {safetyNetMilliseconds, useProcessRefresh} from '../../process/liveRefresh'
import CaseProcessCard from './CaseProcessCard.vue'

const props = defineProps<{ caseId: number }>()

const {t, locale} = useI18n()
const me = useQuery(meQueryOptions)

const allowed = computed(() => {
  const permissions = me.data.value?.permissions

  return Array.isArray(permissions) && permissions.includes(startPermission)
})

const key = computed(() => String(props.caseId))

const instances = useQuery({
  queryKey: computed(() => instanceListKey(key.value, '')),
  queryFn: () => instanceApi.list(key.value, ''),
  enabled: allowed,
  staleTime: 10_000,
  retry: false,
})

const rows = computed(() => (Array.isArray(instances.data.value) ? instances.data.value : []))

const mayComplete = computed(() => {
  const permissions = me.data.value?.permissions

  return Array.isArray(permissions) && permissions.includes(completePermission)
})

const polling = ref(false)

const tasks = useQuery({
  queryKey: taskListKey,
  queryFn: () => taskApi.list(),
  enabled: mayComplete,
  staleTime: 10_000,
  refetchInterval: computed((): number | false => (polling.value ? 4_000 : safetyNetMilliseconds)),
  retry: false,
})

const allTasks = computed(() => (Array.isArray(tasks.data.value) ? tasks.data.value : []))
const waiting = computed(() => allTasks.value.filter((task) => task.caseId === props.caseId))

const runningRows = computed(() => rows.value.filter((row) => row.state === 'ACTIVE'))

const earlierRows = computed(() =>
  rows.value.filter((row) => row.state !== 'ACTIVE').sort((a, b) => b.createdDate.localeCompare(a.createdDate)),
)

const first = computed(() => waiting.value.find((task) => !heldByOther(task)) ?? waiting.value[0] ?? null)
const others = computed(() => waiting.value.filter((task) => task !== first.value))
const mine = computed(() => first.value !== null && !heldByOther(first.value))

const waitingOn = useQuery({
  queryKey: computed(() => [...searchKey, 'case', props.caseId] as const),
  queryFn: () => searchApi.search({businessKey: key.value, state: 'running', limit: 20}),
  enabled: computed(() => allowed.value && runningRows.value.length > 0),
  staleTime: 10_000,
  refetchInterval: computed((): number | false => (polling.value ? 4_000 : safetyNetMilliseconds)),
  retry: false,
})

const waitingRows = computed((): SearchRow[] =>
  Array.isArray(waitingOn.data.value?.rows) ? waitingOn.data.value.rows.filter((row) => row.state === 'RUNNING') : [],
)

const preparing = computed((): boolean =>
  runningRows.value.some((row) => !waitingRows.value.some((found) => found.instanceId === row.instanceId)),
)

const awaitingReply = computed((): boolean => waitingRows.value.some((row) => row.waitingOnKind === waitKinds.message))

watch([preparing, awaitingReply], ([isPreparing, isAwaiting]) => (polling.value = isPreparing || isAwaiting), {immediate: true})

function searchRowOf(instanceId: number): SearchRow | null {
  return waitingRows.value.find((row) => row.instanceId === instanceId) ?? null
}

function startsOpen(instanceId: number): boolean {
  return first.value === null && runningRows.value.length === 1 && runningRows.value[0]?.instanceId === instanceId
}

const earlierOpen = ref(false)

const {refresh, refreshing} = useProcessRefresh(() => props.caseId)
</script>

<template>
  <section v-if="(allowed && rows.length > 0) || waiting.length > 0" class="flex min-w-0 flex-col gap-2 rounded-box border border-base-300 bg-base-100 px-4 py-3" data-testid="case-processes">
    <div class="flex items-center gap-2">
      <h3 class="flex items-center gap-2 text-sm font-semibold">
        <GitBranch class="size-4" aria-hidden="true"/>
        {{ t('processInstances.caseCard') }}
      </h3>
      <div class="ms-auto">
        <RefreshButton :busy="refreshing" testid="case-processes-refresh" @refresh="refresh"/>
      </div>
    </div>
    <div v-if="first" class="flex min-w-0 flex-col gap-2 rounded-box border border-primary bg-base-200 p-3"
         data-testid="case-process-next">
      <h4 class="text-xs font-semibold uppercase">{{ t('processInstances.nextStepTitle') }}</h4>
      <p class="flex flex-wrap items-center gap-2 font-semibold" data-testid="case-process-next-name">
        <span>{{ first.name }}</span>
        <span v-if="first.overdue" class="badge badge-error badge-sm" data-testid="case-process-overdue">
          {{ t('processTasks.overdue') }}
        </span>
      </p>
      <p v-if="first.description" class="text-sm" data-testid="case-process-description">{{ first.description }}</p>
      <p v-if="first.dueDate !== null" class="text-base-content/70 text-xs" data-testid="case-process-due">
        {{ t('processInstances.nextStepDue', {when: formatWhen(first.dueDate, locale)}) }}
      </p>
      <p v-if="heldByOther(first)" class="text-base-content/70 text-sm" data-testid="case-process-held">
        {{ t('processTasks.heldByOther', {name: first.assignee}) }}
      </p>
      <p v-if="mine" class="text-sm font-medium" data-testid="case-process-do-from-decide">
        {{ t('processInstances.doFromDecide') }}
      </p>
    </div>
    <ul v-if="others.length > 0" class="flex flex-col gap-1 text-sm" data-testid="case-process-more">
      <li v-for="task in others" :key="task.taskId" class="flex flex-wrap items-center gap-2"
          :data-testid="`case-process-more-${task.taskId}`">
        <span>{{ task.name }}</span>
        <span v-if="task.overdue" class="badge badge-error badge-sm">{{ t('processTasks.overdue') }}</span>
        <span v-if="heldByOther(task)" class="text-base-content/70">
          {{ t('processTasks.heldByOther', {name: task.assignee}) }}
        </span>
      </li>
    </ul>
    <ul v-if="runningRows.length > 0" class="flex flex-col gap-2" data-testid="case-process-active">
      <li v-for="row in runningRows" :key="row.instanceId">
        <CaseProcessCard :row="row" :search-row="searchRowOf(row.instanceId)" :tasks="allTasks"
                         :open="startsOpen(row.instanceId)"/>
      </li>
    </ul>
    <div v-if="earlierRows.length > 0" class="flex min-w-0 flex-col gap-2" data-testid="case-process-earlier">
      <button type="button" class="text-base-content/70 flex items-center gap-1 self-start text-xs hover:underline"
              :aria-expanded="earlierOpen" data-testid="case-process-earlier-toggle" @click="earlierOpen = !earlierOpen">
        <component :is="earlierOpen ? ChevronDown : ChevronRight" class="size-4" aria-hidden="true"/>
        {{ earlierOpen ? t('caseProcess.hideEarlier', {count: earlierRows.length}) : t('caseProcess.showEarlier', {count: earlierRows.length}) }}
      </button>
      <ul v-if="earlierOpen" class="flex flex-col gap-2" data-testid="case-process-earlier-list">
        <li v-for="row in earlierRows" :key="row.instanceId">
          <CaseProcessCard :row="row" :search-row="null" :tasks="allTasks" :open="false"/>
        </li>
      </ul>
    </div>
  </section>
</template>
