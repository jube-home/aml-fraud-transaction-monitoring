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
import { usePagerLabels } from '../composables/usePagerLabels'
import { directionFor } from '../i18n'
import { hubOverrides } from './state'
import type { GraphNode } from './types'

const props = withDefaults(
  defineProps<{ hubs?: GraphNode[]; pending?: boolean; failed?: boolean; canResolve?: boolean }>(),
  { hubs: undefined, pending: false, failed: false, canResolve: false },
)

const emit = defineEmits<{ open: [hub: GraphNode]; policy: [hub: GraphNode]; retry: [] }>()

const { t, locale } = useI18n()
const pagerLabels = usePagerLabels()
const direction = computed(() => directionFor(locale.value))

function policyName(value: unknown): string {
  if (value === hubOverrides.never) return t('graph.findings.hub.never')
  if (value === hubOverrides.always) return t('graph.findings.hub.always')

  return t('graph.findings.hub.automatic')
}

const columns = computed<GridColumn[]>(() => [
  { field: 'key', title: t('graph.findings.hub.key'), mono: true, width: 180 },
  { field: 'value', title: t('graph.findings.hub.value'), mono: true, minWidth: 220 },
  {
    field: 'degree',
    title: t('graph.findings.hub.degree'),
    mono: true,
    align: 'end',
    width: 130,
    type: 'number',
  },
  {
    field: 'hubOverrideId',
    title: t('graph.findings.hub.policy'),
    width: 160,
    badge: (value) => ({ label: policyName(value), tone: 'neutral' }),
  },
  {
    field: '',
    title: t('crud.actions'),
    width: props.canResolve ? 210 : 110,
    pinned: true,
    actions: () => [
      { id: 'open', label: t('graph.findings.open') },
      ...(props.canResolve ? [{ id: 'policy', label: t('graph.findings.hub.setPolicy') }] : []),
    ],
  },
])

function onAction(event: GridActionEvent): void {
  if (event.id === 'open') emit('open', event.row as GraphNode)
  if (event.id === 'policy') emit('policy', event.row as GraphNode)
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-3" data-testid="graph-hub-grid">
    <div
      v-if="pending && !hubs"
      key="loading"
      class="skeleton h-40 w-full"
      role="status"
      :aria-label="t('graph.findings.loading')"
    ></div>
    <div
      v-else-if="failed && !hubs"
      key="failed"
      role="alert"
      class="alert alert-error alert-soft text-sm"
      data-testid="graph-hubs-failed"
    >
      <span>{{ t('graph.findings.hubsFailed') }}</span>
      <button type="button" class="btn btn-sm" @click="emit('retry')">
        {{ t('graph.findings.retry') }}
      </button>
    </div>
    <EmptyState v-else-if="!hubs || hubs.length === 0" key="empty" data-testid="graph-hubs-empty">
      {{ t('graph.findings.hubsEmpty') }}
    </EmptyState>
    <DataGrid
      v-else
      key="grid"
      :columns="columns"
      :rows="hubs"
      :direction="direction"
      :page-size="10"
      :pager-labels="pagerLabels"
      :empty-text="t('graph.findings.hubsEmpty')"
      :label="t('graph.findings.tab.hubs')"
      :row-test-id="(row) => `graph-hub-${(row as GraphNode).id}`"
      row-key="id"
      @action="onAction"
    />
  </section>
</template>
