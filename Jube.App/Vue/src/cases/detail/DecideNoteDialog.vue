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
import { useToasts } from '../../stores/toasts'
import DecideDialog from './DecideDialog.vue'
import {
  decisionAllKey,
  decisionKey,
  decisionPending,
  noteGateRefusal,
  sentNotice,
} from './decisionApi'
import { operationsApi, type Choice } from './operationsApi'
import type { CaseDetail } from './types'
import { queryKeys } from '../../api/queryKeys'

const props = defineProps<{
  open: boolean
  detail: CaseDetail
  actions: Choice[]
  priorities: Choice[]
}>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const actionId = ref('')
const priorityId = ref('')
const note = ref('')
const files = ref<File[]>([])
const inputKey = ref(0)

watch(
  () => props.open,
  (open) => {
    if (open) {
      actionId.value = ''
      priorityId.value = String(props.priorities[0]?.id ?? '')
      note.value = ''
      files.value = []
      inputKey.value++
    }
  },
)

watch(
  () => props.priorities,
  (choices) => {
    if (props.open && priorityId.value === '') priorityId.value = String(choices[0]?.id ?? '')
  },
)

const save = useMutation({
  mutationFn: async () => {
    const caseKey = props.detail.caseKey ?? ''
    const caseKeyValue = props.detail.caseKeyValue ?? ''

    const saved = await operationsApi.addNote({
      note: note.value.trim(),
      actionId: Number(actionId.value),
      priorityId: Number(priorityId.value),
      caseKey,
      caseKeyValue,
      caseId: props.detail.id,
    })

    if (decisionPending(saved)) {
      return { pending: true, unattached: files.value.length, sent: saved }
    }

    let unattached = 0

    for (const file of files.value) {
      try {
        await operationsApi.attachFile(
          {
            caseKey,
            caseKeyValue,
            caseId: props.detail.id,
            caseNoteId: (saved as { id: number }).id,
          },
          file,
        )
      } catch {
        unattached++
      }
    }

    return { pending: false, unattached, sent: saved }
  },
  onSuccess: ({ pending, unattached, sent }) => {
    if (pending) {
      toasts.info(sentNotice(sent, t))
      void client.invalidateQueries({ queryKey: decisionKey(props.detail.id) })
      void client.invalidateQueries({ queryKey: decisionAllKey(props.detail.id) })

      if (unattached > 0) toasts.error(t('caseDetail.decision.filesNotCarried', { n: unattached }))
    } else if (unattached > 0) {
      toasts.error(t('caseDetail.decide.notAttached', { n: unattached }))
    } else {
      toasts.success(t('caseDetail.decide.noteAdded'))
    }

    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    emit('close')
  },
  onError: (error) => {
    if (!noteGateRefusal(error, toasts, t)) toasts.apiError(error)
  },
})

function pick(event: Event) {
  files.value = [...((event.target as HTMLInputElement).files ?? [])]
}

const canSave = computed(
  () =>
    note.value.trim() !== '' &&
    actionId.value !== '' &&
    priorityId.value !== '' &&
    !save.isPending.value,
)
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('caseDetail.decide.noteTitle')"
    :icon="NotebookPen"
    testid="case-note-dialog"
    @close="emit('close')"
  >
    <form
      class="flex flex-col gap-4"
      data-testid="case-decide-note"
      @submit.prevent="save.mutate()"
    >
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
      </fieldset>
      <fieldset class="fieldset">
        <label class="label" for="case-note-priority">{{ t('caseDetail.decide.priority') }}</label>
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
      </fieldset>
      <fieldset class="fieldset">
        <label class="label" for="case-note-text-input">{{ t('caseDetail.decide.note') }}</label>
        <textarea
          id="case-note-text-input"
          v-model="note"
          class="textarea min-h-40 w-full"
          maxlength="4000"
          data-testid="case-note-text-input"
        ></textarea>
        <span class="label ms-auto font-mono text-xs">{{
          t('caseDetail.decide.noteCount', { n: note.length, max: 4000 })
        }}</span>
      </fieldset>
      <fieldset class="fieldset">
        <label class="label" for="case-note-files">{{ t('caseDetail.decide.attach') }}</label>
        <input
          id="case-note-files"
          :key="inputKey"
          type="file"
          multiple
          class="file-input file-input-sm w-full"
          data-testid="case-note-files-input"
          @change="pick"
        />
        <span class="label">{{ t('caseDetail.decide.attachHint') }}</span>
      </fieldset>
      <div class="flex justify-end gap-2">
        <button type="button" class="btn btn-sm" @click="emit('close')">
          {{ t('caseDetail.decide.cancel') }}
        </button>
        <button
          type="submit"
          class="btn btn-sm btn-primary"
          :disabled="!canSave"
          data-testid="case-note-add"
        >
          {{ t('caseDetail.decide.addNote') }}
        </button>
      </div>
    </form>
  </DecideDialog>
</template>
