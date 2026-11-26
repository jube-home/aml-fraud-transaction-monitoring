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
import { ref, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { Check, Copy, ShieldCheck } from 'lucide-vue-next'
import { useToasts } from '../stores/toasts'

const props = defineProps<{
  open: boolean
  userName: string
  enrolmentCode: string
}>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()

const dialog = useTemplateRef<HTMLDialogElement>('dialog')
const codeInput = useTemplateRef<HTMLInputElement>('codeInput')
const copied = ref(false)

watch(
  () => props.open,
  (open) => {
    if (open) {
      copied.value = false
      dialog.value?.showModal()
    } else {
      dialog.value?.close?.()
    }
  },
  { flush: 'post' },
)

async function copyCode(): Promise<void> {
  try {
    await navigator.clipboard.writeText(props.enrolmentCode)
    copied.value = true
    toasts.success(t('security.access.copied'))
  } catch {
    codeInput.value?.focus()
    codeInput.value?.select()
    toasts.error(t('security.access.codeCopyFailed'))
  }
}

function selectCode(event: FocusEvent): void {
  ;(event.target as HTMLInputElement).select()
}
</script>

<template>
  <dialog
    ref="dialog"
    class="modal"
    data-testid="enrolment-code-dialog"
    @cancel.prevent="emit('close')"
  >
    <div class="modal-box flex flex-col gap-4">
      <div class="flex items-start gap-3">
        <ShieldCheck class="mt-1 size-5 shrink-0 text-secondary" aria-hidden="true" />
        <div>
          <h3 class="text-lg font-bold">
            {{ t('security.access.codeTitle', { name: userName }) }}
          </h3>
          <p class="text-sm">{{ t('security.access.codeBody', { name: userName }) }}</p>
        </div>
      </div>
      <div class="flex flex-col gap-1">
        <label class="label text-sm" for="enrolment-code-value">
          {{ t('security.access.codeLabel') }}
        </label>
        <input
          id="enrolment-code-value"
          ref="codeInput"
          class="input input-sm w-full font-mono"
          dir="ltr"
          type="text"
          readonly
          :value="enrolmentCode"
          data-testid="enrolment-code-value"
          @focus="selectCode"
        />
      </div>
      <div class="modal-action">
        <button
          type="button"
          class="btn btn-sm"
          data-testid="enrolment-code-copy"
          @click="copyCode"
        >
          <Check v-if="copied" key="copied" aria-hidden="true" class="size-4" />
          <Copy v-else key="copy" aria-hidden="true" class="size-4" />
          {{ copied ? t('security.access.copied') : t('security.access.copy') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-primary"
          data-testid="enrolment-code-done"
          @click="emit('close')"
        >
          {{ t('security.access.done') }}
        </button>
      </div>
    </div>
    <div class="modal-backdrop">
      <button
        type="button"
        tabindex="-1"
        :aria-label="t('security.access.done')"
        @click="emit('close')"
      ></button>
    </div>
  </dialog>
</template>
