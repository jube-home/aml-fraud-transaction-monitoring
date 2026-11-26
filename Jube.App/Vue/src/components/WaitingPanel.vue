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
import { ChevronDown, ChevronUp } from 'lucide-vue-next'
import { useFormat } from '../composables/useFormat'
import { usePagerLabels } from '../composables/usePagerLabels'
import DataGrid from './DataGrid.vue'
import type { GridActionEvent } from './dataGridTypes'
import PanelCard from './PanelCard.vue'
import RefreshButton from './RefreshButton.vue'
import { waitingColumns, type WaitingItem, type WaitingMode } from './waitingGrid'

const props = defineProps<{
  title: string
  mode: WaitingMode
  rows: WaitingItem[]
  countTestid: string
  gridTestid: string
  toggleTestid: string
  refreshTestid?: string
  refreshing?: boolean
}>()

const emit = defineEmits<{
  open: [item: WaitingItem]
  refresh: []
}>()

const { t } = useI18n()
const { number } = useFormat()
const pagerLabels = usePagerLabels()
const expanded = ref(true)

const context = computed(() => ({
  t,
  number,
  nowMs: props.rows.length >= 0 ? Date.now() : 0,
}))

const columns = computed(() =>
  waitingColumns(props.mode, context.value, (item) => emit('open', item)),
)

function act(event: GridActionEvent): void {
  emit('open', event.row as WaitingItem)
}
</script>

<template>
  <PanelCard :title="title" compact>
    <template #actions>
      <span
        class="badge badge-primary badge-sm"
        :data-testid="countTestid"
        :aria-label="t('cases.needsAction.count', { count: rows.length })"
        >{{ rows.length }}</span
      >
      <div class="ms-auto flex items-center gap-1">
        <RefreshButton
          v-if="refreshTestid"
          :busy="refreshing === true"
          :testid="refreshTestid"
          @refresh="$emit('refresh')"
        />
        <button
          type="button"
          class="btn btn-ghost btn-xs"
          :data-testid="toggleTestid"
          :aria-expanded="expanded"
          :aria-controls="gridTestid"
          :aria-label="expanded ? t('cases.needsAction.collapse') : t('cases.needsAction.expand')"
          @click="expanded = !expanded"
        >
          <ChevronUp v-if="expanded" class="size-4" aria-hidden="true" />
          <ChevronDown v-else class="size-4" aria-hidden="true" />
        </button>
      </div>
    </template>
    <div v-if="expanded" :id="gridTestid" :data-testid="gridTestid" class="flex flex-col gap-2">
      <slot />
      <DataGrid
        auto-height
        :columns="columns"
        :rows="rows"
        :empty-text="t('cases.needsAction.empty')"
        :label="title"
        :page-size="10"
        :page-sizes="[10, 25, 50]"
        :pager-labels="pagerLabels"
        row-key="rowId"
        @action="act"
      />
    </div>
  </PanelCard>
</template>
