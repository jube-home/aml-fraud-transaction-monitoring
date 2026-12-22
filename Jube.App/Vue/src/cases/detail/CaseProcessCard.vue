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
import { RouterLink } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { ChevronDown, ChevronRight } from 'lucide-vue-next'
import BpmnPreview from '../../process/BpmnPreview.vue'
import { definitionLabel } from '../../process/definitionName'
import { buildInstanceDetails } from '../../process/useDiagramDetails'
import {
  historyMarkers,
  instanceApi,
  instanceDetailKey,
  type ProcessInstance,
} from '../../process/instanceApi'
import { buildPath } from '../../process/processPath'
import ProcessPath from '../../process/ProcessPath.vue'
import { waitKinds, type SearchRow } from '../../process/searchApi'
import type { ProcessTask } from '../../process/taskApi'
import { waitingSentence } from '../../process/waitingSentence'
import { waitingDuration } from '../../process/waiting'
import CaseDecisionLog from './CaseDecisionLog.vue'

const props = defineProps<{
  row: ProcessInstance
  caseId: number
  searchRow: SearchRow | null
  tasks: ProcessTask[]
  open: boolean
}>()

const { t, locale } = useI18n()

const opened = ref(props.open)
const diagram = ref(false)
const active = computed(() => props.row.state === 'ACTIVE')

const detail = useQuery({
  queryKey: computed(() => instanceDetailKey(props.row.instanceId)),
  queryFn: () => instanceApi.get(props.row.instanceId),
  enabled: opened,
  refetchInterval: computed(() => (active.value ? 15_000 : false)),
  retry: false,
})

const details = computed(() =>
  detail.data.value
    ? buildInstanceDetails(detail.data.value, props.tasks, props.searchRow)
    : undefined,
)

const steps = computed(() =>
  detail.data.value ? buildPath(detail.data.value.diagramXml, detail.data.value, locale.value) : [],
)

const markers = computed(() =>
  detail.data.value
    ? historyMarkers(detail.data.value)
    : { completed: [], active: [], incident: [] },
)

const replyHint = computed(
  () => active.value && props.searchRow?.waitingOnKindId === waitKinds.message,
)

const summary = computed(() => {
  if (active.value) {
    return props.searchRow
      ? waitingSentence(t, locale.value, props.searchRow)
      : t('caseProcess.preparing')
  }

  const ago = waitingDuration(props.row.endTime ?? props.row.createdDate, locale.value)

  return ago === ''
    ? t(`processInstances.states.${props.row.state}`)
    : `${t(`processInstances.states.${props.row.state}`)}, ${t('caseProcess.endedAgo', { duration: ago })}`
})
</script>

<template>
  <div
    class="border-base-300 flex min-w-0 flex-col rounded-box border bg-base-100"
    :data-testid="`case-process-card-${row.instanceId}`"
    :data-state="row.state"
  >
    <button
      type="button"
      class="flex min-w-0 items-start gap-2 rounded-box p-3 text-start hover:bg-base-200"
      :aria-expanded="opened"
      :data-testid="`case-process-${row.instanceId}`"
      :title="row.definitionKey"
      @click="opened = !opened"
    >
      <component
        :is="opened ? ChevronDown : ChevronRight"
        class="text-base-content/50 mt-0.5 size-4 shrink-0"
        aria-hidden="true"
      />
      <span class="flex min-w-0 flex-1 flex-col gap-0.5">
        <span class="flex flex-wrap items-center gap-2 text-sm font-semibold">
          <span>{{ definitionLabel(row.definitionName, row.definitionKey) }}</span>
          <span v-if="active && searchRow?.overdue" class="badge badge-error badge-sm">{{
            t('processTasks.overdue')
          }}</span>
        </span>
        <span
          class="text-base-content/70 text-xs"
          :data-testid="`case-process-summary-${row.instanceId}`"
          >{{ summary }}</span
        >
        <span
          v-if="replyHint"
          class="text-base-content/70 text-xs"
          :data-testid="`case-process-reply-hint-${row.instanceId}`"
          >{{ t('processInstances.waitingMessageHint') }}</span
        >
      </span>
    </button>
    <div
      v-if="opened"
      class="flex min-w-0 flex-col gap-2 border-t border-base-300 p-3"
      :data-testid="`case-process-body-${row.instanceId}`"
    >
      <p v-if="detail.isPending.value" class="text-base-content/70 text-sm" role="status">
        {{ t('caseProcess.loading') }}
      </p>
      <p v-else-if="detail.isError.value" class="text-sm" role="alert">
        {{ t('processInstances.failed') }}
      </p>
      <template v-else-if="detail.data.value">
        <p v-if="!detail.data.value.engineReachable" class="text-base-content/70 text-xs">
          {{ t('processInstances.engineDown') }}
        </p>
        <h4 class="text-xs font-semibold text-secondary">{{ t('caseProcess.pathTitle') }}</h4>
        <ProcessPath v-if="steps.length > 0" :steps="steps" :details="details" />
        <p v-else class="text-base-content/70 text-sm" data-testid="case-process-no-steps">
          {{ t('caseProcess.noSteps') }}
        </p>
        <div class="flex flex-wrap items-center gap-3 text-xs">
          <button
            v-if="detail.data.value.diagramXml"
            type="button"
            class="btn btn-ghost btn-xs"
            :aria-expanded="diagram"
            :data-testid="`case-process-diagram-toggle-${row.instanceId}`"
            @click="diagram = !diagram"
          >
            {{ diagram ? t('caseProcess.hideDiagram') : t('caseProcess.showDiagram') }}
          </button>
          <RouterLink
            class="link"
            target="_blank"
            rel="noopener"
            :to="{ name: 'adminProcessInstance', params: { id: row.instanceId } }"
            :data-testid="`case-process-open-${row.instanceId}`"
          >
            {{ t('caseProcess.openFull') }}
          </RouterLink>
        </div>
        <div
          v-if="diagram && detail.data.value.diagramXml"
          class="min-w-0"
          data-testid="case-process-diagram"
        >
          <BpmnPreview
            :xml="detail.data.value.diagramXml"
            :markers="markers"
            :details="details"
            quiet
          />
        </div>
        <CaseDecisionLog :case-id="caseId" :process-instance-id="row.instanceId" embedded />
      </template>
    </div>
  </div>
</template>
