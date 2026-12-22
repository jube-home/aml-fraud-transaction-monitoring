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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { transferring, type TransferPhase } from './state'

const props = defineProps<{ phase: TransferPhase; fraction: number; testid: string }>()

const emit = defineEmits<{ cancel: [] }>()

const { t } = useI18n()

const label = computed(() => {
  switch (props.phase) {
    case 'uploading':
      return t('preservation.transfer.uploading')
    case 'downloading':
      return t('preservation.transfer.downloading')
    case 'running':
      return t('preservation.transfer.running')
    default:
      return t('preservation.transfer.waiting')
  }
})
</script>

<template>
  <div v-if="transferring(phase)" class="flex flex-wrap items-center gap-3" :data-testid="testid">
    <p class="flex items-center gap-2 text-sm" role="status">
      <span class="loading loading-spinner loading-xs" aria-hidden="true"></span>
      {{ label }}
    </p>
    <progress
      v-if="phase === 'uploading' || phase === 'downloading'"
      key="progress"
      class="progress progress-primary w-full max-w-sm"
      max="100"
      :value="Math.round(fraction * 100)"
      :aria-label="label"
    ></progress>
    <button
      type="button"
      class="btn btn-sm"
      :data-testid="`${testid}-cancel`"
      @click="emit('cancel')"
    >
      {{ t('preservation.transfer.cancel') }}
    </button>
  </div>
</template>
