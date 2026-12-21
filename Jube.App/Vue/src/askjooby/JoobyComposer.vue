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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { FileText, FileType, Paperclip, SendHorizontal, Square, X } from 'lucide-vue-next'
import { acceptedExtensions, pastedFile } from './attachmentRules'
import type { JoobyController } from './controller'
import ChoiceRows from './ChoiceRows.vue'

const props = defineProps<{
  controller: JoobyController
  offline: boolean
  attachments: boolean
}>()

const { t } = useI18n()
const state = props.controller.state
const draft = ref('')
const box = ref<HTMLTextAreaElement>()
const fileInput = ref<HTMLInputElement>()
const dropping = ref(false)
const attachable = computed(() => props.attachments && !props.offline)
let pasted = 0

const uploading = computed(() => state.pending.some((attachment) => attachment.uploading))
const ready = computed(() => state.pending.some((attachment) => !attachment.uploading))

const blocked = computed(() => {
  if (props.offline) return t('askJooby.offline')

  if (uploading.value) return t('askJooby.sendUploading')

  return draft.value.trim() === '' && !ready.value && state.selected.length === 0
    ? t('askJooby.sendEmpty')
    : ''
})

const sendTooltip = computed(() => (blocked.value === '' ? '' : 'tooltip tooltip-top tooltip-end'))

function submit(): void {
  if (blocked.value !== '') return

  const text = draft.value

  draft.value = ''
  void props.controller.send(text, false)
  box.value?.focus()
}

function onDigit(event: KeyboardEvent): void {
  if (state.optionsOptional || draft.value !== '') return
  if (event.ctrlKey || event.metaKey || event.altKey) return

  const option = /^[1-9]$/.test(event.key) ? state.options[Number(event.key) - 1] : undefined

  if (option === undefined) return

  event.preventDefault()
  props.controller.toggleOption(option)
}

function onEnter(event: KeyboardEvent): void {
  if (event.shiftKey || event.isComposing) return

  event.preventDefault()
  submit()
}

function onPaste(event: ClipboardEvent): void {
  const data = event.clipboardData

  if (!attachable.value || !data || Array.from(data.types ?? []).includes('text/plain')) return

  for (const item of Array.from(data.items)) {
    const file = item.kind === 'file' ? item.getAsFile() : null
    const accepted = file ? pastedFile(file, pasted + 1) : undefined

    if (!accepted) continue

    pasted += 1
    event.preventDefault()
    void props.controller.attachFile(accepted)
  }
}

function carriesFiles(event: DragEvent): boolean {
  return attachable.value && Array.from(event.dataTransfer?.types ?? []).includes('Files')
}

function onDragOver(event: DragEvent): void {
  if (!carriesFiles(event)) return

  event.preventDefault()
  dropping.value = true
}

function onDragLeave(event: DragEvent): void {
  const box = event.currentTarget as HTMLElement

  if (!box.contains(event.relatedTarget as Node | null)) dropping.value = false
}

function onDrop(event: DragEvent): void {
  dropping.value = false

  if (!carriesFiles(event)) return

  event.preventDefault()

  for (const file of Array.from(event.dataTransfer?.files ?? []))
    void props.controller.attachFile(file)
}

function onFilesChosen(event: Event): void {
  const input = event.target as HTMLInputElement

  for (const file of Array.from(input.files ?? [])) void props.controller.attachFile(file)

  input.value = ''
}
</script>

