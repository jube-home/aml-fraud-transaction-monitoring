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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ChevronDown, ChevronRight, GitBranch, Hourglass } from 'lucide-vue-next'
import { meQueryOptions } from '../../auth/me'
import {
  formatWhen,
  instanceApi,
  instanceListKey,
  startPermission,
  type ProcessInstance,
} from '../../process/instanceApi'
import {
  searchApi,
  searchKey,
  searchRowState,
  waitKinds,
  type SearchRow,
} from '../../process/searchApi'
import { completePermission, heldByOther, taskApi, taskListKey } from '../../process/taskApi'
import RefreshButton from '../../components/RefreshButton.vue'
import { safetyNetMilliseconds, useProcessRefresh } from '../../process/liveRefresh'
import CaseActionLauncher from './CaseActionLauncher.vue'
import CaseProcessCard from './CaseProcessCard.vue'
import { decisionApi, decisionKey } from './decisionApi'
import { definitionLabel } from '../../process/definitionName'

const props = defineProps<{ caseId: number }>()

const { t, locale } = useI18n()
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

const decisions = useQuery({
  queryKey: computed(() => decisionKey(props.caseId)),
  queryFn: () => decisionApi.pending(props.caseId),
  enabled: allowed,
  staleTime: 10_000,
  retry: false,
})

const decidedIds = computed(
  () =>
    new Set(
      (Array.isArray(decisions.data.value) ? decisions.data.value : []).flatMap((request) =>
        typeof request.processInstanceId === 'number' ? [request.processInstanceId] : [],
      ),
    ),
)

function goToDecide(): void {
  document
    .querySelector('[data-testid="decision-banner"]')
    ?.scrollIntoView({ block: 'center', behavior: 'smooth' })
}

const earlierRows = computed(() =>
  rows.value
    .filter((row) => row.state !== 'ACTIVE')
    .sort((a, b) => b.createdDate.localeCompare(a.createdDate)),
)

const first = computed(
  () => waiting.value.find((task) => !heldByOther(task)) ?? waiting.value[0] ?? null,
)
const others = computed(() => waiting.value.filter((task) => task !== first.value))
const mine = computed(() => first.value !== null && !heldByOther(first.value))

const waitingOn = useQuery({
  queryKey: computed(() => [...searchKey, 'case', props.caseId] as const),
  queryFn: () => searchApi.search({ businessKey: key.value, state: 'running', limit: 20 }),
  enabled: computed(() => allowed.value && runningRows.value.length > 0),
  staleTime: 10_000,
  refetchInterval: computed((): number | false => (polling.value ? 4_000 : safetyNetMilliseconds)),
  retry: false,
})

const waitingRows = computed((): SearchRow[] =>
  Array.isArray(waitingOn.data.value?.rows)
    ? waitingOn.data.value.rows.filter((row) => row.stateId === searchRowState.running)
    : [],
)

const preparing = computed((): boolean =>
  runningRows.value.some(
    (row) => !waitingRows.value.some((found) => found.instanceId === row.instanceId),
  ),
)

const awaitingReply = computed((): boolean =>
  waitingRows.value.some((row) => row.waitingOnKindId === waitKinds.message),
)

watch(
  [preparing, awaitingReply],
  ([isPreparing, isAwaiting]) => (polling.value = isPreparing || isAwaiting),
  { immediate: true },
)

function urgency(row: { instanceId: number }): number {
  const found = waitingRows.value.find((candidate) => candidate.instanceId === row.instanceId)

  if (found === undefined) return 4
  if (found.overdue) return 0
  if (found.waitingOnKindId === waitKinds.role || found.waitingOnKindId === waitKinds.person)
    return 1

  return found.waitingOnKindId === waitKinds.timer ? 2 : 3
}

const orderedRunning = computed(() =>
  [...runningRows.value].sort(
    (a, b) => urgency(a) - urgency(b) || b.createdDate.localeCompare(a.createdDate),
  ),
)

const cardRows = computed(() =>
  orderedRunning.value.filter((row) => !decidedIds.value.has(row.instanceId)),
)
const decidedRows = computed(() =>
  orderedRunning.value.filter((row) => decidedIds.value.has(row.instanceId)),
)

