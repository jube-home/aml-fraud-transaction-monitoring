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
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { CheckCheck, Download, Plus, Search } from 'lucide-vue-next'
import { queryKeys } from '../api/queryKeys'
import { ApiError } from '../api/useApi'
import { directionFor } from '../i18n'
import { useFormat } from '../composables/useFormat'
import { usePagerLabels } from '../composables/usePagerLabels'
import { useToasts } from '../stores/toasts'
import { validationReasons } from '../api/problems'
import { valueGridApi } from '../valueGrid/api'
import {
  buildRows,
  draftOf,
  draftProblems,
  expiryColumnWidth,
  layoutOf,
  matches,
  payloadOf,
  valueColumnMinWidth,
  type Draft,
  type Editing,
  type ValueConfig,
  type ValueRow,
  type ValueState,
} from '../valueGrid/model'
import ConfirmDialog from './ConfirmDialog.vue'
import DataGrid from './DataGrid.vue'
import FileUpload from './FileUpload.vue'
import ProblemAlert from './ProblemAlert.vue'
import type { GridActionEvent, GridBadge, GridColumn, GridInputEvent } from './dataGridTypes'

const props = defineProps<{ config: ValueConfig; parentId: number }>()

const emit = defineEmits<{ changed: [] }>()

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const toasts = useToasts()
const queryClient = useQueryClient()

const direction = computed(() => directionFor(locale.value))

const base = computed(() => queryKeys.valueGrid(props.config.endpoint, props.parentId))

const values = useQuery({
  queryKey: computed(() => [...base.value, 'values']),
  queryFn: () => valueGridApi.values(props.config, props.parentId),
  retry: false,
})

const statuses = useQuery({
  queryKey: computed(() => [...base.value, 'statuses']),
  queryFn: () => valueGridApi.statuses(props.config, props.parentId),
  retry: false,
})

const search = ref('')
const editing = ref<Editing>(null)
const gridGeneration = ref(0)
const draft = ref<Draft>({})
const pristine = ref<Draft>({})
const approvalNotes = ref<Record<number, string>>({})
const returnNotes = ref<Record<number, string>>({})
const reasons = ref<string[]>([])
const pendingDelete = ref<ValueRow>()

const unavailable = computed(() => statuses.isError.value)

const discard = useDiscardAsk()
const draftDirty = computed(
  () =>
    editing.value !== null &&
    Object.entries(draft.value).some(
      ([field, value]) => value !== (pristine.value as Record<string, unknown>)[field],
    ),
)
const approvalNoted = computed(() =>
  Object.values(approvalNotes.value).some((note) => note.trim() !== ''),
)
const returnNoted = computed(() =>
  Object.values(returnNotes.value).some((note) => note.trim() !== ''),
)

useDirtyGuard(
  computed(() => draftDirty.value || approvalNoted.value || returnNoted.value),
  () => t('crud.leave'),
)

const rows = computed<ValueRow[]>(() =>
  buildRows(
    values.data.value ?? [],
    statuses.data.value ?? [],
    unavailable.value,
    editing.value,
    props.config.valueFields,
  ).filter((row) => row.isNew || matches(row, props.config.valueFields, search.value)),
)

const hasPending = computed(() =>
  (statuses.data.value ?? []).some((status) => status.canApprove && status.pending),
)

const showCheckerNote = computed(() => layoutOf(statuses.data.value ?? []).checkerNote)
const showReturnNote = computed(() => layoutOf(statuses.data.value ?? []).returnNote)
const actionsWidth = computed(() => layoutOf(statuses.data.value ?? []).actionsWidth)

const stateLabels: Record<ValueState, string> = {
  approved: t('valueGrid.state.approved'),
  awaiting: t('valueGrid.state.awaiting'),
  deletionAwaiting: t('valueGrid.state.deletionAwaiting'),
  rejected: t('valueGrid.state.rejected'),
  deletionRejected: t('valueGrid.state.deletionRejected'),
  unavailable: t('valueGrid.state.unavailable'),
}

const stateTone: Record<ValueState, GridBadge['tone']> = {
  approved: 'success',
  awaiting: 'warning',
  deletionAwaiting: 'warning',
  rejected: 'error',
  deletionRejected: 'error',
  unavailable: 'warning',
}

