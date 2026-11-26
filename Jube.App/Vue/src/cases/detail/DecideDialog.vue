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
import { nextTick, ref, useTemplateRef, watch, type Component } from 'vue'
import { useI18n } from 'vue-i18n'
import { X } from 'lucide-vue-next'
import HotkeyHint from '../../hotkeys/HotkeyHint.vue'
import { isSubmitKey, submitButton, submitTarget } from '../../hotkeys/submitKey'
import { useConfirmStore } from '../../stores/confirm'

const props = defineProps<{
  open: boolean
  title: string
  icon: Component
  testid: string
  wide?: boolean
}>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const dialog = useTemplateRef<HTMLDialogElement>('dialog')
const confirm = useConfirmStore()
const edited = ref(false)
const body = useTemplateRef<HTMLElement>('body')
const submittable = ref(false)
const typedInto = 'textarea, input:not([type=checkbox], [type=radio], [type=file], [type=range])'

function onInput(event: Event): void {
  if (event.target instanceof Element && event.target.matches(typedInto)) edited.value = true
}

function onTyped(event: Event): void {
  onInput(event)
  refresh()
}

function holdsText(): boolean {
  const fields = dialog.value?.querySelectorAll<HTMLInputElement | HTMLTextAreaElement>(typedInto)

  return [...(fields ?? [])].some((field) => field.value.trim() !== '')
}

function refresh(): void {
  void nextTick(() => {
    submittable.value = submitButton(body.value) !== null
  })
}

function onKeydown(event: KeyboardEvent): void {
  if (!isSubmitKey(event) || event.defaultPrevented) return

  const target = submitTarget(body.value)

  if (target === null) return

  event.preventDefault()
  target.click()
}

async function dismiss(): Promise<void> {
  if (edited.value && holdsText()) {
    const leave = await confirm.ask({
      title: t('story.discard.title'),
      body: t('crud.leave'),
      confirmLabel: t('story.discard.confirm'),
      cancelLabel: t('story.discard.cancel'),
    })

    if (!leave) return
  }

  emit('close')
}

watch(
  () => props.open,
  (open) => {
    edited.value = false

    if (open) dialog.value?.showModal()
    else dialog.value?.close?.()

    refresh()
  },
  { flush: 'post' },
)
</script>

<template>
  <dialog
    ref="dialog"
    class="modal"
    :data-testid="testid"
    @cancel.prevent="dismiss()"
    @keydown="onKeydown"
  >
    <div class="modal-box flex flex-col gap-4 p-0" :class="wide ? 'w-11/12 max-w-5xl' : 'max-w-lg'">
      <header
        class="flex items-center gap-3 border-b border-base-300 border-t-2 border-t-accent px-5 py-3"
      >
        <span class="grid size-9 place-items-center rounded-field bg-base-200">
          <component :is="icon" class="size-5" aria-hidden="true" />
        </span>
        <h3 class="flex-1 text-base font-semibold">{{ title }}</h3>
        <button
          type="button"
          class="btn btn-sm btn-ghost btn-circle"
          :aria-label="t('caseDetail.decide.cancel')"
          @click="dismiss()"
        >
          <X class="size-4" aria-hidden="true" />
        </button>
      </header>
      <div
        v-if="open"
        ref="body"
        key="body"
        class="flex flex-col gap-4 px-5 pb-5"
        @input="onTyped"
        @change="refresh()"
        @click="refresh()"
        @focusin="refresh()"
      >
        <slot></slot>
        <p
          v-if="submittable"
          class="flex items-center justify-end gap-1 text-xs text-base-content/70"
          data-testid="decide-submit-key"
        >
          <HotkeyHint spec="mod+enter" />
          {{ t('caseDetail.decide.submitKey') }}
        </p>
      </div>
    </div>
    <div class="modal-backdrop">
      <button
        type="button"
        tabindex="-1"
        :aria-label="t('caseDetail.decide.cancel')"
        @click="dismiss()"
      ></button>
    </div>
  </dialog>
</template>