function searchRowOf(instanceId: number): SearchRow | null {
  return waitingRows.value.find((row) => row.instanceId === instanceId) ?? null
}

function startsOpen(instanceId: number): boolean {
  return (
    first.value === null &&
    cardRows.value.length === 1 &&
    cardRows.value[0]?.instanceId === instanceId
  )
}

const openGroups = ref<Set<string>>(new Set())

const groups = computed(() => {
  const byKey = new Map<string, ProcessInstance[]>()

  for (const row of cardRows.value)
    byKey.set(row.definitionKey, [...(byKey.get(row.definitionKey) ?? []), row])

  return [...byKey.entries()].map(([key, members]) => ({
    key,
    rows: members,
    overdue: members.some((row) => searchRowOf(row.instanceId)?.overdue === true),
  }))
})

function toggleGroup(key: string): void {
  const next = new Set(openGroups.value)

  if (next.has(key)) next.delete(key)
  else next.add(key)

  openGroups.value = next
}

const earlierOpen = ref(false)

const { refresh, refreshing } = useProcessRefresh(() => props.caseId)
</script>

<template>
  <section
    v-if="(allowed && rows.length > 0) || waiting.length > 0"
    class="flex min-w-0 flex-col gap-2 rounded-box border border-base-300 bg-base-100 px-4 py-3"
    data-testid="case-processes"
  >
    <div class="flex items-center gap-2">
      <h3 class="flex items-center gap-2 text-sm heading-title">
        <GitBranch class="size-4" aria-hidden="true" />
        {{ t('processInstances.caseCard') }}
      </h3>
      <div class="ms-auto">
        <RefreshButton :busy="refreshing" testid="case-processes-refresh" @refresh="refresh" />
      </div>
    </div>
    <div
      v-if="first"
      class="flex min-w-0 flex-col gap-2 rounded-box border border-primary bg-base-200 p-3"
      data-testid="case-process-next"
    >
      <div class="flex min-w-0 flex-wrap items-center gap-2">
        <h4 class="text-xs font-semibold text-secondary">
          {{ t('processInstances.nextStepTitle') }}
        </h4>
        <div class="ms-auto flex min-w-0 flex-wrap justify-end gap-2">
          <CaseActionLauncher
            action="step"
            density="button"
            place="step"
            :args="{ taskId: first.taskId }"
          />
        </div>
      </div>
      <p
        class="flex flex-wrap items-center gap-2 font-semibold"
        data-testid="case-process-next-name"
      >
        <span>{{ first.name }}</span>
        <span
          v-if="first.overdue"
          class="badge badge-error badge-sm"
          data-testid="case-process-overdue"
        >
          {{ t('processTasks.overdue') }}
        </span>
      </p>
      <p v-if="first.description" class="text-sm" data-testid="case-process-description">
        {{ first.description }}
      </p>
      <p
        v-if="first.dueDate !== null"
        class="text-base-content/70 text-xs"
        data-testid="case-process-due"
      >
        {{ t('processInstances.nextStepDue', { when: formatWhen(first.dueDate, locale) }) }}
      </p>
      <p
        v-if="heldByOther(first)"
        class="text-base-content/70 text-sm"
        data-testid="case-process-held"
      >
        {{ t('processTasks.heldByOther', { name: first.assignee }) }}
      </p>
      <p v-if="mine" class="text-sm font-medium" data-testid="case-process-do-from-decide">
        {{ t('processInstances.doFromDecide') }}
      </p>
    </div>
    <ul
      v-if="others.length > 0"
      class="flex flex-col gap-1 text-sm"
      data-testid="case-process-more"
    >
      <li
        v-for="task in others"
        :key="task.taskId"
        class="flex flex-wrap items-center gap-2"
        :data-testid="`case-process-more-${task.taskId}`"
      >
        <span>{{ task.name }}</span>
        <span v-if="task.overdue" class="badge badge-error badge-sm">{{
          t('processTasks.overdue')
        }}</span>
        <span v-if="heldByOther(task)" class="text-base-content/70">
          {{ t('processTasks.heldByOther', { name: task.assignee }) }}
        </span>
      </li>
    </ul>
    <ul
      v-if="decidedRows.length > 0"
      class="flex flex-col gap-1"
      data-testid="case-process-decided"
    >
      <li
        v-for="row in decidedRows"
        :key="row.instanceId"
        class="rounded-box border-base-300 bg-base-200 flex min-w-0 flex-wrap items-center gap-2 border px-3 py-2 text-sm"
        :data-testid="`case-process-decided-${row.instanceId}`"
      >
        <Hourglass class="text-info size-4 shrink-0" aria-hidden="true" />
        <span class="min-w-0 flex-1">
          {{
            t('caseProcess.decidedInDecide', {
              process: definitionLabel(row.definitionName, row.definitionKey),
            })
          }}
        </span>
        <button
          type="button"
          class="btn btn-xs"
          data-testid="case-process-go-decide"
          @click="goToDecide"
        >
          {{ t('caseProcess.goDecide') }}
        </button>
      </li>
    </ul>
    <ul v-if="groups.length > 0" class="flex flex-col gap-2" data-testid="case-process-active">
      <li v-for="group in groups" :key="group.key">
        <CaseProcessCard
          v-if="group.rows.length === 1"
          :row="group.rows[0]!"
          :case-id="caseId"
          :search-row="searchRowOf(group.rows[0]!.instanceId)"
          :tasks="allTasks"
          :open="startsOpen(group.rows[0]!.instanceId)"
        />
        <div
          v-else
          class="border-base-300 bg-base-100 flex min-w-0 flex-col rounded-box border"
          :data-testid="`case-process-group-${group.key}`"
        >
          <button
            type="button"
            class="hover:bg-base-200 flex min-w-0 items-center gap-2 rounded-box p-3 text-start"
            :aria-expanded="openGroups.has(group.key)"
            :data-testid="`case-process-group-toggle-${group.key}`"
            @click="toggleGroup(group.key)"
          >
            <component
              :is="openGroups.has(group.key) ? ChevronDown : ChevronRight"
              class="text-base-content/50 size-4 shrink-0"
              aria-hidden="true"
            />
            <span class="min-w-0 flex-1 text-sm font-semibold">
              {{ definitionLabel(group.rows[0]!.definitionName, group.key) }}
            </span>
            <span v-if="group.overdue" class="badge badge-error badge-sm">{{
              t('processTasks.overdue')
            }}</span>
            <span class="badge badge-sm font-mono tabular-nums">{{
              t('caseProcess.groupRunning', { count: group.rows.length })
            }}</span>
          </button>
          <ul
            v-if="openGroups.has(group.key)"
            class="border-base-300 flex flex-col gap-2 border-t p-2"
          >
            <li v-for="row in group.rows" :key="row.instanceId">
              <CaseProcessCard
                :row="row"
                :case-id="caseId"
                :search-row="searchRowOf(row.instanceId)"
                :tasks="allTasks"
                :open="false"
              />
            </li>
          </ul>
        </div>
      </li>
    </ul>
    <div
      v-if="earlierRows.length > 0"
      class="flex min-w-0 flex-col gap-2"
      data-testid="case-process-earlier"
    >
      <button
        type="button"
        class="text-base-content/70 flex items-center gap-1 self-start text-xs hover:underline"
        :aria-expanded="earlierOpen"
        data-testid="case-process-earlier-toggle"
        @click="earlierOpen = !earlierOpen"
      >
        <component
          :is="earlierOpen ? ChevronDown : ChevronRight"
          class="size-4"
          aria-hidden="true"
        />
        {{
          earlierOpen
            ? t('caseProcess.hideEarlier', { count: earlierRows.length })
            : t('caseProcess.showEarlier', { count: earlierRows.length })
        }}
      </button>
      <ul v-if="earlierOpen" class="flex flex-col gap-2" data-testid="case-process-earlier-list">
        <li v-for="row in earlierRows" :key="row.instanceId">
          <CaseProcessCard
            :row="row"
            :case-id="caseId"
            :search-row="null"
            :tasks="allTasks"
            :open="false"
          />
        </li>
      </ul>
    </div>
  </section>
</template>
