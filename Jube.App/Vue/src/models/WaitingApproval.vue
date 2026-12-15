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
import { useCollapsedCards } from '../preferences/useCollapsedCards'
import { useQuery } from '@tanstack/vue-query'
import ApprovalChanges from '../components/ApprovalChanges.vue'
import ApprovalDecisionCard from '../components/ApprovalDecisionCard.vue'
import { approvalBusinessKey } from '../integrity/approvalStep'
import { approvalKindOf, type PendingEntity } from '../integrity/model'
import PendingEntitySummary from '../integrity/PendingEntitySummary.vue'
import { taskApi, taskListKey } from '../process/taskApi'
import type { StoryStep } from '../story/path'
import PendingApprovalStep from './PendingApprovalStep.vue'
import type { DecisionAction } from './useApprovalDecisions'

const props = defineProps<{ entity: PendingEntity; bound?: boolean; busy?: boolean }>()

const emit = defineEmits<{
  decide: [action: DecisionAction, note: string]
  changed: []
  open: [steps: StoryStep[]]
}>()

const { t } = useI18n()
const cards = useCollapsedCards()

const tasks = useQuery({ queryKey: taskListKey, queryFn: taskApi.list, retry: false })

const decidedByTask = computed(() => {
  const key = approvalBusinessKey(props.entity.kind, props.entity.entityId, props.entity.version)

  return tasks.data.value?.some((task) => task.businessKey === key && task.offersOutcome) ?? false
})

const hasValues = computed(
  () => approvalKindOf(props.entity.kind)?.valueKind !== undefined && props.entity.valueCount > 0,
)

const suffix = computed(() => `${props.entity.kind}-${props.entity.entityId}`)
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" :data-testid="`waiting-approval-${suffix}`">
    <ApprovalDecisionCard
      v-if="!decidedByTask || hasValues"
      key="decide"
      prefix="waiting"
      :suffix="suffix"
      :busy="busy"
      :no-note="decidedByTask"
      :values="hasValues"
      @decide="(action, note) => emit('decide', action, note)"
    />
    <ApprovalChanges
      key="changes"
      :kind="entity.kind"
      :entity-id="entity.entityId"
      :version="entity.version"
    />
    <PendingApprovalStep :entity="entity" :bound="bound" @changed="emit('changed')" />
    <details
      class="group collapse collapse-arrow border border-base-300 bg-base-100"
      :data-testid="`waiting-record-${suffix}`"
      :open="cards.isOpen('waitingApproval:fullRecord', true)"
      @toggle="cards.toggled('waitingApproval:fullRecord', $event, false, true)"
    >
      <summary
        class="collapse-title flex min-h-0 items-center rounded-box border-t-2 border-t-accent bg-base-200 py-2 ps-4 pe-12 text-sm heading-title group-open:rounded-b-none group-open:border-b group-open:border-b-base-300"
      >
        {{ t('approval.fullRecord') }}
      </summary>
      <div class="collapse-content min-w-0 pt-4">
        <PendingEntitySummary :entity="entity" @open="(steps) => emit('open', steps)" />
      </div>
    </details>
  </div>
</template>
