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
import { useDiscardAsk } from '../../composables/useDiscardAsk'
import { computed, ref, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { ListTodo } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import TaskActions from '../../process/TaskActions.vue'
import TaskAgentFinding from '../../process/TaskAgentFinding.vue'
import type { ProcessTask } from '../../process/taskApi'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'

const props = defineProps<{ open: boolean; task: ProcessTask | null }>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const actions = useTemplateRef<HTMLElement>('actions')
const problem = ref('')
const typed = ref(false)
const discard = useDiscardAsk()

function touched(): void {
  typed.value = true
}

async function cancel(): Promise<void> {
  if (typed.value && !(await discard())) return

  emit('close')
}

watch(
  () => [props.open, props.task?.taskId],
  () => {
    problem.value = ''
    typed.value = false
  },
)

const subtitle = computed(() =>
  caseSubtitle(props.task?.caseId, props.task?.caseKey, props.task?.caseKeyValue),
)
</script>

<template>
  <DecideDialog
    :open="open"
    size="lg"
    :title="task?.name ?? ''"
    :subtitle="subtitle"
    :problem="problem"
    :icon="ListTodo"
    testid="case-process-task-dialog"
    :dirty="typed"
    @close="emit('close')"
  >
    <PanelCard compact class="min-w-0" :title="t('processTasks.task')">
      <p v-if="task?.description" class="text-sm" data-testid="case-process-task-description">
        {{ task.description }}
      </p>
      <TaskAgentFinding v-if="open && task" :instance-id="task.instanceId" />
      <div class="contents" @input="touched" @change="touched">
        <TaskActions
          v-if="task"
          :task="task"
          :actions-to="actions"
          cancellable
          @done="emit('close')"
          @cancel="cancel"
          @refused="problem = $event"
        />
      </div>
    </PanelCard>

    <template #footer>
      <div ref="actions" class="flex flex-wrap justify-end gap-2"></div>
    </template>
  </DecideDialog>
</template>
