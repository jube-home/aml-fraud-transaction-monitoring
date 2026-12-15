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
import { onBeforeUnmount, ref, useTemplateRef, watch } from 'vue'
import { adoptHostStyles, previewDocument } from './previewDocument'

const props = defineProps<{ html: string; label: string }>()

const delayMilliseconds = 300

const frame = useTemplateRef<HTMLIFrameElement>('frame')

function render(): string {
  const root = document.documentElement

  return previewDocument(props.html, {
    theme: root.getAttribute('data-theme'),
    dir: root.dir,
    lang: root.lang,
  })
}

const framed = ref(render())

let pending: ReturnType<typeof setTimeout> | undefined

watch(
  () => props.html,
  () => {
    clearTimeout(pending)
    pending = setTimeout(() => {
      framed.value = render()
    }, delayMilliseconds)
  },
)

function adopt(): void {
  if (frame.value) adoptHostStyles(frame.value)
}

onBeforeUnmount(() => clearTimeout(pending))
</script>

<template>
  <iframe
    ref="frame"
    sandbox="allow-same-origin"
    :srcdoc="framed"
    :title="label"
    referrerpolicy="no-referrer"
    class="h-80 w-full rounded-box border border-base-300 bg-base-100"
    data-testid="template-preview"
    @load="adopt"
  ></iframe>
</template>
