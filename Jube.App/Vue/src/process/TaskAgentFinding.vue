<!--
  Copyright (C) 2022-present Jube Holdings Limited.

  This file is part of Jube™ software.

  Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
  as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
  Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
  of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

  You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
  see <https://www.gnu.org/licenses/>.
-->

<script setup vapor lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'
import { useQuery } from '@tanstack/vue-query'
import { Bot } from 'lucide-vue-next'
import { instanceApi, instanceDetailKey } from './instanceApi'

const props = defineProps<{ instanceId: number }>()

const { t } = useI18n()

const detail = useQuery({
  queryKey: computed(() => instanceDetailKey(props.instanceId)),
  queryFn: () => instanceApi.get(props.instanceId),
  staleTime: 10_000,
  retry: false,
})

function variable(name: string): string | null {
  const variables = detail.data.value?.variables

  return Array.isArray(variables)
    ? (variables.find((found) => found.name === name || found.name.endsWith(`_${name}`))?.value ??
        null)
    : null
}

const status = computed(() => variable('agentStatus'))
const answer = computed(() => variable('answer'))
const present = computed(() => status.value !== null)
const unavailable = computed(() => status.value === 'Unavailable')
const incomplete = computed(
  () => status.value !== null && status.value !== 'Completed' && !unavailable.value,
)

const runId = computed(() => {
  const parsed = Number(variable('rootRunId'))

  return Number.isInteger(parsed) && parsed > 0 ? parsed : null
})
</script>

<template>
  <div
    v-if="present"
    role="status"
    class="alert alert-soft alert-vertical items-start gap-1 text-sm"
    data-testid="task-agent-finding"
  >
    <h3 class="flex items-center gap-2 font-semibold">
      <Bot class="size-4" aria-hidden="true" />
      {{ t('caseProcess.agentFindingTitle') }}
    </h3>
    <p v-if="unavailable" data-testid="task-agent-unavailable">
      {{ t('caseProcess.agentFindingUnavailable') }}
    </p>
    <template v-else>
      <p v-if="incomplete" data-testid="task-agent-incomplete">
        {{ t('caseProcess.agentFindingIncomplete', { status: status }) }}
      </p>
      <p v-if="answer" class="whitespace-pre-line break-words" data-testid="task-agent-answer">
        {{ answer }}
      </p>
    </template>
    <RouterLink
      v-if="runId !== null"
      class="link text-xs"
      :to="{ name: 'adminAskJoobyRun', params: { rootRunId: runId } }"
      data-testid="task-agent-run"
    >
      {{ t('processInstances.askJoobyRun') }}
    </RouterLink>
  </div>
</template>
