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
import { useI18n } from 'vue-i18n'
import { ListTodo } from 'lucide-vue-next'
import type { ProcessTask } from '../../process/taskApi'
import DecideTile from './DecideTile.vue'

withDefaults(defineProps<{ tasks: ProcessTask[]; firstHotkey?: string }>(), {
  firstHotkey: undefined,
})

const emit = defineEmits<{ select: [task: ProcessTask] }>()

const { t } = useI18n()
</script>

<template>
  <p
    v-if="tasks.length === 0"
    key="empty"
    class="text-sm text-base-content/70"
    data-testid="case-decide-next-steps-empty"
  >
    {{ t('caseDetail.decide.cards.nextStepsEmpty') }}
  </p>
  <div v-else key="tiles" class="grid min-w-0 grid-cols-1 gap-2 *:min-w-0 @xl:grid-cols-2">
    <DecideTile
      v-for="(task, index) in tasks"
      :key="`step-${task.taskId}`"
      :icon="ListTodo"
      :label="t('caseDetail.decide.tile.nextStep.label', { task: task.name })"
      :tip="t('caseDetail.decide.tile.nextStep.tip')"
      :hint="
        task.assignee && !task.claimedByMe
          ? t('caseDetail.decide.takeOver.stepAssigned', { user: task.assignee })
          : ''
      "
      tone="primary"
      :hotkey="index === 0 ? firstHotkey : undefined"
      :testid="`case-decide-tab-nextstep-${task.taskId}`"
      @select="emit('select', task)"
    />
  </div>
</template>
