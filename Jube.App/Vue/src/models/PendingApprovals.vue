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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { ApiError } from '../api/useApi'
import { queryKeys } from '../api/queryKeys'
import { describeApiError } from '../api/problems'
import { directionFor } from '../i18n'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { integrityApi } from '../integrity/api'
import { approvalBusinessKey } from '../integrity/approvalStep'
import { useApi } from '../api/useApi'
import { taskApi, taskListKey } from '../process/taskApi'
import { useProcessEngine } from '../process/useProcessEngine'
import { pendingGroups, type PendingEntity } from '../integrity/model'
import type { StoryStep } from '../story/path'
import { approvalKindLabel } from '../integrity/labels'
import DataGrid from '../components/DataGrid.vue'
import type { GridColumn } from '../components/dataGridTypes'
import PendingEntitiesDetail from '../integrity/PendingEntitiesDetail.vue'
import ProblemAlert from '../components/ProblemAlert.vue'

const props = defineProps<{ modelId: number; modelGuid?: string }>()

const emit = defineEmits<{ changed: []; open: [steps: StoryStep[]] }>()

const { t, te, locale } = useI18n()
const engine = useProcessEngine()
const expandLabels = useGridExpandLabels()
const queryClient = useQueryClient()

const direction = computed(() => directionFor(locale.value))
const problems = ref<string[]>([])
const note = ref('')

const pending = useQuery({
  queryKey: computed(() => queryKeys.integrityPending(props.modelId)),
  queryFn: () => integrityApi.pending(props.modelId),
  retry: false,
})

const tasks = useQuery({
  queryKey: taskListKey,
  queryFn: taskApi.list,
  enabled: engine.on,
  retry: false,
})

const stepTasks = computed(
  () => new Map((tasks.data.value ?? []).map((task) => [task.businessKey, task] as const)),
)

const stepNames = computed(() => {
  const names: Record<string, string> = {}

  for (const row of pending.data.value ?? []) {
    const task = stepTasks.value.get(approvalBusinessKey(row.kind, row.entityId, row.version))

    if (task) names[`${row.kind}|${row.entityId}|${row.version}`] = task.name
  }

  return names
})

const bindings = useQuery({
  queryKey: computed(() => ['service', 'ProcessBinding', 'guid', props.modelGuid ?? '']),
  queryFn: () =>
    useApi<{ decisionKindId: number; enabled: boolean }[]>(
      `/api/ProcessBinding/ByEntityGuid/${props.modelGuid}`,
    ),
  enabled: computed(() => (props.modelGuid ?? '') !== '' && engine.on.value),
  retry: false,
})

const bound = computed(() =>
  (bindings.data.value ?? []).some((b) => b.decisionKindId === 9 && b.enabled),
)

const groups = computed(() => pendingGroups(pending.data.value ?? []))
const rows = computed(() =>
  groups.value.map((group) => ({
    ...group,
    id: group.kind,
    kindLabel: approvalKindLabel(t, te, group.kind, group.kindName),
  })),
)
const forbidden = computed(
  () => pending.error.value instanceof ApiError && pending.error.value.kind === 'forbidden',
)

async function refresh(): Promise<void> {
  await queryClient.invalidateQueries({ queryKey: queryKeys.integrityPending(props.modelId) })
  emit('changed')
}

function failure(error: unknown, action: 'approve' | 'reject' | 'values'): void {
  note.value = ''
  problems.value = describeApiError(error, {
    failed:
      action === 'values'
        ? t('integrity.pending.valuesFailed')
        : t('integrity.pending.refusedAction', {
            action:
              action === 'approve' ? t('integrity.pending.approve') : t('integrity.pending.reject'),
          }),
    refused: t('integrity.pending.noPermission'),
  })
}

const decide = useMutation({
  mutationFn: (input: { action: 'Approve' | 'Reject'; entity: PendingEntity }) =>
    integrityApi.decide(input.action, {
      kind: input.entity.kind,
      entityId: input.entity.entityId,
      version: input.entity.version,
      note: null,
    }),
  onSuccess: async () => {
    problems.value = []
    note.value = ''
    await refresh()
  },
  onError: (error, input) => failure(error, input.action === 'Approve' ? 'approve' : 'reject'),
})

const approveValues = useMutation({
  mutationFn: (entity: PendingEntity) => integrityApi.approveValues(entity.kind, entity.entityId),
  onSuccess: async (result) => {
    problems.value = result.refusals
    note.value = t('integrity.pending.approvedValues', { count: result.approved })
    await refresh()
  },
  onError: (error) => failure(error, 'values'),
})

const completeStep = useMutation({
  mutationFn: (input: { action: 'approve' | 'reject'; entity: PendingEntity; taskId: string }) =>
    taskApi.complete(input.taskId, null, input.action),
  onSuccess: async () => {
    problems.value = []
    note.value = ''
    await queryClient.invalidateQueries({ queryKey: taskListKey })
    await refresh()
  },
  onError: (error, input) => failure(error, input.action),
})

function onEntityAction(action: string, entity: PendingEntity): void {
  const step = stepTasks.value.get(
    approvalBusinessKey(entity.kind, entity.entityId, entity.version),
  )

  if ((action === 'approve' || action === 'reject') && step?.offersOutcome) {
    completeStep.mutate({ action, entity, taskId: step.taskId })
  } else if (action === 'approve') decide.mutate({ action: 'Approve', entity })
  else if (action === 'reject') decide.mutate({ action: 'Reject', entity })
  else if (action === 'values') approveValues.mutate(entity)
}

const busyId = computed(() => {
  const entity = decide.isPending.value
    ? decide.variables.value?.entity
    : completeStep.isPending.value
      ? completeStep.variables.value?.entity
      : approveValues.isPending.value
        ? approveValues.variables.value
        : undefined

  return entity ? `${entity.kind}|${entity.entityId}` : undefined
})

const columns = computed<GridColumn[]>(() => [
  { field: 'kindLabel', title: t('integrity.pending.col.kind'), minWidth: 220 },
  {
    field: 'count',
    title: t('integrity.pending.col.waiting'),
    align: 'end',
    mono: true,
    width: 240,
  },
  {
    field: 'deletions',
    title: t('integrity.pending.col.deletions'),
    align: 'end',
    mono: true,
    width: 190,
  },
])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="pending-approvals">
    <p v-if="note" key="note" class="text-sm" role="status" data-testid="pending-note">
      {{ note }}
    </p>
    <ProblemAlert
      v-if="problems.length > 0"
      key="problems"
      :reasons="problems"
      data-testid="pending-problems"
    />

    <ProblemAlert
      v-if="forbidden"
      key="forbidden"
      :reasons="[t('integrity.pending.noView')]"
      data-testid="pending-error"
    />
    <ProblemAlert
      v-else-if="pending.isError.value"
      key="failed"
      :reasons="[t('integrity.pending.loadFailed')]"
      data-testid="pending-error"
    />
    <DataGrid
      v-else
      key="grid"
      :columns="columns"
      :rows="rows"
      :direction="direction"
      :empty-text="t('integrity.pending.nothing')"
      :label="t('integrity.pending.label')"
      auto-height
      :expand-labels="expandLabels"
    >
      <template #summary="{ id: kind }">
        <PendingEntitiesDetail
          :entities="groups.find((group) => group.kind === kind)?.entities ?? []"
          :busy-id="busyId"
          :step-names="stepNames"
          :bound="bound"
          @changed="refresh"
          @action="onEntityAction"
          @open="(steps) => emit('open', steps)"
        />
      </template>
    </DataGrid>
  </div>
</template>
