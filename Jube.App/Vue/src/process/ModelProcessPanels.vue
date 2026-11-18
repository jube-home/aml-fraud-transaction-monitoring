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
import {computed} from 'vue'
import {useI18n} from 'vue-i18n'
import {useQuery} from '@tanstack/vue-query'
import {hasPermission, meQueryOptions} from '../auth/me'
import ProcessBindingPanels from './ProcessBindingPanels.vue'
import ProcessMapTree from './ProcessMapTree.vue'
import ProcessMapGraph from './ProcessMapGraph.vue'
import {kindModel} from './bindingApi'
import {mapApi, mapKey, mapPermission} from './mapApi'

const props = defineProps<{ guid: string }>()

const {t} = useI18n()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, mapPermission))
const present = computed(() => props.guid !== '')

const map = useQuery({
  queryKey: computed(() => [...mapKey, 'model', props.guid] as const),
  queryFn: () => mapApi.get(props.guid),
  enabled: computed(() => allowed.value && present.value),
  retry: false,
})

const hosts = computed(() => map.data.value?.nodes ?? [])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-6" data-testid="model-process-panels">
    <section v-if="allowed && present && hosts.length > 0" class="flex min-w-0 flex-col gap-2"
             data-testid="model-workflows">
      <h3 class="text-sm font-semibold">{{ t('processMap.modelTitle') }}</h3>
      <p class="text-base-content/70 text-sm">{{ t('processMap.modelHint') }}</p>
      <ProcessMapGraph :map="map.data.value!"/>
      <ProcessMapTree :map="map.data.value!"/>
    </section>
    <ProcessBindingPanels :kind="kindModel" :guid="guid"/>
  </div>
</template>
