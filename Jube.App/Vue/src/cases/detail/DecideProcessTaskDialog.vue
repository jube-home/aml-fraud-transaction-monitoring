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
import { ListTodo } from 'lucide-vue-next'
import TaskActions from '../../process/TaskActions.vue'
import TaskAgentFinding from '../../process/TaskAgentFinding.vue'
import type { ProcessTask } from '../../process/taskApi'
import DecideDialog from './DecideDialog.vue'

defineProps<{ open: boolean; task: ProcessTask | null }>()

const emit = defineEmits<{ close: [] }>()
</script>

<template>
  <DecideDialog
    :open="open"
    :title="task?.name ?? ''"
    :icon="ListTodo"
    testid="case-process-task-dialog"
    wide
    @close="emit('close')"
  >
    <p v-if="task?.description" class="text-sm" data-testid="case-process-task-description">
      {{ task.description }}
    </p>
    <TaskAgentFinding v-if="open && task" :instance-id="task.instanceId" />
    <TaskActions
      v-if="task"
      :task="task"
      cancellable
      @done="emit('close')"
      @cancel="emit('close')"
    />
  </DecideDialog>
</template>
