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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { ApiError } from '../api/useApi'
import { directionFor } from '../i18n'
import { useFormat } from '../composables/useFormat'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useToasts } from '../stores/toasts'
import { entityApprovalSource, type ApprovalSource } from '../approval/source'
import {
  buildEntityHistoryRows,
  buildHistoryRows,
  refusalReasons,
  stateOf,
  type ApprovalState,
  type ApprovalKind,
  type ApprovalStatus,
  type ChangeKind,
  type HistoryRow,
} from '../approval/model'
import { useGridExpandLabels } from '../composables/useGridExpandLabels'
import ApprovalChanges from './ApprovalChanges.vue'
import ApprovalDecisionCard from './ApprovalDecisionCard.vue'
import DataGrid from './DataGrid.vue'
import PanelCard from './PanelCard.vue'
import ProblemAlert from './ProblemAlert.vue'
import type { GridActionEvent, GridBadge, GridColumn, GridInputEvent } from './dataGridTypes'

const props = defineProps<{
  endpoint?: string
  approval?: ApprovalKind
  entityId?: number
  source?: ApprovalSource
}>()

const emit = defineEmits<{
  changed: []
  status: [status: ApprovalStatus | undefined]
}>()

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const toasts = useToasts()
const queryClient = useQueryClient()

const direction = computed(() => directionFor(locale.value))
const expandLabels = useGridExpandLabels()

const source = computed<ApprovalSource>(
  () =>
    props.source ??
    entityApprovalSource({
      endpoint: props.endpoint!,
      kind: props.approval!,
      entityId: props.entityId!,
    }),
)

const expandable = computed(() => source.value.changes !== undefined)

const base = computed(() => source.value.key)

const statusKey = computed(() => source.value.statusKey ?? [...base.value, 'status'])

const status = useQuery({
  queryKey: statusKey,
  queryFn: () => source.value.status(),
  retry: false,
})

const loaded = computed(() => status.data.value !== undefined)

const records = useQuery({
  queryKey: computed(() => [...base.value, 'history']),
  queryFn: () => source.value.history(),
  enabled: loaded,
  retry: false,
})

const versions = useQuery({
  queryKey: computed(() => [...base.value, 'versions']),
  queryFn: () => source.value.versions(),
  enabled: loaded,
  retry: false,
})

watch(
  () => status.data.value,
  (value) => emit('status', value),
  { immediate: true },
)

class MissingNote extends Error {}

const checkerNote = ref('')
const returnNote = ref('')
const reasons = ref<string[]>([])

useDirtyGuard(
  computed(
    () => (!expandable.value && checkerNote.value.trim() !== '') || returnNote.value.trim() !== '',
  ),
  () => t('crud.leave'),
)

const hasBaseline = computed(
  () =>
    status.data.value?.effectiveVersion !== null &&
    status.data.value?.effectiveVersion !== undefined,
)

const state = computed<ApprovalState | undefined>(() =>
  status.data.value ? stateOf(status.data.value) : undefined,
)

const stateLabels: Record<ApprovalState, string> = {
  approved: t('approval.state.approved'),
  awaiting: t('approval.state.awaiting'),
  rejected: t('approval.state.rejected'),
  deleted: t('approval.state.deleted'),
  deletionAwaiting: t('approval.state.deletionAwaiting'),
  deletionRejected: t('approval.state.deletionRejected'),
  draft: t('process.statuses.1'),
}

const stateTone: Record<ApprovalState, string> = {
  approved: 'badge-success',
  awaiting: 'badge-warning',
  rejected: 'badge-error',
  deleted: 'badge-neutral',
  deletionAwaiting: 'badge-warning',
  deletionRejected: 'badge-error',
  draft: 'badge-info',
}

const changeLabels: Record<ChangeKind, string> = {
  created: t('approval.change.created'),
  update: t('approval.change.update'),
  deletion: t('approval.change.deletion'),
  restore: t('approval.change.restore'),
  retracted: t('approval.change.retracted'),
  resubmitted: t('approval.change.resubmitted'),
}

const doneLabels = {
  Approve: t('approval.done.Approve'),
  Reject: t('approval.done.Reject'),
  Resubmit: t('approval.done.Resubmit'),
  Retract: t('approval.done.Retract'),
}

const facts = computed(() => {
  const value = status.data.value

  if (!value) return []

  return [
    { id: 'current', label: t('approval.currentVersion'), text: String(value.currentVersion) },
    {
      id: 'running',
      label: t('approval.runningVersion'),
      text:
        value.effectiveVersion === null ? t('approval.notRunning') : String(value.effectiveVersion),
    },
    { id: 'maker', label: t('approval.madeBy'), text: value.makerUser ?? t('approval.unknown') },
    {
      id: 'approvals',
      label: t('approval.approvals'),
      text: t('approval.approvalsOf', {
        recorded: value.approvalsRecorded,
        required: value.approvalsRequired,
      }),
    },
  ]
})

