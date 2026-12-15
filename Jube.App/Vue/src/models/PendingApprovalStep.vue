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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { useFormat } from '../composables/useFormat'
import { hasPermission, meQueryOptions } from '../auth/me'
import { useToasts } from '../stores/toasts'
import { approvalBusinessKey, approvalPermissions, startApproval } from '../integrity/approvalStep'
import type { PendingEntity } from '../integrity/model'
import { instanceApi, instanceListKey } from '../process/instanceApi'
import { taskApi, taskListKey } from '../process/taskApi'
import TaskActions from '../process/TaskActions.vue'
import PanelCard from '../components/PanelCard.vue'
import { queryKeys } from '../api/queryKeys'

const props = defineProps<{ entity: PendingEntity; bound?: boolean }>()
const emit = defineEmits<{ changed: [] }>()

const { t } = useI18n()
const { dateTime } = useFormat()
const toasts = useToasts()
const client = useQueryClient()

const me = useQuery(meQueryOptions)
const key = computed(() =>
  approvalBusinessKey(props.entity.kind, props.entity.entityId, props.entity.version),
)

const tasks = useQuery({ queryKey: taskListKey, queryFn: taskApi.list, retry: false })
const task = computed(() =>
  tasks.data.value?.find((candidate) => candidate.businessKey === key.value),
)

const instances = useQuery({
  queryKey: computed(() => instanceListKey(key.value, '')),
  queryFn: () => instanceApi.list(key.value, ''),
  retry: false,
})
const running = computed(() =>
  instances.data.value?.find((candidate) => candidate.state === 'ACTIVE'),
)

const maySend = computed(() => hasPermission(me.data.value, ...approvalPermissions))

const send = useMutation({
  mutationFn: () => startApproval(props.entity.kind, props.entity.entityId, props.entity.version),
  onSuccess: async () => {
    toasts.success(t('integrity.pending.step.sent'))
    await client.invalidateQueries({ queryKey: queryKeys.service('ProcessInstance') })
    await client.invalidateQueries({ queryKey: taskListKey })
    emit('changed')
  },
  onError: (error) => toasts.apiError(error),
})

async function done(): Promise<void> {
  await client.invalidateQueries({ queryKey: taskListKey })
  await client.invalidateQueries({ queryKey: queryKeys.service('ProcessInstance') })
  emit('changed')
}
</script>

<template>
  <PanelCard
    v-if="task"
    key="yours"
    compact
    :title="task.name"
    :hint="task.definitionName ?? undefined"
    :data-testid="`pending-step-${entity.kind}-${entity.entityId}`"
  >
    <div class="flex flex-col gap-2">
      <p v-if="task.description" class="text-sm">{{ task.description }}</p>
      <p
        v-if="task.dueDate"
        class="text-xs"
        :class="task.overdue ? 'text-error' : 'text-secondary'"
      >
        {{
          task.overdue
            ? t('integrity.pending.step.overdue')
            : t('integrity.pending.step.due', { when: dateTime(task.dueDate) })
        }}
      </p>
      <TaskActions :task="task" @done="done" />
    </div>
  </PanelCard>
  <PanelCard
    v-else-if="running"
    key="waiting"
    compact
    :title="t('integrity.pending.step.waitingTitle')"
    :data-testid="`pending-step-${entity.kind}-${entity.entityId}`"
  >
    <p class="text-sm">
      {{
        t('integrity.pending.step.waiting', {
          process: running.definitionName ?? running.definitionKey,
          user: running.startedUser,
        })
      }}
    </p>
  </PanelCard>
  <PanelCard
    v-else-if="bound && maySend && instances.isSuccess.value"
    key="send"
    compact
    :title="t('integrity.pending.step.sendTitle')"
    :hint="t('integrity.pending.step.sendHint')"
    :data-testid="`pending-step-${entity.kind}-${entity.entityId}`"
  >
    <button
      type="button"
      class="btn btn-sm btn-primary"
      :disabled="send.isPending.value"
      :data-testid="`pending-send-${entity.kind}-${entity.entityId}`"
      @click="send.mutate()"
    >
      {{ t('integrity.pending.step.send') }}
    </button>
  </PanelCard>
</template>
