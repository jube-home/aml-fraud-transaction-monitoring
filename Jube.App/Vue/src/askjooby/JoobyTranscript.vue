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
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import 'deep-chat'
import type { DeepChat } from 'deep-chat'
import type { ChatSurface } from './controller'
import { createDeepChatSurface } from './deepChatSurface'
import { auxiliaryStyle, avatars, chatStyle, inputAreaStyle, messageStyles } from './deepChatTheme'
import { createTranscriptWriter } from './transcriptWriter'
import type { TranscriptEntry } from './types'
import { useDeepChatDecor } from './useDeepChatDecor'

const props = defineProps<{
  entries: TranscriptEntry[]
  fileUrl?: (id: number) => string
  fileText?: (id: number) => Promise<string>
}>()

const { t } = useI18n()
const { decorate } = useDeepChatDecor()
const host = ref<HTMLElement>()

let surface: ChatSurface | undefined
let generation = 0
let waiting = 0

function say(key: string, fallback: string, params?: Record<string, unknown>): string {
  const translated = t(`askJooby.${key}`, params ?? {})

  return translated && translated !== `askJooby.${key}` ? translated : fallback
}

function render(): void {
  if (!surface) return

  const written = ++generation

  createTranscriptWriter({
    surface: () => (written === generation ? surface : undefined),
    say,
    now: () => new Date(),
    fileUrl: props.fileUrl,
    fileText: props.fileText,
    interactive: false,
  }).renderTranscript(props.entries)
}

function whenWritable(element: DeepChat, placeholder: DeepChat['addMessage'] | undefined): void {
  const pending = (element as DeepChat & { _waitingToRender_?: boolean })._waitingToRender_

  if (pending || (placeholder && element.addMessage === placeholder)) {
    waiting = requestAnimationFrame(() => whenWritable(element, placeholder))

    return
  }

  surface = createDeepChatSurface(element)
  render()
}

onMounted(() => {
  const element = document.createElement('deep-chat') as DeepChat

  const placeholder = Object.hasOwn(element, 'addMessage') ? element.addMessage : undefined

  element.className = 'absolute inset-0'
  element.style.fontFamily = 'inherit'
  element.dataset.testid = 'transcript-chat'

  Object.assign(element, {
    connect: {
      handler: (_: unknown, signals: { onClose: () => void }) => signals.onClose(),
    },
    displayLoadingBubble: false,
    chatStyle,
    inputAreaStyle,
    messageStyles,
    avatars,
    auxiliaryStyle,
    textInput: { disabled: true },
    onComponentRender: () => whenWritable(element, placeholder),
  })

  host.value!.append(element)
  decorate(element)
})

watch(() => props.entries, render)

onBeforeUnmount(() => cancelAnimationFrame(waiting))
</script>

<template>
  <div ref="host" class="relative h-[min(70dvh,48rem)] min-h-64 min-w-0"></div>
</template>
