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
import { computed, onBeforeUnmount, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { fixedType, previewKind, previewTextLimit } from './filePreview'

const props = defineProps<{ blob: Blob; name: string }>()

const { t } = useI18n()

const kind = computed(() => previewKind(props.blob.type))
const text = ref('')
const shortened = ref(false)
const address = ref('')

if (kind.value === 'text') {
  void props.blob
    .slice(0, previewTextLimit * 4)
    .text()
    .then((value) => {
      text.value = value.slice(0, previewTextLimit)
      shortened.value = value.length > previewTextLimit || props.blob.size > previewTextLimit * 4
    })
} else if (kind.value !== 'none') {
  address.value = URL.createObjectURL(new Blob([props.blob], { type: fixedType(props.blob.type) }))
}

onBeforeUnmount(() => {
  if (address.value !== '') URL.revokeObjectURL(address.value)
})
</script>

<template>
  <div class="flex min-w-0 flex-col gap-1" data-testid="case-file-preview">
    <img
      v-if="kind === 'image'"
      key="image"
      :src="address"
      :alt="name"
      class="max-h-96 max-w-full self-start rounded-box border border-base-300 object-contain"
    />
    <pre
      v-else-if="kind === 'text'"
      key="text"
      class="max-h-96 overflow-auto rounded-box border border-base-300 bg-base-200 p-2 font-mono text-xs break-words whitespace-pre-wrap"
      dir="auto"
      >{{ text }}</pre>
    <iframe
      v-else-if="kind === 'pdf'"
      key="pdf"
      :src="address"
      :title="name"
      sandbox=""
      referrerpolicy="no-referrer"
      class="h-96 w-full rounded-box border border-base-300"
    ></iframe>
    <p v-if="shortened" key="shortened" class="text-xs text-base-content/70">
      {{ t('caseDetail.notes.preview.shortened') }}
    </p>
  </div>
</template>
