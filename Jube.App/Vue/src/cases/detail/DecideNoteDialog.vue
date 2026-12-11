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
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { NotebookPen } from 'lucide-vue-next'
import { describeApiError } from '../../api/problems'
import TabStrip from '../../components/TabStrip.vue'
import { useToasts } from '../../stores/toasts'
import { attachFiles, type FailedFile } from './attachFiles'
import CaseFilesCard from './CaseFilesCard.vue'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import DecideNoteFindings from './DecideNoteFindings.vue'
import {
  decisionAllKey,
  decisionKey,
  decisionPending,
  noteGateRefusal,
  sentNotice,
} from './decisionApi'
import FailedFilesCard from './FailedFilesCard.vue'
import { splitFieldErrors } from './fieldErrors'
import { operationsApi, type Choice } from './operationsApi'
import type { CaseDetail } from './types'
import { queryKeys } from '../../api/queryKeys'

const props = withDefaults(
  defineProps<{
    open: boolean
    detail: CaseDetail
    actions: Choice[]
    priorities: Choice[]
    tab?: 'note' | 'findings'
    userName?: string
  }>(),
  { tab: 'note', userName: '' },
)

const emit = defineEmits<{ close: []; tab: [key: 'note' | 'findings'] }>()

const findingProblem = ref('')

const tabs = computed(() => [
  { key: 'note', label: t('caseDetail.decide.noteTabNew') },
  { key: 'findings', label: t('caseDetail.decide.findings.title') },
])

function choose(key: string): void {
  findingProblem.value = ''
  emit('tab', key === 'findings' ? 'findings' : 'note')
}

interface AttachState {
  noteId: number
  total: number
  failed: FailedFile[]
}

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const actionId = ref('')
const priorityId = ref('')
const note = ref('')
const files = ref<File[]>([])
const fieldProblems = ref<Record<string, string>>({})
const problem = ref('')
const partial = ref<AttachState | null>(null)

watch(
  () => props.open,
  (open) => {
    if (open) {
      actionId.value = ''
      priorityId.value = String(props.priorities[0]?.id ?? '')
      note.value = ''
      files.value = []
      fieldProblems.value = {}
      problem.value = ''
      partial.value = null
      findingProblem.value = ''
    }
  },
)

watch(
  () => props.priorities,
  (choices) => {
    if (props.open && priorityId.value === '') priorityId.value = String(choices[0]?.id ?? '')
  },
)

function attach(noteId: number, chosen: File[]): Promise<FailedFile[]> {
  return attachFiles(
    {
      caseKey: props.detail.caseKey ?? '',
      caseKeyValue: props.detail.caseKeyValue ?? '',
      caseId: props.detail.id,
      caseNoteId: noteId,
    },
    chosen,
    t('caseDetail.decide.attachFailed'),
  )
}

function refresh(): void {
  void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
}

const save = useMutation({
  mutationFn: async () => {
    const chosen = [...files.value]

    const saved = await operationsApi.addNote({
      note: note.value.trim(),
      actionId: Number(actionId.value),
      priorityId: Number(priorityId.value),
      caseKey: props.detail.caseKey ?? '',
      caseKeyValue: props.detail.caseKeyValue ?? '',
      caseId: props.detail.id,
    })

    if (decisionPending(saved)) {
      return { pending: true, noteId: 0, total: chosen.length, failed: [], sent: saved }
    }

    const noteId = (saved as { id: number }).id

    return {
      pending: false,
      noteId,
      total: chosen.length,
      failed: await attach(noteId, chosen),
      sent: saved,
    }
  },
  onMutate: () => {
    fieldProblems.value = {}
    problem.value = ''
  },
  onSuccess: ({ pending, noteId, total, failed, sent }) => {
    refresh()

    if (pending) {
      toasts.info(sentNotice(sent, t))
      void client.invalidateQueries({ queryKey: decisionKey(props.detail.id) })
      void client.invalidateQueries({ queryKey: decisionAllKey(props.detail.id) })

      if (total > 0) toasts.error(t('caseDetail.decision.filesNotCarried', { n: total }))
    } else if (failed.length > 0) {
      partial.value = { noteId, total, failed }

      return
    } else {
      toasts.success(t('caseDetail.decide.noteAdded'))
    }

    emit('close')
  },
  onError: (error) => {
    if (noteGateRefusal(error, toasts, t)) return

    const split = splitFieldErrors(error, ['note', 'actionId', 'priorityId'])

    fieldProblems.value = split.fields

    if (Object.keys(split.fields).length > 0) problem.value = split.rest.join(' ')
    else
      problem.value =
        describeApiError(error, {
          failed: t('caseDetail.decide.noteFailed'),
          refused: t('caseDetail.decide.noteFailed'),
        })[0] ?? ''
  },
})

const retry = useMutation({
  mutationFn: async (state: AttachState) => ({
    ...state,
    failed: await attach(
      state.noteId,
      state.failed.map((entry) => entry.file),
    ),
  }),
  onSuccess: (state) => {
    refresh()

    if (state.failed.length > 0) {
      partial.value = state

      return
    }

    toasts.success(t('caseDetail.decide.noteAdded'))
    emit('close')
  },
})

