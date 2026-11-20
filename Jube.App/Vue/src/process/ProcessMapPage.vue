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
import {Map as MapIcon} from 'lucide-vue-next'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import ProcessMapTree from './ProcessMapTree.vue'
import ProcessMapGraph from './ProcessMapGraph.vue'
import {mapApi, mapKey, mapPermission} from './mapApi'

const {t} = useI18n()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, mapPermission))

const map = useQuery({
  queryKey: [...mapKey, 'all'],
  queryFn: () => mapApi.get(),
  enabled: allowed,
  retry: false,
})
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4 p-4" data-testid="process-map-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <MapIcon class="size-5" aria-hidden="true"/>
      {{ t('processMap.title') }}
      <FieldHelp :label="t('processMap.title')" :text="t('processMap.hint')"/>
    </h1>

    <p v-if="!allowed" role="alert" class="text-sm" data-testid="process-map-denied">{{ t('processMap.denied') }}</p>

    <template v-else>
      <div v-if="map.isPending.value" class="skeleton h-64 w-full"></div>
      <p v-else-if="map.isError.value" role="alert" class="alert alert-error text-sm">{{ t('processMap.failed') }}</p>
      <p v-else-if="(map.data.value?.nodes ?? []).length === 0" class="text-sm" data-testid="process-map-empty">
        {{ t('processMap.none') }}
      </p>
      <template v-else>
        <ProcessMapGraph :map="map.data.value!"/>
        <ProcessMapTree :map="map.data.value!"/>
      </template>
    </template>
  </section>
</template>