const pagerLabels = usePagerLabels()

const columns = computed<GridColumn[]>(() => [
  ...props.config.valueFields.map((field): GridColumn => ({
    field: field.field,
    title: field.title,
    minWidth: valueColumnMinWidth(field.type),
    input: (row) =>
      (row as ValueRow).editing
        ? {
            placeholder: field.title,
            label: field.title,
            value: draft.value[field.field] ?? '',
            type: field.type === 'number' ? 'number' : 'text',
          }
        : null,
  })),
  {
    field: 'deleteExpiryDate',
    title: t('valueGrid.col.expiry'),
    width: expiryColumnWidth,
    mono: true,
    format: (value) => (value ? dateTime(String(value)) : ''),
    input: (row) =>
      (row as ValueRow).editing
        ? {
            placeholder: t('valueGrid.col.expiry'),
            label: t('valueGrid.col.expiry'),
            value: draft.value.deleteExpiryDate ?? '',
            type: 'datetime-local',
          }
        : null,
  },
  {
    field: 'state',
    title: t('valueGrid.col.state'),
    width: 210,
    badge: (value): GridBadge => ({
      label: stateLabels[value as ValueState],
      tone: stateTone[value as ValueState],
    }),
  },
  { field: 'progress', title: t('valueGrid.col.approvals'), width: 110, mono: true },
  { field: 'maker', title: t('valueGrid.col.madeBy'), width: 130 },
  ...(showCheckerNote.value
    ? ([
        {
          field: 'note',
          title: t('valueGrid.col.checkerNote'),
          minWidth: 200,
          input: (row) => {
            const value = row as ValueRow

            return value.pending && value.canApprove && !value.editing
              ? {
                  placeholder: t('valueGrid.notePlaceholder'),
                  label: t('valueGrid.col.checkerNote'),
                  value: approvalNotes.value[value.id] ?? '',
                }
              : null
          },
        },
      ] satisfies GridColumn[])
    : []),
  ...(showReturnNote.value
    ? ([
        {
          field: 'returnNote',
          title: t('valueGrid.col.returnNote'),
          minWidth: 200,
          input: (row) => {
            const value = row as ValueRow

            return value.rejected && !value.editing
              ? {
                  placeholder: t('valueGrid.notePlaceholder'),
                  label: t('valueGrid.col.returnNote'),
                  value: returnNotes.value[value.id] ?? '',
                  prefix: value.returnNote || undefined,
                }
              : null
          },
        },
      ] satisfies GridColumn[])
    : []),
  {
    field: '',
    title: t('valueGrid.col.actions'),
    width: actionsWidth.value,
    pinned: true,
    actions: (row) => {
      const value = row as ValueRow

      if (value.editing) {
        return [
          { id: 'save', label: t('valueGrid.save') },
          { id: 'cancel', label: t('valueGrid.cancel') },
        ]
      }

      const busy = editing.value !== null
      const buttons: {
        id: string
        label: string
        tone?: 'primary' | 'success' | 'error'
        disabled?: boolean
      }[] = []

      if (value.pending && value.canApprove) {
        return [
          { id: 'approve', label: t('valueGrid.approve') },
          { id: 'reject', label: t('valueGrid.reject') },
        ]
      }

      if (value.rejected) {
        buttons.push({ id: 'resubmit', label: t('valueGrid.resubmit') })

        if (value.hasBaseline) buttons.push({ id: 'retract', label: t('valueGrid.retract') })
      }

      buttons.push({ id: 'edit', label: t('valueGrid.edit'), disabled: busy })

      if (!value.deleted)
        buttons.push({ id: 'delete', label: t('valueGrid.delete'), disabled: busy })

      return buttons
    },
  },
])

watch(
  () => [props.config.endpoint, props.parentId],
  () => {
    editing.value = null
    search.value = ''
    approvalNotes.value = {}
    returnNotes.value = {}
  },
)

function failure(error: unknown): void {
  if (error instanceof ApiError && error.kind === 'validation') {
    reasons.value = validationReasons(error, t('valueGrid.refused'))

    return
  }

  toasts.apiError(error)
}

