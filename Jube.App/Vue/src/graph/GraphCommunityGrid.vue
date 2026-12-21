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
import DataGrid from '../components/DataGrid.vue'
import type { GridActionEvent, GridColumn } from '../components/dataGridTypes'
import EmptyState from '../components/EmptyState.vue'
import { useFormat } from '../composables/useFormat'
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import type { GraphCommunity } from './types'
import { communityRiskRatio } from './useGraphFindings'

withDefaults(
  defineProps<{ communities?: GraphCommunity[]; pending?: boolean; failed?: boolean }>(),
  { communities: undefined, pending: false, failed: false },
)

const emit = defineEmits<{ open: [community: GraphCommunity]; retry: [] }>()

const { t, locale } = useI18n()
const { fixed } = useFormat()
const pagerLabels = usePagerLabels()
const direction = computed(() => directionFor(locale.value))

const columns = computed<GridColumn[]>(() => [
  {
    field: 'id',
    title: t('graph.findings.community.id'),
    mono: true,
    align: 'end',
    width: 90,
    type: 'number',
  },
  { field: 'label', title: t('graph.findings.community.label'), mono: true, minWidth: 180 },
  {
    field: 'size',
    title: t('graph.findings.community.size'),
    mono: true,
    align: 'end',
    width: 110,
    type: 'number',
  },
  {
    field: 'density',
    title: t('graph.findings.community.density'),
    mono: true,
    align: 'end',
    width: 110,
    type: 'number',
    format: (value) => (typeof value === 'number' ? fixed(value) : ''),
  },
  {
    field: 'confirmedCount',
    title: t('graph.findings.community.confirmed'),
    mono: true,
    align: 'end',
    width: 120,
    type: 'number',
  },
  {
    field: 'closedCount',
    title: t('graph.findings.community.closed'),
    mono: true,
    align: 'end',
    width: 110,
    type: 'number',
  },
  {
    field: 'tenantRateRatio',
    title: t('graph.findings.community.ratio'),
    width: 190,
    type: 'number',
    badge: (value) =>
      typeof value !== 'number'
        ? { label: t('graph.findings.community.noRatio'), tone: 'neutral' }
        : value >= communityRiskRatio
          ? {
              label: t('graph.findings.community.ratioAtRisk', { ratio: fixed(value, 1) }),
              tone: 'error',
            }
          : {
              label: t('graph.findings.community.ratioValue', { ratio: fixed(value, 1) }),
              tone: 'neutral',
            },
  },
  {
    field: '',
    title: t('crud.actions'),
    width: 110,
    pinned: true,
    actions: () => [{ id: 'open', label: t('graph.findings.open') }],
  },
])

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', event.row as GraphCommunity)
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-3" data-testid="graph-community-grid">
    <div
      v-if="pending && !communities"
      key="loading"
      class="skeleton h-40 w-full"
      role="status"
      :aria-label="t('graph.findings.loading')"
    ></div>
    <div
      v-else-if="failed && !communities"
      key="failed"
      role="alert"
      class="alert alert-error alert-soft text-sm"
      data-testid="graph-communities-failed"
    >
      <span>{{ t('graph.findings.communitiesFailed') }}</span>
      <button type="button" class="btn btn-sm" @click="emit('retry')">
        {{ t('graph.findings.retry') }}
      </button>
    </div>
    <EmptyState
      v-else-if="!communities || communities.length === 0"
      key="empty"
      data-testid="graph-communities-empty"
    >
      {{ t('graph.findings.communitiesEmpty') }}
    </EmptyState>
    <DataGrid
      v-else
      key="grid"
      :columns="columns"
      :rows="communities"
      :direction="direction"
      :page-size="10"
      :pager-labels="pagerLabels"
      :empty-text="t('graph.findings.communitiesEmpty')"
      :label="t('graph.findings.tab.communities')"
      :row-test-id="(row) => `graph-community-${(row as GraphCommunity).id}`"
      row-key="id"
      @action="onAction"
    />
  </section>
</template>