const missing = computed(() =>
  [
    actionId.value === '' ? t('caseDetail.decide.action') : '',
    priorityId.value === '' ? t('caseDetail.decide.priority') : '',
    note.value.trim() === '' ? t('caseDetail.decide.note') : '',
  ].filter((name) => name !== ''),
)

const canSave = computed(() => missing.value.length === 0 && !save.isPending.value)

const reason = computed(() =>
  missing.value.length === 0
    ? ''
    : t('caseDetail.decide.noteMissing', { fields: missing.value.join(', ') }),
)

const dirty = computed(
  () =>
    partial.value === null &&
    (note.value.trim() !== '' ||
      files.value.length > 0 ||
      actionId.value !== '' ||
      (priorityId.value !== '' && priorityId.value !== String(props.priorities[0]?.id ?? ''))),
)

const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)
</script>

<template>
  <DecideDialog
    :open="open"
    size="lg"
    :title="t('caseDetail.decide.tile.note.label')"
    :subtitle="subtitle"
    :problem="tab === 'findings' ? findingProblem : problem"
    :dirty="dirty"
    :icon="NotebookPen"
    testid="case-note-dialog"
    @close="emit('close')"
  >
    <DecideNoteFindings
      v-if="tab === 'findings'"
      key="findings"
      :detail="detail"
      :user-name="userName"
      @problem="findingProblem = $event"
    />

    <FailedFilesCard
      v-else-if="partial"
      key="partial"
      prefix="case-note"
      :title="
        t('caseDetail.decide.attachedSome', {
          n: partial.total - partial.failed.length,
          m: partial.total,
        })
      "
      :failed="partial.failed"
    />

    <form
      v-else
      id="case-note-form"
      key="form"
      class="flex min-w-0 flex-col"
      data-testid="case-decide-note"
      @submit.prevent="save.mutate()"
    >
      <div class="flex min-w-0 flex-col gap-4">
        <div class="grid gap-3 sm:grid-cols-2">
          <fieldset class="fieldset">
            <label class="label" for="case-note-action">{{ t('caseDetail.decide.action') }}</label>
            <select
              id="case-note-action"
              v-model="actionId"
              class="select select-sm w-full"
              data-testid="case-note-action"
            >
              <option value="" disabled>{{ t('caseDetail.decide.choose') }}</option>
              <option v-for="choice in actions" :key="choice.id" :value="String(choice.id)">
                {{ choice.name }}
              </option>
            </select>
            <p v-if="fieldProblems.actionId" class="label text-error" role="alert">
              {{ fieldProblems.actionId }}
            </p>
          </fieldset>
          <fieldset class="fieldset">
            <label class="label" for="case-note-priority">{{
              t('caseDetail.decide.priority')
            }}</label>
            <select
              id="case-note-priority"
              v-model="priorityId"
              class="select select-sm w-full"
              data-testid="case-note-priority"
            >
              <option v-for="choice in priorities" :key="choice.id" :value="String(choice.id)">
                {{ choice.name }}
              </option>
            </select>
            <p v-if="fieldProblems.priorityId" class="label text-error" role="alert">
              {{ fieldProblems.priorityId }}
            </p>
          </fieldset>
        </div>
        <fieldset class="fieldset">
          <label class="label" for="case-note-text-input">{{ t('caseDetail.decide.note') }}</label>
          <textarea
            id="case-note-text-input"
            v-model="note"
            class="textarea min-h-40 w-full"
            maxlength="4000"
            dir="auto"
            :placeholder="t('caseDetail.decide.notePlaceholder')"
            data-testid="case-note-text-input"
          ></textarea>
          <p
            v-if="fieldProblems.note"
            key="problem"
            class="label text-error"
            role="alert"
            data-testid="case-note-text-problem"
          >
            {{ fieldProblems.note }}
          </p>
          <span class="label ms-auto font-mono text-xs">{{
            t('caseDetail.decide.noteCount', { n: note.length, max: 4000 })
          }}</span>
        </fieldset>
      </div>
    </form>

    <template #tabs>
      <div class="px-5">
        <TabStrip
          :label="t('caseDetail.decide.noteTabs')"
          :current="tab"
          :tabs="tabs"
          @choose="choose"
        />
      </div>
    </template>

    <template v-if="tab === 'note'" #aside>
      <CaseFilesCard
        v-if="!partial"
        key="files"
        prefix="case-note"
        :files="files"
        :help="t('caseDetail.decide.attachHint')"
        @change="files = $event"
      />
    </template>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-note-cancel" @click="dismiss">
        {{
          partial || tab === 'findings'
            ? t('caseDetail.decide.done')
            : t('caseDetail.decide.cancel')
        }}
      </button>
      <button
        v-if="tab === 'note' && partial"
        key="retry"
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="retry.isPending.value"
        data-testid="case-note-retry"
        @click="retry.mutate(partial!)"
      >
        {{ t('caseDetail.decide.retry') }}
      </button>
      <div
        v-else-if="tab === 'note'"
        key="add"
        class="tooltip tooltip-left"
        :data-tip="reason || undefined"
      >
        <button
          type="submit"
          form="case-note-form"
          class="btn btn-sm btn-primary"
          :disabled="!canSave"
          :title="reason || undefined"
          data-testid="case-note-add"
        >
          {{ t('caseDetail.decide.addNote') }}
        </button>
      </div>
    </template>
  </DecideDialog>
</template>