async function refresh(): Promise<void> {
  await queryClient.invalidateQueries({ queryKey: base.value })
  emit('changed')
}

const save = useMutation({
  mutationFn: () => {
    const body = payloadOf(
      props.config,
      props.parentId,
      draft.value,
      editing.value && editing.value.id !== 'new' ? editing.value.id : undefined,
    )

    return editing.value && editing.value.id === 'new'
      ? valueGridApi.create(props.config, body)
      : valueGridApi.update(props.config, body)
  },
  onSuccess: async () => {
    reasons.value = []
    editing.value = null
    toasts.success(t('valueGrid.saved'))
    await refresh()
  },
  onError: failure,
})

const remove = useMutation({
  mutationFn: (row: ValueRow) => valueGridApi.remove(props.config, row.id),
  onSuccess: async () => {
    reasons.value = []
    toasts.success(t('valueGrid.deleted'))
    await refresh()
  },
  onError: failure,
})

const decide = useMutation({
  mutationFn: (variables: { row: ValueRow; action: 'Approve' | 'Reject' }) => {
    const status = (statuses.data.value ?? []).find((item) => item.entityId === variables.row.id)!

    return valueGridApi.decide(
      status,
      variables.action,
      approvalNotes.value[variables.row.id]?.trim() || null,
    )
  },
  onSuccess: async (_result, variables) => {
    reasons.value = []
    delete approvalNotes.value[variables.row.id]
    toasts.success(
      variables.action === 'Approve' ? t('valueGrid.approved') : t('valueGrid.rejected'),
    )
    await refresh()
  },
  onError: failure,
})

const act = useMutation({
  mutationFn: (variables: { row: ValueRow; action: 'Resubmit' | 'Retract' }) =>
    valueGridApi.act(
      props.config,
      variables.row.id,
      variables.action,
      returnNotes.value[variables.row.id]?.trim() || null,
    ),
  onSuccess: async (_result, variables) => {
    reasons.value = []
    delete returnNotes.value[variables.row.id]
    toasts.success(
      variables.action === 'Resubmit' ? t('valueGrid.resubmitted') : t('valueGrid.retracted'),
    )
    await refresh()
  },
  onError: failure,
})

async function uploadCsv(file: File): Promise<void> {
  reasons.value = []
  await valueGridApi.uploadCsv(props.config.csv!, props.parentId, file)
  toasts.success(t('valueGrid.csv.uploaded'))
  await refresh()
}

const approveAll = useMutation({
  mutationFn: () => valueGridApi.approveAll(props.config, props.parentId),
  onSuccess: async (result) => {
    reasons.value = result.refusals ?? []
    approvalNotes.value = {}
    await refresh()
  },
  onError: failure,
})

async function approveEverything(): Promise<void> {
  if (approvalNoted.value && !(await discard())) return

  approveAll.mutate()
}

async function cancelEdit(): Promise<void> {
  if (draftDirty.value && !(await discard())) return

  reasons.value = []
  editing.value = null
}

function startEdit(row: ValueRow): void {
  reasons.value = []
  draft.value = draftOf(row, props.config.valueFields)
  pristine.value = draft.value
  editing.value = { id: row.id }
}

function startAdd(): void {
  reasons.value = []
  draft.value = draftOf(
    buildRows([], [], false, { id: 'new' }, props.config.valueFields)[0]!,
    props.config.valueFields,
  )
  pristine.value = draft.value
  editing.value = { id: 'new' }
  gridGeneration.value += 1
}

function commit(): void {
  if (save.isPending.value) return

  const problems = draftProblems(draft.value, props.config.valueFields)

  if (problems.length > 0) {
    reasons.value = problems.map((problem) =>
      t('valueGrid.notNumber', {
        field: props.config.valueFields.find((field) => field.field === problem.field)!.title,
      }),
    )

    return
  }

  reasons.value = []
  save.mutate()
}