const historyRows = computed<HistoryRow[]>(() => {
  if (!status.data.value || !records.data.value) return []

  const build = source.value.rows ?? (expandable.value ? buildEntityHistoryRows : buildHistoryRows)

  return build(status.data.value, records.data.value, versions.data.value ?? [])
})

const expandableColumns = computed<GridColumn[]>(() => [
  { field: 'version', title: t('approval.col.version'), mono: true, width: 105 },
  {
    field: 'change',
    title: t('approval.col.change'),
    width: 120,
    format: (value) => changeLabels[value as ChangeKind],
  },
  {
    field: 'decision',
    title: t('approval.col.decision'),
    width: 150,
    draw: (row) => decisionBadge(row as HistoryRow),
  },
  { field: 'by', title: t('approval.col.by'), width: 150 },
  {
    field: 'when',
    title: t('approval.col.when'),
    width: 170,
    mono: true,
    format: (value) => (value ? dateTime(String(value)) : ''),
  },
  { field: 'note', title: t('approval.col.checkerNote'), minWidth: 200 },
  { field: 'returnNote', title: t('approval.col.returnNote'), minWidth: 200 },
])

function decisionBadge(row: HistoryRow): Element {
  const badge = document.createElement('span')
  const tone = row.awaiting
    ? 'badge-warning'
    : row.superseded
      ? 'badge-ghost'
      : row.decision === 'Rejected'
        ? 'badge-error'
        : 'badge-neutral'

  badge.className = `badge badge-sm ${tone}`
  badge.textContent = row.awaiting
    ? t('approval.awaitingDecision')
    : row.superseded
      ? t('approval.superseded')
      : row.decision

  return badge
}

const historyColumns = computed<GridColumn[]>(() => [
  { field: 'version', title: t('approval.col.version'), mono: true, width: 105 },
  {
    field: 'change',
    title: t('approval.col.change'),
    width: 120,
    format: (value) => changeLabels[value as ChangeKind],
  },
  {
    field: 'decision',
    title: t('approval.col.decision'),
    width: 130,
    badge: (value): GridBadge =>
      value === ''
        ? { label: t('approval.awaitingDecision'), tone: 'warning' }
        : { label: String(value), tone: value === 'Rejected' ? 'error' : 'neutral' },
  },
  { field: 'by', title: t('approval.col.by'), width: 150 },
  {
    field: 'when',
    title: t('approval.col.when'),
    width: 170,
    mono: true,
    format: (value) => (value ? dateTime(String(value)) : ''),
  },
  {
    field: 'note',
    title: t('approval.col.checkerNote'),
    minWidth: 220,
    input: (row) =>
      (row as HistoryRow).pending
        ? {
            placeholder: t('approval.notePlaceholder'),
            label: t('approval.col.checkerNote'),
            value: checkerNote.value,
          }
        : null,
  },
  {
    field: 'returnNote',
    title: t('approval.col.returnNote'),
    minWidth: 220,
    input: (row) =>
      (row as HistoryRow).currentRejected
        ? {
            placeholder: t('approval.notePlaceholder'),
            label: t('approval.col.returnNote'),
            value: returnNote.value,
            prefix: (row as HistoryRow).returnNote || undefined,
          }
        : null,
  },
  {
    field: '',
    title: t('approval.col.actions'),
    width: 200,
    pinned: true,
    actions: (row) => {
      const history = row as HistoryRow

      if (source.value.actions) return source.value.actions(history)

      if (history.pending) {
        return [
          { id: 'approve', label: t('approval.approve') },
          { id: 'reject', label: t('approval.reject') },
        ]
      }

      if (history.currentRejected) {
        return [
          { id: 'resubmit', label: t('approval.resubmit') },
          ...(hasBaseline.value ? [{ id: 'retract', label: t('approval.retract') }] : []),
        ]
      }

      return []
    },
  },
])

const act = useMutation({
  mutationFn: async (variables: { type: 'Approve' | 'Reject' | 'Resubmit' | 'Retract' }) => {
    const note = (
      variables.type === 'Approve' || variables.type === 'Reject' ? checkerNote : returnNote
    ).value.trim()

    if (variables.type === 'Approve' || variables.type === 'Reject') {
      if (note === '' && source.value.noteRequired?.includes(variables.type)) {
        throw new MissingNote()
      }

      await source.value.decide(variables.type, status.data.value!.currentVersion, note || null)
    } else {
      await source.value.act(variables.type, note || null)
    }

    return variables.type
  },
  onSuccess: async (type) => {
    reasons.value = []
    checkerNote.value = ''
    returnNote.value = ''
    toasts.success(doneLabels[type])
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: base.value }),
      queryClient.invalidateQueries({ queryKey: statusKey.value }),
      queryClient.invalidateQueries({ queryKey: queryKeys.integrityPendingAll() }),
    ])
    emit('changed')
  },
  onError: (error, variables) => {
    if (error instanceof MissingNote) {
      reasons.value = [t('process.reason')]

      return
    }

    if (error instanceof ApiError && error.kind === 'validation') {
      reasons.value = refusalReasons(error.body, t('approval.refused', { action: variables.type }))

      return
    }

    toasts.apiError(error)
  },
})

