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
import { History } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent, GridColumn } from '../components/dataGridTypes'
import PanelCard from '../components/PanelCard.vue'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import type { VersionRow } from './askJoobySettingsApi'

const props = defineProps<{
  columns: GridColumn[]
  rows: VersionRow[]
  loading: boolean
  failed: boolean
  failedText: string
  busy: boolean
  testid: string
}>()

const emit = defineEmits<{ revert: [version: number] }>()

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))
const detailed = computed(() => props.rows.some((row) => row.detail !== undefined))

function onAction(event: GridActionEvent): void {
  if (event.id !== 'revert' || props.busy) return

  emit('revert', (event.row as VersionRow).version)
}
</script>

<template>
  <PanelCard :title="t('askJoobySettings.history')" :level="3" compact flush :data-testid="testid">
    <template #icon>
      <History class="size-4" />
    </template>

    <ApiAlert v-if="failed" key="failed" class="m-3 text-sm" :data-testid="`${testid}-failed`">
      {{ failedText }}
    </ApiAlert>
    <div
      v-else-if="loading"
      key="loading"
      class="flex flex-col gap-3 p-3"
      role="status"
      :data-testid="`${testid}-loading`"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-16 w-full"></div>
    </div>
    <div v-else key="content" class="min-w-0">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="10"
        :empty-text="t('askJoobySettings.noHistory')"
        :label="t('askJoobySettings.history')"
        :expand-labels="expandLabels"
        row-key="version"
        :row-test-id="(row) => `${testid}-${(row as VersionRow).version}`"
        @action="onAction"
      >
        <template v-if="detailed" #summary="{ row }">
          <p v-if="row" class="text-sm whitespace-pre-wrap">{{ (row as VersionRow).detail }}</p>
        </template>
      </DataGrid>
    </div>
  </PanelCard>
</template>
