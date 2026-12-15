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
import { useQuery } from '@tanstack/vue-query'
import { ChartBarBig, HardDrive } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat, intlTag } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { formatBytes } from '../preservation/state'
import { archiveKeysApi, archiveKeyStatisticsKey } from './archiveKeysApi'
import { estimateColumns, storageColumns } from './archiveKeysGrid'

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const statistics = useQuery({
  queryKey: archiveKeyStatisticsKey(),
  queryFn: () => archiveKeysApi.statistics(),
  retry: false,
  staleTime: 30_000,
})

const context = computed(() => ({
  t,
  dateTime: (value: string) => format.dateTime(value),
  number: (value: number) => format.number(value),
  percent: (value: number) => `${format.fixed(value * 100, 2)} %`,
  bytes: (value: number) => formatBytes(value, intlTag(locale.value)),
}))

const storage = computed(() => storageColumns(context.value))

const estimates = computed(() => estimateColumns(context.value))
const keyEstimates = computed(() => statistics.data.value?.keyEstimates ?? [])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4 [--grid-port:24rem]">
    <PanelCard
      :title="t('archiveKeys.storage.title')"
      :level="2"
      :hint="t('archiveKeys.storage.hint')"
      flush
    >
      <template #icon>
        <HardDrive class="size-4" />
      </template>

      <ApiAlert
        v-if="statistics.isError.value"
        key="failed"
        class="m-3 text-sm"
        data-testid="archive-keys-storage-failed"
      >
        {{ t('archiveKeys.status.failed') }}
      </ApiAlert>

      <div
        v-else-if="statistics.isPending.value"
        key="loading"
        class="flex flex-col gap-3 p-3"
        role="status"
      >
        <span class="sr-only">{{ t('crud.loading') }}</span>
        <div class="skeleton h-24 w-full"></div>
      </div>

      <div
        v-else-if="statistics.data.value"
        key="loaded"
        class="max-w-full min-w-0"
        data-testid="archive-keys-storage-table"
      >
        <DataGrid
          :columns="storage"
          :rows="statistics.data.value.indexes"
          :direction="direction"
          :pager-labels="pagerLabels"
          :page-size="25"
          :empty-text="t('archiveKeys.storage.none')"
          :label="t('archiveKeys.storage.title')"
          :expand-labels="expandLabels"
          row-key="indexName"
        />
      </div>
    </PanelCard>

    <PanelCard
      v-if="statistics.data.value"
      key="common"
      :title="t('archiveKeys.storage.estimates')"
      :level="2"
      :hint="t('archiveKeys.storage.estimatesHint')"
      :flush="keyEstimates.length > 0"
    >
      <template #icon>
        <ChartBarBig class="size-4" />
      </template>

      <EmptyState
        v-if="keyEstimates.length === 0"
        key="none"
        data-testid="archive-keys-estimates-empty"
      >
        {{ t('archiveKeys.storage.noEstimates') }}
      </EmptyState>
      <div v-else key="estimates" class="max-w-full min-w-0" data-testid="archive-keys-estimates">
        <DataGrid
          :columns="estimates"
          :rows="keyEstimates"
          :direction="direction"
          :pager-labels="pagerLabels"
          :page-size="10"
          :empty-text="t('archiveKeys.storage.noEstimates')"
          :label="t('archiveKeys.storage.estimates')"
          :expand-labels="expandLabels"
          row-key="key"
        />
      </div>
    </PanelCard>
  </div>
</template>
