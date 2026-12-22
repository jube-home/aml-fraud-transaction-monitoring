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
import { useQuery } from '@tanstack/vue-query'
import { hasPermission, meQueryOptions } from '../auth/me'
import ApiAlert from '../components/ApiAlert.vue'
import EmptyState from '../components/EmptyState.vue'
import PanelCard from '../components/PanelCard.vue'
import ProcessMapHosts from './ProcessMapHosts.vue'
import ProcessEngineOff from './ProcessEngineOff.vue'
import ProcessMapGraph from './ProcessMapGraph.vue'
import { mapApi, mapKey, mapPermission, mapRowsOf } from './mapApi'
import { useProcessEngine } from './useProcessEngine'

const props = defineProps<{ guid: string }>()

const { t } = useI18n()
const me = useQuery(meQueryOptions)
const engine = useProcessEngine()
const allowed = computed(() => hasPermission(me.data.value, mapPermission))
const present = computed(() => props.guid !== '')

const map = useQuery({
  queryKey: computed(() => [...mapKey, 'caseWorkflow', props.guid] as const),
  queryFn: () => mapApi.caseWorkflow(props.guid),
  enabled: computed(() => allowed.value && present.value && engine.on.value),
  retry: false,
})

const attached = computed(() => (map.data.value?.hosts ?? []).length > 0)
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="workflow-process-overview">
    <ProcessEngineOff v-if="engine.off.value" key="off" />
    <template v-else-if="allowed && present">
      <ApiAlert v-if="map.isError.value" key="failed">{{ t('processMap.failed') }}</ApiAlert>
      <template v-else-if="attached">
        <PanelCard :title="t('processMap.diagram')" compact data-testid="workflow-process-map">
          <ProcessMapGraph :path="mapApi.caseWorkflowSvgPath(guid)" />
        </PanelCard>
        <PanelCard :title="t('processMap.hostsTitle')" compact data-testid="workflow-process-hosts">
          <ProcessMapHosts :rows="mapRowsOf(map.data.value!, false)" />
        </PanelCard>
      </template>
      <EmptyState v-else-if="map.isSuccess.value" key="none">{{ t('processMap.none') }}</EmptyState>
    </template>
  </div>
</template>
