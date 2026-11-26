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
import { Map as MapIcon } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import PanelCard from '../components/PanelCard.vue'
import ProcessMapTree from './ProcessMapTree.vue'
import ProcessMapGraph from './ProcessMapGraph.vue'
import { mapApi, mapKey, mapPermission } from './mapApi'
import { useProcessEngine } from './useProcessEngine'

const props = defineProps<{ guid: string }>()

const { t } = useI18n()
const me = useQuery(meQueryOptions)
const engine = useProcessEngine()
const allowed = computed(() => hasPermission(me.data.value, mapPermission))
const present = computed(() => props.guid !== '')

const map = useQuery({
  queryKey: computed(() => [...mapKey, 'model', props.guid] as const),
  queryFn: () => mapApi.get(props.guid),
  enabled: computed(() => allowed.value && present.value && engine.on.value),
  retry: false,
})

const hosts = computed(() => map.data.value?.nodes ?? [])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="model-process-panels">
    <PanelCard
      v-if="allowed && present && hosts.length > 0"
      :title="t('processMap.modelTitle')"
      :hint="t('processMap.modelHint')"
      compact
      data-testid="model-workflows"
    >
      <template #icon>
        <MapIcon class="size-4" />
      </template>
      <ProcessMapGraph :map="map.data.value!" />
      <ProcessMapTree :map="map.data.value!" />
    </PanelCard>
  </div>
</template>
