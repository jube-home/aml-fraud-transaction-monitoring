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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ListTree, Network } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import ApiAlert from '../components/ApiAlert.vue'
import EmptyState from '../components/EmptyState.vue'
import LoadingBlock from '../components/LoadingBlock.vue'
import PanelCard from '../components/PanelCard.vue'
import ProcessMapGraph from './ProcessMapGraph.vue'
import ProcessMapHosts from './ProcessMapHosts.vue'
import { mapApi, mapKey, mapPermission, mapRowsOf, type ProcessMapLink } from './mapApi'

defineProps<{ link?: (processKey: string) => ProcessMapLink | null }>()

const { t } = useI18n()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, mapPermission))
const coverage = ref(false)

const map = useQuery({
  queryKey: [...mapKey, 'all'],
  queryFn: () => mapApi.get(),
  enabled: allowed,
  retry: false,
})

const rows = computed(() => (map.data.value ? mapRowsOf(map.data.value, coverage.value) : []))
const attachedCount = computed(() => map.data.value?.hosts.length ?? 0)
const views = [
  { coverage: false, label: 'processMap.showAttached', testid: 'process-map-show-attached' },
  { coverage: true, label: 'processMap.showAll', testid: 'process-map-show-all' },
] as const
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="process-map-page">
    <h1 class="sr-only">{{ t('processMap.title') }}</h1>

    <LoadingBlock v-if="me.isPending.value" key="checking" :blocks="['h-64']" />

    <ApiAlert v-else-if="!allowed" key="denied" kind="denied" data-testid="process-map-denied">
      {{ t('processMap.denied') }}
    </ApiAlert>

    <LoadingBlock v-else-if="map.isPending.value" key="loading" :blocks="['h-64', 'h-48']" />

    <ApiAlert v-else-if="map.isError.value" key="failed">
      {{ t('processMap.failed') }}
    </ApiAlert>

    <PanelCard
      v-else-if="(map.data.value?.nodes ?? []).length === 0"
      key="empty"
      :title="t('processMap.diagram')"
      :level="2"
      compact
    >
      <template #icon>
        <Network class="size-4" />
      </template>
      <EmptyState data-testid="process-map-empty">{{ t('processMap.none') }}</EmptyState>
    </PanelCard>

    <template v-else>
      <PanelCard :title="t('processMap.diagram')" :hint="t('processMap.hint')" :level="2" compact>
        <template #icon>
          <Network class="size-4" />
        </template>
        <ProcessMapGraph :path="mapApi.svgPath()" />
      </PanelCard>
      <PanelCard :title="t('processMap.hostsTitle')" :level="2" compact>
        <template #icon>
          <ListTree class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-primary badge-sm font-mono tabular-nums"
            data-testid="process-map-count"
            >{{ attachedCount }}</span
          >
          <div class="join" role="group" :aria-label="t('processMap.show')">
            <button
              v-for="view in views"
              :key="view.testid"
              type="button"
              class="btn btn-sm join-item"
              :class="{ 'btn-active btn-primary': coverage === view.coverage }"
              :aria-pressed="coverage === view.coverage"
              :data-testid="view.testid"
              @click="coverage = view.coverage"
            >
              {{ t(view.label) }}
            </button>
          </div>
        </template>
        <ProcessMapHosts :rows="rows" :link="link" />
      </PanelCard>
    </template>
  </section>
</template>