function onAction(event: GridActionEvent): void {
  const row = event.row as ValueRow
  const sent =
    (decide.isPending.value && decide.variables.value?.row.id === row.id) ||
    (act.isPending.value && act.variables.value?.row.id === row.id)

  if (event.id === 'edit') startEdit(row)
  else if (event.id === 'delete') pendingDelete.value = row
  else if (event.id === 'save') commit()
  else if (event.id === 'cancel') void cancelEdit()
  else if (event.id === 'approve' && !sent) decide.mutate({ row, action: 'Approve' })
  else if (event.id === 'reject' && !sent) decide.mutate({ row, action: 'Reject' })
  else if (event.id === 'resubmit' && !sent) act.mutate({ row, action: 'Resubmit' })
  else if (event.id === 'retract' && !sent) act.mutate({ row, action: 'Retract' })
}

function onInput(event: GridInputEvent): void {
  const row = event.row as ValueRow

  if (event.field === 'note') approvalNotes.value[row.id] = event.value
  else if (event.field === 'returnNote') returnNotes.value[row.id] = event.value
  else draft.value = { ...draft.value, [event.field]: event.value }
}

function confirmDelete(): void {
  const row = pendingDelete.value

  pendingDelete.value = undefined

  if (row) remove.mutate(row)
}
</script>

<template>
  <section class="flex min-h-0 min-w-0 flex-1 flex-col gap-3" data-testid="value-grid">
    <div v-if="config.csv" key="csv" class="flex flex-wrap items-end gap-3" data-testid="value-csv">
      <FileUpload
        :label="t('valueGrid.csv.file')"
        :extensions="['.csv']"
        :upload="uploadCsv"
        @failed="failure"
      />
      <a
        class="btn btn-sm btn-ghost"
        :href="config.csv.template"
        download
        data-testid="value-csv-template"
      >
        <Download aria-hidden="true" class="size-4" />
        {{ t('valueGrid.csv.template') }}
      </a>
    </div>

    <div class="flex flex-wrap items-center gap-3" data-testid="value-toolbar">
      <label class="input input-sm w-full sm:w-64">
        <Search aria-hidden="true" class="size-4 shrink-0 opacity-70" />
        <input
          v-model="search"
          type="search"
          class="grow"
          :aria-label="t('valueGrid.search')"
          :placeholder="t('valueGrid.search')"
          data-testid="value-search"
        />
      </label>
      <span class="ms-auto" :title="hasPending ? undefined : t('valueGrid.nothingToApprove')">
        <button
          type="button"
          class="btn btn-sm"
          :disabled="!hasPending || approveAll.isPending.value"
          data-testid="value-approve-all"
          @click="approveEverything"
        >
          <CheckCheck aria-hidden="true" class="size-4" />
          {{ t('valueGrid.approveAll') }}
        </button>
      </span>
      <span :title="editing === null ? undefined : t('valueGrid.addBlocked')">
        <button
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="editing !== null"
          data-testid="value-add"
          @click="startAdd"
        >
          <Plus aria-hidden="true" class="size-4" />
          {{ t('crud.new') }}
        </button>
      </span>
    </div>

    <p v-if="unavailable" role="status" class="text-sm" data-testid="value-status-unavailable">
      {{ t('valueGrid.statusUnavailable') }}
    </p>

    <ProblemAlert v-if="reasons.length > 0" :reasons="reasons" data-testid="value-reasons" />

    <p v-if="values.isError.value" role="alert" class="alert alert-error">
      {{ t('valueGrid.loadFailed') }}
    </p>
    <p v-else-if="values.isPending.value" role="status" class="text-sm">
      {{ t('valueGrid.loading') }}
    </p>
    <DataGrid
      v-else
      :key="gridGeneration"
      :columns="columns"
      :rows="rows"
      :direction="direction"
      :page-size="25"
      :pager-labels="pagerLabels"
      :empty-text="t('valueGrid.empty')"
      :label="t('valueGrid.title')"
      @action="onAction"
      @input="onInput"
    />

    <ConfirmDialog
      id="value-delete"
      :open="pendingDelete !== undefined"
      :title="t('valueGrid.confirmTitle')"
      :body="t('valueGrid.confirmBody')"
      :confirm-label="t('valueGrid.delete')"
      :cancel-label="t('valueGrid.cancel')"
      @confirm="confirmDelete"
      @cancel="pendingDelete = undefined"
    />
  </section>
</template>