function onHistoryAction(event: GridActionEvent): void {
  if (source.value.custom?.(event.id, event.row as HistoryRow)) return
  if (act.isPending.value) return

  if (event.id === 'approve') act.mutate({ type: 'Approve' })
  else if (event.id === 'reject') act.mutate({ type: 'Reject' })
  else if (event.id === 'resubmit') act.mutate({ type: 'Resubmit' })
  else if (event.id === 'retract') act.mutate({ type: 'Retract' })
}

function decideOn(action: 'approve' | 'reject' | 'values', note: string): void {
  if (action === 'values' || act.isPending.value) return

  checkerNote.value = note
  act.mutate({ type: action === 'approve' ? 'Approve' : 'Reject' })
}

function returnOn(type: 'Resubmit' | 'Retract'): void {
  if (act.isPending.value) return

  act.mutate({ type })
}

function onHistoryInput(event: GridInputEvent): void {
  if (event.field === 'note') checkerNote.value = event.value
  else returnNote.value = event.value
}
</script>

<template>
  <section
    v-if="loaded && state"
    class="flex flex-col gap-4"
    :aria-label="t('approval.title')"
    data-testid="approval-panel"
  >
    <header class="flex flex-wrap items-center gap-3">
      <h3 class="text-base heading-title">{{ t('approval.title') }}</h3>
      <span class="badge badge-sm font-mono" :class="stateTone[state]" data-testid="approval-state">
        {{ stateLabels[state] }}
      </span>
    </header>

    <dl
      class="grid grid-cols-2 gap-x-6 gap-y-2 text-sm md:grid-cols-4"
      data-testid="approval-facts"
    >
      <div v-for="fact in facts" :key="fact.id" class="flex flex-col">
        <dt class="label">{{ fact.label }}</dt>
        <dd class="font-mono tabular-nums">
          <bdi>{{ fact.text }}</bdi>
        </dd>
      </div>
    </dl>

    <ProblemAlert v-if="reasons.length > 0" :reasons="reasons" data-testid="approval-reasons" />

    <section class="flex flex-col gap-2">
      <h4 class="text-sm heading-title">{{ t('approval.history') }}</h4>
      <p v-if="records.isError.value" class="text-sm" data-testid="approval-history-denied">
        {{ t('approval.historyDenied') }}
      </p>
      <DataGrid
        v-else-if="records.isSuccess.value && expandable"
        key="expandable"
        :columns="expandableColumns"
        :rows="historyRows"
        :direction="direction"
        :empty-text="t('approval.historyEmpty')"
        :label="t('approval.history')"
        :expand-labels="expandLabels"
        row-key="rowId"
      >
        <template #summary="{ row }">
          <div
            v-if="row"
            class="flex min-w-0 flex-col gap-3"
            :data-testid="`approval-detail-${(row as HistoryRow).version}`"
          >
            <ApprovalDecisionCard
              v-if="(row as HistoryRow).pending"
              key="decide"
              prefix="approval"
              :suffix="String((row as HistoryRow).version)"
              :busy="act.isPending.value"
              @decide="decideOn"
            />
            <PanelCard
              v-else-if="(row as HistoryRow).currentRejected"
              key="return"
              compact
              :title="t('approval.returnTitle')"
            >
              <div class="flex min-w-0 flex-col gap-2">
                <p v-if="(row as HistoryRow).returnNote" class="text-sm">
                  {{ (row as HistoryRow).returnNote }}
                </p>
                <input
                  v-model="returnNote"
                  type="text"
                  class="input input-sm w-full"
                  :placeholder="t('approval.notePlaceholder')"
                  :aria-label="t('approval.col.returnNote')"
                  data-testid="approval-return-note"
                />
                <div class="flex flex-wrap items-center gap-2">
                  <button
                    v-if="hasBaseline"
                    key="retract"
                    type="button"
                    class="btn btn-sm btn-error ms-auto"
                    :disabled="act.isPending.value"
                    data-testid="approval-retract"
                    @click="returnOn('Retract')"
                  >
                    {{ t('approval.retract') }}
                  </button>
                  <button
                    type="button"
                    class="btn btn-sm btn-primary"
                    :class="hasBaseline ? '' : 'ms-auto'"
                    :disabled="act.isPending.value"
                    data-testid="approval-resubmit"
                    @click="returnOn('Resubmit')"
                  >
                    {{ t('approval.resubmit') }}
                  </button>
                </div>
              </div>
            </PanelCard>
            <ApprovalChanges
              :kind="status.data.value!.kind"
              :entity-id="status.data.value!.entityId"
              :version="(row as HistoryRow).version"
            />
          </div>
        </template>
      </DataGrid>
      <DataGrid
        v-else-if="records.isSuccess.value"
        key="plain"
        :columns="historyColumns"
        :rows="historyRows"
        :direction="direction"
        :empty-text="t('approval.historyEmpty')"
        :label="t('approval.history')"
        @action="onHistoryAction"
        @input="onHistoryInput"
      />
    </section>
  </section>
</template>