<template>
  <div
    class="flex min-w-0 flex-col rounded-box border border-base-300 bg-base-100 focus-within:border-primary"
    :class="{ 'border-dashed border-primary bg-base-200': dropping }"
    data-testid="composer"
    @dragover="onDragOver"
    @dragleave="onDragLeave"
    @drop="onDrop"
  >
    <p v-if="dropping" class="px-2 pt-1 text-xs" role="status" data-testid="composer-drop">
      {{ t('askJooby.dropHint') }}
    </p>
    <ul
      v-if="props.attachments && state.pending.length > 0"
      class="flex min-w-0 flex-wrap gap-1 px-2 pt-1"
      data-testid="composer-attachments"
    >
      <li
        v-for="attachment in state.pending"
        :key="attachment.key"
        class="badge badge-neutral h-auto max-w-full gap-1 py-1"
      >
        <img
          v-if="attachment.previewUrl"
          :src="attachment.previewUrl"
          :alt="attachment.name"
          class="size-12 rounded-field object-cover"
        />
        <FileType v-else-if="attachment.kind === 'Pdf'" aria-hidden="true" class="size-3" />
        <FileText v-else aria-hidden="true" class="size-3" />
        <span class="min-w-0 truncate">{{
          attachment.uploading
            ? t('askJooby.uploading', { name: attachment.name })
            : attachment.name
        }}</span>
        <button
          v-if="!attachment.uploading"
          type="button"
          class="btn btn-ghost btn-xs btn-square"
          :aria-label="t('askJooby.removeAttachment', { name: attachment.name })"
          @click="props.controller.removeAttachment(attachment.key)"
        >
          <X aria-hidden="true" class="size-3" />
        </button>
      </li>
    </ul>
    <ChoiceRows
      v-if="state.options.length > 0"
      :options="state.options"
      :selected="state.selected"
      :hint="state.hint"
      :optional="state.optionsOptional"
      :exclusive="state.exclusive"
      @toggle="props.controller.toggleOption($event)"
      @dismiss="props.controller.dismissOptions()"
    />
    <div class="flex min-w-0 items-end gap-1 p-1">
      <template v-if="attachable">
        <span class="tooltip tooltip-top tooltip-start" :data-tip="t('askJooby.attachTypes')">
          <button
            type="button"
            class="btn btn-ghost btn-sm btn-square"
            :aria-label="t('askJooby.attach')"
            data-testid="attach"
            @click="fileInput?.click()"
          >
            <Paperclip aria-hidden="true" class="size-4" />
          </button>
        </span>
        <input
          ref="fileInput"
          type="file"
          class="hidden"
          multiple
          :accept="acceptedExtensions.join(',')"
          :aria-label="t('askJooby.attachInput')"
          @change="onFilesChosen"
        />
      </template>
      <textarea
        ref="box"
        v-model="draft"
        rows="1"
        dir="auto"
        class="textarea textarea-ghost textarea-sm field-sizing-content max-h-40 min-h-8 min-w-0 flex-1 resize-none overflow-y-auto px-2 py-1.5 border-transparent! focus:bg-transparent focus:shadow-none focus:outline-none"
        :placeholder="
          state.options.length > 0 && !state.optionsOptional
            ? t('askJooby.ownAnswer')
            : t('askJooby.placeholder')
        "
        :aria-label="t('askJooby.placeholder')"
        :disabled="props.offline"
        data-testid="composer-text"
        @keydown="onDigit"
        @keydown.enter="onEnter"
        @paste="onPaste"
      ></textarea>
      <button
        v-if="state.busy"
        type="button"
        class="btn btn-sm"
        :aria-label="state.stopping ? t('askJooby.forceStop') : t('askJooby.stop')"
        :disabled="!state.allowStop"
        data-testid="stop"
        @click="props.controller.stop()"
      >
        <Square aria-hidden="true" class="size-4" />
        <span class="hidden @sm:inline">{{
          state.stopping ? t('askJooby.forceStop') : t('askJooby.stop')
        }}</span>
      </button>
      <span :class="sendTooltip" :data-tip="blocked !== '' ? blocked : undefined">
        <button
          type="button"
          class="btn btn-primary btn-sm btn-square"
          :aria-label="t('askJooby.send')"
          :disabled="blocked !== ''"
          data-testid="composer-send"
          @click="submit"
        >
          <SendHorizontal aria-hidden="true" class="size-4 rtl:-scale-x-100" />
        </button>
      </span>
    </div>
    <slot name="footer" />
  </div>
</template>
