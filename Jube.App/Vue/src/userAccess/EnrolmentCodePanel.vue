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
import { nextTick, onBeforeUnmount, onMounted, ref, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { Check, Copy, ShieldCheck } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'
import { useEscapeLayer } from '../hotkeys/useHotkey'
import { useToasts } from '../stores/toasts'

const props = defineProps<{
  returnTo: string
  userName: string
  enrolmentCode: string
}>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()

const codeInput = useTemplateRef<HTMLInputElement>('codeInput')
const doneButton = useTemplateRef<HTMLButtonElement>('doneButton')
const copied = ref(false)

useEscapeLayer(() => doneButton.value?.focus())

onMounted(() => {
  codeInput.value?.focus()
  codeInput.value?.select()
})

onBeforeUnmount(() => {
  const selector = props.returnTo

  void nextTick(() => document.querySelector<HTMLElement>(selector)?.focus())
})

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
  <PanelCard
    class="col-span-full"
    compact
    :title="t('security.access.codeTitle', { name: userName })"
    data-testid="enrolment-code-panel"
  >
    <template #icon>
      <ShieldCheck class="size-4" />
    </template>
    <p class="text-sm">{{ t('security.access.codeBody', { name: userName }) }}</p>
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
    <div class="flex flex-wrap justify-end gap-2">
      <button type="button" class="btn btn-sm" data-testid="enrolment-code-copy" @click="copyCode">
        <Check v-if="copied" key="copied" aria-hidden="true" class="size-4" />
        <Copy v-else key="copy" aria-hidden="true" class="size-4" />
        {{ copied ? t('security.access.copied') : t('security.access.copy') }}
      </button>
      <button
        ref="doneButton"
        type="button"
        class="btn btn-sm btn-primary"
        data-testid="enrolment-code-done"
        @click="emit('close')"
      >
        {{ t('security.access.done') }}
      </button>
    </div>
  </PanelCard>
</template>
