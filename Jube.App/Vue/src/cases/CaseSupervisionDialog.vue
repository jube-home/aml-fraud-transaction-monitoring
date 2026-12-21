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
import type { SupervisionAction } from './supervisionAction'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation } from '@tanstack/vue-query'
import { ShieldAlert } from 'lucide-vue-next'
import DecideDialog from './detail/DecideDialog.vue'
import { useToasts } from '../stores/toasts'
import { isolate } from './isolate'
import { caseLabel } from './labels'
import { supervisionApi, type StuckLock } from './supervisionApi'

const props = defineProps<{
  action: SupervisionAction | null
  lock: StuckLock | null
  analysts: string[]
}>()

const emit = defineEmits<{ close: []; done: [] }>()

const { t } = useI18n()
const toasts = useToasts()

const successKey = {
  break: 'cases.supervision.broken',
  reassign: 'cases.supervision.reassigned',
  takeover: 'cases.supervision.takenOver',
} as const

const titleKey = {
  break: 'cases.supervision.dialog.breakTitle',
  reassign: 'cases.supervision.dialog.reassignTitle',
  takeover: 'cases.supervision.dialog.takeOverTitle',
} as const

const bodyKey = {
  break: 'cases.supervision.dialog.breakBody',
  reassign: 'cases.supervision.dialog.reassignBody',
  takeover: 'cases.supervision.dialog.takeOverBody',
} as const

const confirmKey = {
  break: 'cases.supervision.dialog.breakConfirm',
  reassign: 'cases.supervision.dialog.reassignConfirm',
  takeover: 'cases.supervision.dialog.takeOverConfirm',
} as const

const reason = ref('')
const analyst = ref('')

const choices = computed(() => props.analysts.filter((name) => name !== props.lock?.lockedUser))

const open = computed(() => props.action !== null && props.lock !== null)

watch(open, (now) => {
  if (!now) return

  reason.value = ''
  analyst.value = ''
})

const dirty = computed(() => open.value && (reason.value.trim() !== '' || analyst.value !== ''))

const submit = useMutation({
  mutationFn: () =>
    props.action === 'break'
      ? supervisionApi.breakLock(props.lock!.caseId, reason.value)
      : props.action === 'takeover'
        ? supervisionApi.takeOver(props.lock!.caseId, reason.value)
        : supervisionApi.reassign(props.lock!.caseId, analyst.value),
  onSuccess: () => {
    toasts.success(t(successKey[props.action ?? 'break']))
    emit('done')
  },
  onError: (error) => toasts.apiError(error),
})

const canSubmit = computed(
  () =>
    !submit.isPending.value &&
    (props.action === 'break' ||
      (props.action === 'takeover' && reason.value.trim() !== '') ||
      (props.action === 'reassign' && analyst.value !== '')),
)
</script>

<template>
  <DecideDialog
    :open="open"
    size="sm"
    :title="t(titleKey[action ?? 'break'])"
    :icon="ShieldAlert"
    testid="cases-supervision-dialog"
    :dirty="dirty"
    @close="emit('close')"
  >
    <p v-if="lock" key="body" class="text-sm">
      {{
        t(bodyKey[action ?? 'break'], {
          case: isolate(caseLabel(lock.caseId)),
          user: isolate(lock.lockedUser),
        })
      }}
    </p>

    <fieldset v-if="action === 'break' || action === 'takeover'" key="break" class="fieldset">
      <label class="label" for="cases-supervision-reason">
        {{
          action === 'takeover'
            ? t('cases.supervision.dialog.takeOverReason')
            : t('cases.supervision.dialog.reason')
        }}
      </label>
      <textarea
        id="cases-supervision-reason"
        v-model="reason"
        class="textarea w-full"
        :required="action === 'takeover'"
        maxlength="500"
        rows="3"
        data-testid="cases-supervision-reason"
      ></textarea>
    </fieldset>

    <fieldset v-else key="reassign" class="fieldset">
      <label class="label" for="cases-supervision-analyst">
        {{ t('cases.supervision.dialog.analyst') }}
      </label>
      <select
        id="cases-supervision-analyst"
        v-model="analyst"
        class="select select-sm w-full"
        data-testid="cases-supervision-analyst"
      >
        <option value="" disabled>{{ t('cases.supervision.dialog.choose') }}</option>
        <option v-for="name in choices" :key="name" :value="name">{{ name }}</option>
      </select>
    </fieldset>

    <template #footer="{ dismiss }">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="cases-supervision-cancel"
        @click="dismiss"
      >
        {{ t('cases.supervision.dialog.cancel') }}
      </button>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!canSubmit"
        data-testid="cases-supervision-confirm"
        @click="submit.mutate()"
      >
        {{ t(confirmKey[action ?? 'break']) }}
      </button>
    </template>
  </DecideDialog>
</template>
