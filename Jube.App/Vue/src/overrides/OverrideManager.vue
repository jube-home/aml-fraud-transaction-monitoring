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
import { useMutation, useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { directionFor } from '../i18n'
import { useFormat } from '../composables/useFormat'
import { usePagerLabels } from '../composables/usePagerLabels'
import { overrideApi } from './api'
import { approvalBadgeCell, expiryCell, switchCell } from './cells'
import { modelOverrideArea } from './forceApproval'
import { useOverrideApprovals } from './useOverrideApprovals'
import { kindKey } from './state'
import type { OverrideSelection } from './selection'
import { useOverrideActions } from './useOverrideActions'
import type { OverrideKey, OverrideModel, OverrideScope, OverrideValue } from './types'
import DataGrid from '../components/DataGrid.vue'
import GridFilter from '../components/GridFilter.vue'
import type { GridActionEvent, GridColumn, GridExpandEvent } from '../components/dataGridTypes'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import OverrideRuleGrid from './OverrideRuleGrid.vue'
import PageTrail from '../components/PageTrail.vue'
import PanelCard from '../components/PanelCard.vue'
import ProblemAlert from '../components/ProblemAlert.vue'
import { hasPermission, meQueryOptions } from '../auth/me'
import { integrityApi } from '../integrity/api'
import { useToasts } from '../stores/toasts'
import { awaitingOverrides } from './pendingScope'
import { useOverridesAwaiting } from './useOverridesAwaiting'

const props = withDefaults(
  defineProps<{
    overrideKey?: string
    overrideKeyValue?: string
    showSelector?: boolean
    showTrail?: boolean
    canForce?: boolean
    expandedModel?: string
    selection?: OverrideSelection
  }>(),
  { showSelector: true, showTrail: true, canForce: true, expandedModel: '' },
)

const emit = defineEmits<{
  change: [scope: { overrideKey: string; overrideKeyValue: string }]
  updated: []
  expand: [entityAnalysisModelGuid: string]
}>()

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const pagerLabels = usePagerLabels()

const direction = computed(() => directionFor(locale.value))

const key = ref(props.overrideKey ?? '')
const value = ref(props.overrideKeyValue ?? '')
const draftKey = ref(key.value)
const draftValue = ref(value.value)

watch(
  () => [props.overrideKey, props.overrideKeyValue],
  () => {
    key.value = props.overrideKey ?? ''
    value.value = props.overrideKeyValue ?? ''
    draftKey.value = key.value
    draftValue.value = value.value
  },
)

function go(nextKey: string, nextValue: string): void {
  key.value = nextKey
  value.value = nextValue
  draftKey.value = nextKey
  draftValue.value = nextValue
  emit('change', { overrideKey: nextKey, overrideKeyValue: nextValue })
}

const crumbs = computed(() => [
  { id: 'keys', label: t('override.keys'), testid: 'override-crumb-keys' },
  ...(key.value ? [{ id: 'key', label: isolate(key.value), testid: 'override-crumb-key' }] : []),
  ...(value.value
    ? [{ id: 'value', label: isolate(value.value), testid: 'override-crumb-value' }]
    : []),
])

function onCrumb(id: string | number): void {
  go(id === 'keys' ? '' : key.value, '')
}

function fetchSelection(): void {
  go(draftKey.value, draftKey.value ? draftValue.value.trim() : '')
}

const view = computed<'keys' | 'values' | 'models'>(() => {
  if (!key.value) return 'keys'

  return value.value ? 'models' : 'values'
})

watch(view, () => {
  filter.value = ''
})

const scope = computed<OverrideScope>(() => ({
  overrideKey: key.value,
  overrideKeyValue: value.value,
}))

const actions =
  props.selection?.actions ??
  useOverrideActions(
    () => scope.value,
    () => emit('updated'),
  )

const keyNames = useQuery({
  queryKey: queryKeys.overrideKeyNames(),
  queryFn: overrideApi.keyNames,
  enabled: computed(() => props.showSelector),
  retry: false,
})

const keyRows = useQuery({
  queryKey: queryKeys.overrideKeys(),
  queryFn: overrideApi.keys,
  enabled: computed(() => view.value === 'keys'),
  retry: false,
})

const valueRows = useQuery({
  queryKey: computed(() => queryKeys.overrideValues(key.value)),
  queryFn: () => overrideApi.values(key.value),
  enabled: computed(() => view.value === 'values'),
  retry: false,
})

const modelRows = useQuery({
  queryKey: computed(() => queryKeys.overrideModels(scope.value)),
  queryFn: () => overrideApi.models(scope.value),
  enabled: computed(() => view.value === 'models'),
  retry: false,
})

const choices = computed(() => {
  const names = [...new Set((keyNames.data.value ?? []).map((entry) => entry.name))]

  return names.includes(draftKey.value) || !draftKey.value ? names : [draftKey.value, ...names]
})

const openAction = computed(() => [{ id: 'open', label: t('override.open') }])
const when = (cell: unknown) => (cell ? dateTime(new Date(cell as string)) : '')
const kindText = (cell: unknown) =>
  kindKey(cell as number) === 'force' ? t('override.kind.force') : t('override.kind.suppress')
const count = (cell: unknown) => String(cell ?? 0)
const isolate = (cell: unknown) => (cell == null ? '' : `\u2068${String(cell)}\u2069`)

const waitingColumn = computed<GridColumn>(() => ({
  field: 'awaiting',
  title: t('models.waiting.title'),
  width: 190,
  draw: (row) => {
    const waiting = Number((row as { awaiting?: number }).awaiting ?? 0)

    return approvalBadgeCell(
      waiting > 0 ? t('models.awaitingFact', { count: waiting }) : undefined,
      'warning',
      t('models.waiting.title'),
    )
  },
}))

const keyColumns = computed<GridColumn[]>(() => [
  { field: 'overrideKey', title: t('override.col.key'), minWidth: 160, format: isolate },
  ...(mayApprove.value ? [waitingColumn.value] : []),
  {
    field: 'values',
    title: t('override.col.values'),
    align: 'end',
    mono: true,
    width: 100,
    format: count,
  },
  {
    field: 'overrides',
    title: t('override.col.overrides'),
    align: 'end',
    mono: true,
    width: 110,
    format: count,
  },
  {
    field: 'forced',
    title: t('override.col.forced'),
    align: 'end',
    mono: true,
    width: 100,
    format: count,
  },
  {
    field: 'activationRules',
    title: t('override.col.rules'),
    align: 'end',
    mono: true,
    width: 130,
    format: count,
  },
  {
    field: 'allActivationRules',
    title: t('override.col.allRules'),
    align: 'end',
    mono: true,
    width: 110,
    format: count,
  },
  {
    field: 'enabledOnModels',
    title: t('override.col.models'),
    align: 'end',
    mono: true,
    width: 100,
    format: count,
  },
  {
    field: 'lastCreatedDate',
    title: t('override.col.lastCreated'),
    mono: true,
    width: 180,
    format: when,
  },
  {
    field: 'nextExpiryDate',
    title: t('override.col.nextExpiry'),
    mono: true,
    width: 180,
    format: when,
  },
  {
    field: 'open',
    title: '',
    hiddenTitle: t('override.col.actions'),
    width: 90,
    actions: () => openAction.value,
  },
])

const valueColumns = computed<GridColumn[]>(() => [
  { field: 'overrideKeyValue', title: t('override.col.value'), minWidth: 160, format: isolate },
  ...(mayApprove.value ? [waitingColumn.value] : []),
  { field: 'name', title: t('override.col.model'), minWidth: 160, format: isolate },
  { field: 'overrideKind', title: t('override.col.kind'), width: 120, format: kindText },
  { field: 'createdUser', title: t('override.col.createdUser'), width: 160, format: isolate },
  {
    field: 'createdDate',
    title: t('override.col.createdDate'),
    mono: true,
    width: 180,
    format: when,
  },
  {
    field: 'deleteExpiryDate',
    title: t('override.col.expiry'),
    mono: true,
    width: 180,
    format: when,
  },
  {
    field: 'open',
    title: '',
    hiddenTitle: t('override.col.actions'),
    width: 90,
    actions: () => openAction.value,
  },
])

const modelColumns = computed<GridColumn[]>(() => [
  {
    field: 'hasOverride',
    title: t('override.col.override'),
    width: 110,
    draw: (row) =>
      switchCell(
        (row as OverrideModel).hasOverride,
        `${t('override.col.override')}: ${isolate((row as OverrideModel).name)}`,
        (active) => actions.setModel((row as OverrideModel).entityAnalysisModelGuid, active),
        (row as OverrideModel).pendingRemoval,
      ),
  },
  {
    field: 'overrideKind',
    title: t('override.col.kind'),
    width: 130,
    format: kindText,
  },
  ...(props.selection
    ? []
    : [
        {
          field: 'deleteExpiryDate',
          title: t('override.col.expiry'),
          width: 230,
          draw: (row: object) =>
            expiryCell(
              (row as OverrideModel).deleteExpiryDate,
              !(row as OverrideModel).hasOverride || (row as OverrideModel).pendingRemoval,
              `${t('override.col.expiry')}: ${isolate((row as OverrideModel).name)}`,
              actions.reportTooEarly,
              (expiry) =>
                actions.setModelExpiry((row as OverrideModel).entityAnalysisModelGuid, expiry),
            ),
        },
      ]),
  { field: 'name', title: t('override.col.model'), minWidth: 200, format: isolate },
  ...(mayApprove.value ? [waitingColumn.value] : []),
  ...approvals.columns.value,
])

const baseModels = computed(() =>
  (modelRows.data.value ?? []).map((model) => ({
    ...model,
    hasOverride: props.selection
      ? props.selection.hasModel(model.entityAnalysisModelGuid)
      : model.hasOverride,
    overrideKind: props.selection ? 0 : model.overrideKind,
    id: model.entityAnalysisModelGuid,
  })),
)

const approvals = useOverrideApprovals(
  modelOverrideArea,
  baseModels,
  () => props.selection !== undefined,
)

const models = approvals.rows
const awaiting = approvals.awaiting

const toasts = useToasts()
const me = useQuery(meQueryOptions)
const mayApprove = computed(() => !props.selection && hasPermission(me.data.value, 44, 45))
const { rows: pendingRows } = useOverridesAwaiting(() => mayApprove.value)
const waitingInScope = computed(() =>
  view.value === 'keys' ? 0 : awaitingOverrides(pendingRows.value, key.value, value.value),
)
const awaitingKeys = computed(
  () => (row: { overrideKey: string }) => awaitingOverrides(pendingRows.value, row.overrideKey),
)
const modelGridRows = computed(() =>
  models.value.map((row) => ({
    ...row,
    awaiting: awaitingOverrides(
      pendingRows.value,
      key.value,
      value.value,
      row.entityAnalysisModelId,
    ),
  })),
)
const awaitingValues = computed(
  () => (row: { overrideKeyValue: string }) =>
    awaitingOverrides(pendingRows.value, key.value, row.overrideKeyValue),
)
const refusals = ref<string[]>([])

const approveAll = useMutation({
  mutationFn: () => integrityApi.approveOverrides(key.value, value.value || undefined),
  onSuccess: async (result) => {
    refusals.value = result.refusals ?? []

    if (result.approved > 0) toasts.success(t('valueGrid.approved'))

    await approvals.refresh()
  },
  onError: (error) => toasts.apiError(error),
})

const expandLabels = useGridExpandLabels()
const filter = ref('')
const lastOpened = ref(props.expandedModel)

function onExpand(event: GridExpandEvent): void {
  if (event.host) {
    lastOpened.value = String(event.id)
    emit('expand', lastOpened.value)
  } else if (lastOpened.value === String(event.id)) {
    lastOpened.value = ''
    emit('expand', '')
  }
}

function onKeyAction(event: GridActionEvent): void {
  go((event.row as OverrideKey).overrideKey, '')
}

function onValueAction(event: GridActionEvent): void {
  go(key.value, (event.row as OverrideValue).overrideKeyValue)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3 [--grid-port:24rem]" data-testid="override-manager">
    <form
      v-if="showSelector && view !== 'models'"
      key="selector"
      class="flex flex-wrap items-end gap-3"
      @submit.prevent="fetchSelection"
    >
      <label class="flex flex-col gap-1 text-sm">
        <span class="label">{{ t('override.key') }}</span>
        <select v-model="draftKey" class="select select-sm min-w-56" data-testid="override-key">
          <option value="">{{ t('override.allKeys') }}</option>
          <option v-for="name in choices" :key="name" :value="name">{{ name }}</option>
        </select>
      </label>
      <label class="flex flex-col gap-1 text-sm">
        <span class="label">{{ t('override.keyValue') }}</span>
        <input
          v-model="draftValue"
          type="text"
          class="input input-sm min-w-56"
          dir="auto"
          :disabled="!draftKey"
          data-testid="override-value"
        />
      </label>
      <button type="submit" class="btn btn-sm" data-testid="override-fetch">
        {{ t('override.fetch') }}
      </button>
    </form>

    <PageTrail
      v-if="showTrail"
      key="trail"
      :crumbs="crumbs"
      :label="t('override.trail')"
      data-testid="override-trail"
      @select="onCrumb"
    />

    <p
      v-if="actions.updating.value"
      key="updating"
      class="flex items-center gap-2 text-sm"
      role="status"
      data-testid="override-updating"
    >
      <span class="loading loading-spinner loading-xs" aria-hidden="true"></span>
      {{ t('override.updating') }}
    </p>

    <div v-if="waitingInScope > 0" key="approveAll" class="flex flex-wrap items-center gap-3">
      <button
        type="button"
        class="btn btn-sm btn-success"
        :disabled="approveAll.isPending.value"
        data-testid="override-approve-all"
        @click="approveAll.mutate()"
      >
        {{ t('valueGrid.approveAll') }}
      </button>
      <span class="text-sm" data-testid="override-approve-all-count">
        {{ t('override.approval.awaiting', waitingInScope) }}
      </span>
    </div>

    <ProblemAlert
      v-if="refusals.length > 0"
      key="refusals"
      :reasons="refusals"
      data-testid="override-approve-all-refusals"
    />

    <ProblemAlert
      v-if="actions.problems.value && actions.problems.value.length > 0"
      key="problems"
      :reasons="actions.problems.value"
      data-testid="override-problems"
    />

    <PanelCard v-if="view === 'keys'" key="keysView" :title="t('override.keys')" compact>
      <GridFilter v-if="!keyRows.isError.value" v-model="filter" testid="override-filter" />
      <p v-if="keyRows.isError.value" role="alert" class="text-sm text-error">
        {{ t('override.failed') }}
      </p>
      <DataGrid
        v-else
        :columns="keyColumns"
        :rows="
          (keyRows.data.value ?? []).map((row) => ({
            ...row,
            id: row.overrideKey,
            awaiting: awaitingKeys(row),
          }))
        "
        :direction="direction"
        filter-field="overrideKey"
        :filter-text="filter"
        :empty-text="t('override.noKeys')"
        :label="t('override.keys')"
        :page-size="20"
        :pager-labels="pagerLabels"
        @action="onKeyAction"
      />
    </PanelCard>

    <PanelCard v-else-if="view === 'values'" key="valuesView" :title="isolate(key)" compact>
      <GridFilter v-if="!valueRows.isError.value" v-model="filter" testid="override-filter" />
      <p v-if="valueRows.isError.value" role="alert" class="text-sm text-error">
        {{ t('override.failed') }}
      </p>
      <DataGrid
        v-else
        :columns="valueColumns"
        :rows="
          (valueRows.data.value ?? []).map((row) => ({
            ...row,
            id: `${row.overrideKeyValue}|${row.entityAnalysisModelGuid}`,
            awaiting: awaitingValues(row),
          }))
        "
        :direction="direction"
        filter-field="overrideKeyValue"
        :filter-text="filter"
        :empty-text="t('override.noValues')"
        :label="t('override.values')"
        :page-size="20"
        :pager-labels="pagerLabels"
        @action="onValueAction"
      />
    </PanelCard>

    <PanelCard v-else key="modelsView" :title="t('override.models')" compact>
      <template #actions>
        <span
          class="badge badge-soft h-auto min-w-0 font-mono wrap-break-word"
          data-testid="override-context-key"
          >{{ isolate(key) }}</span
        >
        <span
          class="badge badge-soft h-auto min-w-0 font-mono wrap-break-word"
          data-testid="override-context-value"
          >{{ isolate(value) }}</span
        >
      </template>
      <p v-if="modelRows.isError.value" role="alert" class="text-sm text-error">
        {{ t('override.failed') }}
      </p>
      <template v-else>
        <p v-if="awaiting > 0" key="awaiting" class="mb-2 text-sm" data-testid="override-awaiting">
          {{ t('override.approval.awaiting', awaiting) }}
        </p>
        <ProblemAlert
          v-if="approvals.reasons.value.length > 0"
          key="refused"
          :reasons="approvals.reasons.value"
        />
        <DataGrid
          :columns="modelColumns"
          :rows="modelGridRows"
          :direction="direction"
          :empty-text="t('override.noModels')"
          :label="t('override.models')"
          :expanded-keys="expandedModel ? [expandedModel] : []"
          :expand-labels="expandLabels"
          @expand="onExpand"
          @action="approvals.onAction"
          @input="approvals.onInput"
        >
          <template #summary="{ id }">
            <OverrideRuleGrid
              :scope="scope"
              :entity-analysis-model-guid="String(id)"
              :actions="actions"
              :can-force="canForce"
              :selection="selection"
            />
          </template>
        </DataGrid>
      </template>
    </PanelCard>
  </div>
</template>
