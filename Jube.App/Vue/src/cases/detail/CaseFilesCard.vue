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
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { X } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'

const props = defineProps<{ files: File[]; prefix: string; help: string }>()

const emit = defineEmits<{ change: [files: File[]] }>()

const { t } = useI18n()
const inputKey = ref(0)

function pick(event: Event): void {
  const input = event.target as HTMLInputElement

  emit('change', [...props.files, ...(input.files ?? [])])
  inputKey.value++
}

function remove(index: number): void {
  emit(
    'change',
    props.files.filter((_, at) => at !== index),
  )
}

function kilobytes(size: number): string {
  return t('caseDetail.notes.fileSize', { n: Math.max(1, Math.round(size / 1024)) })
}
</script>

<template>
  <PanelCard compact class="min-w-0" :title="t('caseDetail.decide.files')">
    <fieldset class="fieldset">
      <label class="label" :for="`${prefix}-files`">{{ t('caseDetail.decide.attach') }}</label>
      <input
        :id="`${prefix}-files`"
        :key="inputKey"
        type="file"
        multiple
        class="file-input file-input-sm w-full"
        :data-testid="`${prefix}-files-input`"
        @change="pick"
      />
      <span class="label whitespace-normal">{{ help }}</span>
    </fieldset>
    <ul v-if="files.length > 0" key="chosen" class="flex flex-col gap-1 text-sm">
      <li
        v-for="(file, index) in files"
        :key="`${index}-${file.name}`"
        class="flex min-w-0 items-center gap-2"
        :data-testid="`${prefix}-chosen-file`"
      >
        <span class="min-w-0 flex-1 truncate">{{ file.name }}</span>
        <span class="font-mono text-xs text-base-content/70">{{ kilobytes(file.size) }}</span>
        <button
          type="button"
          class="btn btn-ghost btn-xs btn-square"
          :aria-label="t('caseDetail.decide.removeFile', { name: file.name })"
          :data-testid="`${prefix}-remove-file`"
          @click="remove(index)"
        >
          <X class="size-4" aria-hidden="true" />
        </button>
      </li>
    </ul>
  </PanelCard>
</template>
