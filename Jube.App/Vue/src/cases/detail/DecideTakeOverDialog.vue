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
import { useMutation } from '@tanstack/vue-query'
import { UserRoundCheck } from 'lucide-vue-next'
import { useToasts } from '../../stores/toasts'
import { isolate } from '../isolate'
import { caseLabel } from '../labels'
import { supervisionApi } from '../supervisionApi'
import DecideDialog from './DecideDialog.vue'
import type { CaseDetail } from './types'

const props = defineProps<{ open: boolean; detail: CaseDetail }>()

const emit = defineEmits<{ close: []; done: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const reason = ref('')

const user = computed(() => props.detail.lockedUser ?? '')

watch(
  () => props.open,
  (now) => {
    if (now) reason.value = ''
  },
)

const submit = useMutation({
  mutationFn: () => supervisionApi.takeOver(props.detail.id, reason.value),
  onSuccess: () => {
    toasts.success(
      t('caseDetail.decide.takeOver.done', {
        id: isolate(caseLabel(props.detail.id)),
        user: isolate(user.value),
      }),
    )
    emit('done')
  },
  onError: (error) => toasts.apiError(error),
})

const canSubmit = computed(() => !submit.isPending.value && reason.value.trim() !== '')
</script>

<template>
  <DecideDialog
    :open="open"
    :title="t('caseDetail.decide.takeOver.title', { id: isolate(caseLabel(detail.id)) })"
    :icon="UserRoundCheck"
    testid="case-takeover-dialog"
    @close="emit('close')"
  >
    <form class="flex flex-col gap-3" @submit.prevent="submit.mutate()">
      <p class="text-sm" data-testid="case-takeover-body">
        {{
          t('caseDetail.decide.takeOver.body', {
            id: isolate(caseLabel(detail.id)),
            user: isolate(user),
          })
        }}
      </p>
      <p class="text-base-content/70 text-sm" data-testid="case-takeover-stays">
        {{ t('caseDetail.decide.takeOver.stays', { user: isolate(user) }) }}
      </p>
      <fieldset class="fieldset">
        <label class="label" for="case-takeover-reason">
          {{ t('caseDetail.decide.takeOver.reason') }}
        </label>
        <textarea
          id="case-takeover-reason"
          v-model="reason"
          class="textarea w-full"
          maxlength="500"
          rows="3"
          required
          data-testid="case-takeover-reason"
        ></textarea>
      </fieldset>
      <div class="flex justify-end gap-2">
        <button
          type="button"
          class="btn btn-sm"
          data-testid="case-takeover-cancel"
          @click="emit('close')"
        >
          {{ t('caseDetail.decide.cancel') }}
        </button>
        <button
          type="submit"
          class="btn btn-sm btn-primary"
          :disabled="!canSubmit"
          data-testid="case-takeover-confirm"
        >
          {{ t('caseDetail.decide.takeOver.confirm') }}
        </button>
      </div>
    </form>
  </DecideDialog>
</template>
