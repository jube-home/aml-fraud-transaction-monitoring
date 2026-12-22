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
import { queryKeys } from '../api/queryKeys'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import EmptyState from '../components/EmptyState.vue'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { History } from 'lucide-vue-next'
import { useFormat } from '../composables/useFormat'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { importsRefetchInterval, sanctionsApi } from './api'
import { importColumns } from './sanctionImportGrid'

const props = defineProps<{ sourceId: number }>()

const { t, locale } = useI18n()
const format = useFormat()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const imports = useQuery({
  queryKey: computed(() => queryKeys.sanctionImports(props.sourceId)),
  queryFn: () => sanctionsApi.imports(props.sourceId),
  refetchInterval: (query) => importsRefetchInterval(query.state.data),
  retry: false,
})

const rows = computed(() => imports.data.value ?? [])

const columns = computed(() =>
  importColumns({
    t,
    dateTime: (value) => format.dateTime(value),
    number: (value) => format.number(value),
  }),
)
</script>

<template>
  <PanelCard :title="t('sanctionsLoader.recent.title')" :level="2" :flush="rows.length > 0">
    <template #icon>
      <History class="size-4" />
    </template>
    <template #actions>
      <FieldHelp
        :label="t('sanctionsLoader.recent.title')"
        :text="t('sanctionsLoader.recent.hint')"
      />
      <span
        class="badge badge-primary badge-sm font-mono tabular-nums"
        data-testid="sanctions-imports-count"
        >{{ rows.length }}</span
      >
    </template>

    <ApiAlert v-if="imports.isError.value" key="failed" data-testid="sanctions-imports-failed">
      {{ t('sanctionsLoader.recent.failed') }}
    </ApiAlert>
    <div
      v-else-if="imports.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <EmptyState v-else-if="rows.length === 0" key="empty" data-testid="sanctions-imports-empty">
      {{ t('sanctionsLoader.recent.none') }}
    </EmptyState>
    <div v-else key="table" class="min-w-0" data-testid="sanctions-imports">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        :empty-text="t('sanctionsLoader.recent.none')"
        :label="t('sanctionsLoader.recent.title')"
        :expand-labels="expandLabels"
        row-key="guid"
      />
    </div>
  </PanelCard>
</template>
