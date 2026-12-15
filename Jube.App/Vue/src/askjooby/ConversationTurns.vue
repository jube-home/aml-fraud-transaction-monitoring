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
import { useRouter } from 'vue-router'
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent } from '../components/dataGridTypes'
import GridRowSummary from '../components/GridRowSummary.vue'
import GridSection from '../components/GridSection.vue'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import { directionFor } from '../i18n'
import type { RunRow } from './askJoobyRunMonitorApi'
import { encodeConversationAddress } from './conversationStoryPath'
import { conversationWhen } from './conversationWhen'
import { turnColumns, turnFacts, turnStats, type TurnGridContext } from './turnGrid'

const props = defineProps<{
  conversationId: number
  turns: RunRow[]
  total: number
  matching: number[]
}>()

const emit = defineEmits<{ open: [rootRunId: number] }>()

const { t, locale } = useI18n()
const router = useRouter()
const expandLabels = useGridExpandLabels()

const direction = computed(() => directionFor(locale.value))

const context = computed<TurnGridContext>(() => ({
  t,
  when: (value) => conversationWhen(value, locale.value),
  turnHref: (rootRunId) =>
    router.resolve({
      name: 'adminAskJoobyConversations',
      query: { path: encodeConversationAddress(props.conversationId, rootRunId) },
    }).href,
  processHref: (id) => router.resolve({ name: 'adminProcessInstance', params: { id } }).href,
  open: (rootRunId) => emit('open', rootRunId),
  openProcess: (id) => void router.push({ name: 'adminProcessInstance', params: { id } }),
}))

const columns = computed(() => turnColumns(context.value))
const mark = computed(() => ({ field: 'rootRunId', values: props.matching }))

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', (event.row as RunRow).rootRunId)
}

function rowTestId(row: object): string {
  return `turns-row-${(row as RunRow).rootRunId}`
}
</script>

<template>
  <GridSection
    :title="t('askJoobyConversations.col.turns')"
    :hint="t('askJoobyConversations.runs.hint')"
  >
    <template #actions>
      <span class="badge badge-sm font-mono tabular-nums" data-testid="turns-count">{{
        turns.length
      }}</span>
      <span
        v-if="matching.length > 0"
        key="matching"
        class="badge badge-sm badge-primary badge-outline"
        data-testid="turns-matching"
      >
        {{ t('askJoobyConversations.runs.matching', { count: matching.length }) }}
      </span>
      <span
        v-if="turns.length > 0 && total > turns.length"
        key="latest"
        class="text-xs text-base-content/70"
        data-testid="turns-latest"
      >
        {{ t('askJoobyConversations.runs.latest', { shown: turns.length, count: total }) }}
      </span>
    </template>

    <p
      v-if="turns.length === 0"
      key="empty"
      class="text-sm text-base-content/70"
      data-testid="turns-empty"
    >
      {{ t('askJoobyConversations.runs.empty') }}
    </p>

    <div v-else key="grid" class="max-w-full min-w-0" data-testid="turns-table">
      <DataGrid
        auto-height
        :columns="columns"
        :rows="turns"
        :direction="direction"
        :mark="mark"
        :empty-text="t('askJoobyConversations.runs.empty')"
        :label="t('askJoobyConversations.col.turns')"
        :expand-labels="expandLabels"
        row-key="rootRunId"
        :row-test-id="rowTestId"
        @action="onAction"
      >
        <template #summary="{ row }">
          <GridRowSummary
            v-if="row"
            :stats="turnStats(row as RunRow, context)"
            :facts="turnFacts(row as RunRow, context)"
            :testid="`turns-summary-${(row as RunRow).rootRunId}`"
          />
        </template>
      </DataGrid>
    </div>
  </GridSection>
</template>
