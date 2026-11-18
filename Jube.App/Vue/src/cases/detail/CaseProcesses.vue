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
import {GitBranch} from 'lucide-vue-next'
import {meQueryOptions} from '../../auth/me'
import BpmnPreview from '../../process/BpmnPreview.vue'
import {definitionLabel} from '../../process/definitionName'
import {useDiagramDetails} from '../../process/useDiagramDetails'
import {
  formatWhen,
  historyMarkers,
  instanceApi,
  instanceDetailKey,
  instanceListKey,
  startPermission,
  stateClass,
} from '../../process/instanceApi'
import {searchApi, searchKey, waitKinds, type SearchRow} from '../../process/searchApi'
import {completePermission, heldByOther, taskApi, taskListKey} from '../../process/taskApi'
import {waitingDuration} from '../../process/waiting'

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

const tasks = useQuery({
  queryKey: taskListKey,
  queryFn: () => taskApi.list(),
  enabled: mayComplete,
  staleTime: 10_000,
  retry: false,
})

const waiting = computed(() =>
  (Array.isArray(tasks.data.value) ? tasks.data.value : []).filter((task) => task.caseId === props.caseId),
)

const runningRows = computed(() => rows.value.filter((row) => row.state === 'ACTIVE'))
const first = computed(() => waiting.value.find((task) => !heldByOther(task)) ?? waiting.value[0] ?? null)
const others = computed(() => waiting.value.filter((task) => task !== first.value))
const mine = computed(() => first.value !== null && !heldByOther(first.value))
const shown = computed(() => runningRows.value[0] ?? rows.value[0] ?? null)

const detail = useQuery({
  queryKey: computed(() => instanceDetailKey(shown.value?.instanceId ?? 0)),
  queryFn: () => instanceApi.get(shown.value!.instanceId),
  enabled: computed(() => allowed.value && shown.value !== null),
  refetchInterval: 15_000,
  retry: false,
})

const waitingOn = useQuery({
  queryKey: computed(() => [...searchKey, 'case', props.caseId] as const),
  queryFn: () => searchApi.search({businessKey: key.value, state: 'running', limit: 5}),
  enabled: computed(() => allowed.value && runningRows.value.length > 0 && first.value === null),
  staleTime: 10_000,
  retry: false,
})

const waitingRows = computed(() =>
  Array.isArray(waitingOn.data.value?.rows) ? waitingOn.data.value.rows.filter((row) => row.state === 'RUNNING') : [],
)

function sentence(row: SearchRow): string {
  const who =
    row.waitingOnKind === waitKinds.role
      ? t('processInstances.waitingRole', {name: row.waitingOnName ?? ''})
      : row.waitingOnKind === waitKinds.person
        ? t('processInstances.waitingPerson', {name: row.waitingOnName ?? ''})
        : row.waitingOnKind === waitKinds.timer
          ? t('processInstances.waitingTimer')
          : row.waitingOnKind === waitKinds.message
            ? t('processInstances.waitingMessage')
            : t('processInstances.waitingNothing')

  const step = row.stepName ? `: ${row.stepName}` : ''
  const since = waitingDuration(row.waitingSince, locale.value)

  return `${who}${step}${since === '' ? '' : `, ${t('processInstances.waitingFor', {duration: since})}`}`
}

const details = useDiagramDetails(
  () => detail.data.value,
  () => (Array.isArray(tasks.data.value) ? tasks.data.value : undefined),
  () => waitingRows.value.find((row) => row.instanceId === shown.value?.instanceId) ?? null,
)

const markers = computed(() =>
  detail.data.value ? historyMarkers(detail.data.value) : {completed: [], active: [], incident: []},
)
</script>

<template>
  <section v-if="(allowed && rows.length > 0) || waiting.length > 0" class="flex min-w-0 flex-col gap-2 rounded-box border border-base-300 bg-base-100 px-4 py-3" data-testid="case-processes">
    <h3 class="flex items-center gap-2 text-sm font-semibold">
      <GitBranch class="size-4" aria-hidden="true"/>
      {{ t('processInstances.caseCard') }}
    </h3>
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
    <ul v-if="!first && waitingRows.length > 0" class="flex flex-col gap-1 text-sm" data-testid="case-process-waiting-on">
      <li v-for="row in waitingRows" :key="row.instanceId" class="flex flex-wrap items-center gap-2">
        <span>{{ sentence(row) }}</span>
        <span v-if="row.overdue" class="badge badge-error badge-sm">{{ t('processTasks.overdue') }}</span>
      </li>
    </ul>
    <p v-else-if="!first && runningRows.length > 0" class="text-base-content/70 text-sm" data-testid="case-process-others">
      {{ t('processInstances.waitingOnOthers', {count: runningRows.length}) }}
    </p>
    <ul class="flex flex-col gap-1 text-sm">
      <li v-for="row in rows" :key="row.instanceId" class="flex flex-wrap items-center gap-2">
        <RouterLink class="link" :to="{name: 'adminProcessInstance', params: {id: row.instanceId}}"
                    :title="row.definitionKey" :data-testid="`case-process-${row.instanceId}`">
          {{ definitionLabel(row.definitionName, row.definitionKey) }}
        </RouterLink>
        <span class="badge badge-sm" :class="stateClass(row.state)">{{
            t(`processInstances.states.${row.state}`)
          }}</span>
        <span class="text-base-content/60 text-xs">{{ formatWhen(row.createdDate, locale) }}</span>
      </li>
    </ul>
    <details v-if="detail.data.value?.diagramXml" open class="collapse collapse-arrow rounded-box border border-base-300 bg-base-200"
             data-testid="case-process-diagram">
      <summary class="collapse-title text-sm font-semibold">
        {{ t('processInstances.caseDiagram', {process: definitionLabel(detail.data.value.instance.definitionName, detail.data.value.instance.definitionKey)}) }}
      </summary>
      <div class="collapse-content min-w-0">
        <BpmnPreview :xml="detail.data.value.diagramXml" :markers="markers" :details="details"/>
      </div>
    </details>
  </section>
</template>
