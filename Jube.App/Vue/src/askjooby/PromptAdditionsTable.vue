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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { MessageSquarePlus, Plus, Search } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { formatWhen } from './askJoobySettingsApi'
import { additionColumns, additionRow, type AdditionRow } from './promptAdditionsGrid'
import { promptAdditionsApi, promptAdditionsKey } from './promptAdditionsApi'
import { viewStateFor } from '../story/viewState'

const emit = defineEmits<{ create: []; open: [guid: string] }>()

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const pagerLabels = usePagerLabels()

const loaded = useQuery({
  queryKey: promptAdditionsKey(),
  queryFn: () => promptAdditionsApi.list(),
  retry: false,
})

const kept = viewStateFor('list:promptAdditions')
const filterText = ref(kept.search)

watch(filterText, (text) => {
  kept.search = text
})

const canWrite = computed(() => loaded.data.value?.canWrite === true)
const direction = computed(() => directionFor(locale.value))
const columns = computed(() => additionColumns({ t, canWrite: canWrite.value }))

const rows = computed(() =>
  (loaded.data.value?.additions ?? []).map((addition) =>
    additionRow(t, (value) => formatWhen(value, dateTime), addition),
  ),
)

function onAction(event: GridActionEvent): void {
  if (event.id === 'edit') emit('open', (event.row as AdditionRow).guid)
}
</script>

<template>
  <PanelCard :level="2" flush data-testid="prompt-additions-list">
    <template #icon>
      <MessageSquarePlus class="size-4" />
    </template>
    <template #actions>
      <FieldHelp :label="t('promptAdditions.title')" :text="t('promptAdditions.note')" />
      <span
        class="badge badge-sm badge-primary font-mono tabular-nums"
        data-testid="prompt-additions-count"
        >{{ rows.length }}</span
      >
      <label class="input input-sm ms-auto w-64 max-w-full">
        <Search aria-hidden="true" class="size-4 shrink-0 opacity-70" />
        <input
          v-model="filterText"
          type="search"
          class="grow"
          :aria-label="t('crud.searchPlaceholder')"
          :placeholder="t('crud.searchPlaceholder')"
          data-testid="prompt-additions-filter"
        />
      </label>
      <button
        v-if="canWrite"
        key="new"
        type="button"
        class="btn btn-sm btn-primary"
        data-testid="prompt-additions-new"
        @click="emit('create')"
      >
        <Plus class="size-4" aria-hidden="true" />
        {{ t('crud.new') }}
      </button>
    </template>

    <ApiAlert
      v-if="loaded.isError.value"
      key="failed"
      class="m-3 text-sm"
      data-testid="prompt-additions-failed"
    >
      {{ t('promptAdditions.failed') }}
    </ApiAlert>
    <div
      v-else-if="loaded.isPending.value"
      key="pending"
      class="flex flex-col gap-3 p-3"
      role="status"
      data-testid="prompt-additions-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <div v-else key="content" class="min-w-0" data-testid="prompt-additions-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :pager-labels="pagerLabels"
        :page-size="25"
        filter-field="body"
        :filter-text="filterText"
        :empty-text="t('promptAdditions.empty')"
        :label="t('promptAdditions.title')"
        row-key="guid"
        :row-test-id="(row) => `prompt-additions-row-${(row as AdditionRow).guid}`"
        @action="onAction"
      />
    </div>
  </PanelCard>
</template>
