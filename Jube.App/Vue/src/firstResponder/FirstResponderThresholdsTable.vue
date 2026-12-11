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
import { Search, SlidersHorizontal } from 'lucide-vue-next'
import ApiAlert from '../components/ApiAlert.vue'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import FieldHelp from '../components/FieldHelp.vue'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { directionFor } from '../i18n'
import { viewStateFor } from '../story/viewState'
import { familyLabelKey, unitText } from './firstResponderApi'
import {
  firstResponderThresholdsApi,
  groupByFamily,
  matchesFilter,
  thresholdsKey,
  type FirstResponderThreshold,
} from './firstResponderThresholdsApi'
import { thresholdColumns } from './firstResponderThresholdsGrid'

const emit = defineEmits<{ open: [key: string] }>()

const { t, locale } = useI18n()
const format = useFormat()

const loaded = useQuery({
  queryKey: thresholdsKey(),
  queryFn: () => firstResponderThresholdsApi.list(),
  retry: false,
})

const kept = viewStateFor('list:firstResponderThresholds')
const filterText = ref(kept.search)

watch(filterText, (text) => {
  kept.search = text
})

const direction = computed(() => directionFor(locale.value))
const columns = computed(() => thresholdColumns({ t }))

function measure(value: number | null, unit: string): string {
  return value === null ? '–' : `${format.evidenceNumber(value)} ${unitText(unit, t)}`
}

const rows = computed(() =>
  groupByFamily(loaded.data.value?.thresholds ?? []).flatMap((group) => {
    const family = t(familyLabelKey(group.familyId))

    return group.items
      .filter((threshold) => matchesFilter(threshold, filterText.value, family))
      .map((threshold) => ({
        ...threshold,
        family,
        defaultText: measure(threshold.default, threshold.unit),
        effectiveText: measure(threshold.effectiveValue, threshold.unit),
      }))
  }),
)

function onAction(event: GridActionEvent): void {
  if (event.id === 'edit') emit('open', (event.row as FirstResponderThreshold).key)
}
</script>

<template>
  <PanelCard :level="2" flush data-testid="thresholds-card">
    <template #icon>
      <SlidersHorizontal class="size-4" />
    </template>
    <template #actions>
      <FieldHelp
        :label="t('firstResponder.thresholds.title')"
        :text="`${t('firstResponder.thresholds.hint')}\n${t('firstResponder.thresholds.takesEffect')}`"
      />
      <span
        class="badge badge-sm badge-primary font-mono tabular-nums"
        data-testid="thresholds-count"
        >{{ rows.length }}</span
      >
      <label class="input input-sm ms-auto w-64 max-w-full">
        <Search aria-hidden="true" class="size-4 shrink-0 opacity-70" />
        <input
          v-model="filterText"
          type="search"
          class="grow"
          :aria-label="t('firstResponder.thresholds.filter')"
          :placeholder="t('firstResponder.thresholds.filter')"
          data-testid="thresholds-filter"
        />
      </label>
    </template>

    <ApiAlert
      v-if="loaded.isError.value"
      key="failed"
      class="m-3 text-sm"
      data-testid="thresholds-failed"
    >
      {{ t('firstResponder.thresholds.failed') }}
    </ApiAlert>
    <div
      v-else-if="loaded.isPending.value"
      key="pending"
      class="flex flex-col gap-3 p-3"
      role="status"
      data-testid="thresholds-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-24 w-full"></div>
    </div>
    <div v-else key="content" class="min-w-0" data-testid="thresholds-table">
      <DataGrid
        :columns="columns"
        :rows="rows"
        :direction="direction"
        group-by="family"
        :empty-text="t('firstResponder.thresholds.noMatch')"
        :label="t('firstResponder.thresholds.title')"
        row-key="key"
        :row-test-id="(row) => `thresholds-row-${(row as FirstResponderThreshold).key}`"
        @action="onAction"
      />
    </div>
  </PanelCard>
</template>
