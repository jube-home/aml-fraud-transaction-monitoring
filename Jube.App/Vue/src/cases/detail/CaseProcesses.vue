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
import {GitBranch} from 'lucide-vue-next'
import {meQueryOptions} from '../../auth/me'
import BpmnPreview from '../../process/BpmnPreview.vue'
import {
  formatWhen,
  historyMarkers,
  instanceApi,
  instanceDetailKey,
  instanceListKey,
  startPermission,
  stateClass,
} from '../../process/instanceApi'
import {instanceKey} from '../../process/instanceApi'
import {processApi} from '../../process/processApi'
import {useToasts} from '../../stores/toasts'
import {completePermission, heldByOther, taskApi, taskListKey} from '../../process/taskApi'

const props = defineProps<{ caseId: number }>()

const {t, locale} = useI18n()
const me = useQuery(meQueryOptions)
const toasts = useToasts()
const client = useQueryClient()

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
const first = computed(() => waiting.value[0] ?? null)
const shown = computed(() => runningRows.value[0] ?? rows.value[0] ?? null)

const detail = useQuery({
  queryKey: computed(() => instanceDetailKey(shown.value?.instanceId ?? 0)),
  queryFn: () => instanceApi.get(shown.value!.instanceId),
  enabled: computed(() => allowed.value && shown.value !== null),
  refetchInterval: 15_000,
  retry: false,
})

const definitions = useQuery({
  queryKey: ['service', 'ProcessDefinition', 'startable'],
  queryFn: () => processApi.list(),
  enabled: allowed,
  staleTime: 60_000,
  retry: false,
})

const startable = computed(() =>
  (Array.isArray(definitions.data.value) ? definitions.data.value : []).filter(
    (definition) => definition.kind === 1 && definition.approvedVersionNumber !== null,
  ),
)

const chosen = ref('')

const start = useMutation({
  mutationFn: () => instanceApi.start(chosen.value, key.value, crypto.randomUUID()),
  onSuccess: () => {
    toasts.success(t('processInstances.startedToast'))
    chosen.value = ''
    void client.invalidateQueries({queryKey: instanceKey})
  },
  onError: (error) => toasts.apiError(error),
})

const markers = computed(() =>
  detail.data.value ? historyMarkers(detail.data.value) : {completed: [], active: [], incident: []},
)
</script>

<template>
  <section v-if="(allowed && (rows.length > 0 || startable.length > 0)) || waiting.length > 0" class="flex min-w-0 flex-col gap-2 rounded-box border border-base-300 bg-base-100 px-4 py-3" data-testid="case-processes">
    <h3 class="flex items-center gap-2 text-sm font-semibold">
      <GitBranch class="size-4" aria-hidden="true"/>
      {{ t('processInstances.caseCard') }}
    </h3>
    <p v-if="first" class="flex flex-wrap items-center gap-2 text-sm" data-testid="case-process-next">
      <span>{{ t('processInstances.nextStep', {task: first.name}) }}</span>
      <span v-if="first.overdue" class="badge badge-error badge-sm">{{ t('processTasks.overdue') }}</span>
      <span v-if="heldByOther(first)" class="text-base-content/70">
        {{ t('processTasks.heldByOther', {name: first.assignee}) }}
      </span>
      <RouterLink class="btn btn-xs btn-primary" :to="{name: 'processTasks'}" data-testid="case-process-do-it">
        {{ t('processInstances.doItNow') }}
      </RouterLink>
    </p>
    <p v-if="waiting.length > 1" class="text-sm" data-testid="case-process-tasks">
      <RouterLink class="link" :to="{name: 'processTasks'}">
        {{ t('processInstances.caseTasks', {count: waiting.length}) }}
      </RouterLink>
    </p>
    <p v-else-if="!first && runningRows.length > 0" class="text-base-content/70 text-sm" data-testid="case-process-others">
      {{ t('processInstances.waitingOnOthers', {count: runningRows.length}) }}
    </p>
    <ul class="flex flex-col gap-1 text-sm">
      <li v-for="row in rows" :key="row.instanceId" class="flex flex-wrap items-center gap-2">
        <RouterLink class="link" :to="{name: 'adminProcessInstance', params: {id: row.instanceId}}"
                    :data-testid="`case-process-${row.instanceId}`">
          {{ row.definitionKey }}
        </RouterLink>
        <span class="badge badge-sm" :class="stateClass(row.state)">{{
            t(`processInstances.states.${row.state}`)
          }}</span>
        <span class="text-base-content/60 text-xs">{{ formatWhen(row.createdDate, locale) }}</span>
      </li>
    </ul>
    <form v-if="allowed && startable.length > 0" class="flex flex-wrap items-center gap-2"
          data-testid="case-process-start" @submit.prevent="start.mutate()">
      <label class="sr-only" for="case-process-choice">{{ t('processInstances.startLabel') }}</label>
      <select id="case-process-choice" v-model="chosen" class="select select-sm w-64" data-testid="case-process-choice">
        <option value="" disabled>{{ t('processInstances.startPlaceholder') }}</option>
        <option v-for="definition in startable" :key="definition.definitionKey" :value="definition.definitionKey">
          {{ definition.name }}
        </option>
      </select>
      <button type="submit" class="btn btn-sm" :disabled="chosen === '' || start.isPending.value"
              data-testid="case-process-start-button">
        {{ t('processInstances.startAction') }}
      </button>
    </form>
    <details v-if="detail.data.value?.diagramXml" open class="collapse collapse-arrow rounded-box border border-base-300 bg-base-200"
             data-testid="case-process-diagram">
      <summary class="collapse-title text-sm font-semibold">
        {{ t('processInstances.caseDiagram', {process: detail.data.value.instance.definitionKey}) }}
      </summary>
      <div class="collapse-content min-w-0">
        <BpmnPreview :xml="detail.data.value.diagramXml" :markers="markers"/>
      </div>
    </details>
  </section>
</template>
