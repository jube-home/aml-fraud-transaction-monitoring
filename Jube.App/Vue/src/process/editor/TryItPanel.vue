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
import { onBeforeUnmount, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { FlaskConical } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import { createMarkers } from './tryItMarkers'
import TryItBacktest from './TryItBacktest.vue'
import TryItDryRun from './TryItDryRun.vue'
import type { TryItTarget } from './tryItApi'
import type { ModelerHandle } from './useBpmnModeler'

const props = defineProps<{ handle: ModelerHandle; target: TryItTarget }>()
const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()

const mode = ref<'dry' | 'back'>('dry')
const markers = createMarkers(props.handle)

function pick(next: 'dry' | 'back'): void {
  if (next === mode.value) return

  markers.clear()
  mode.value = next
}

function close(): void {
  markers.clear()
  emit('close')
}

onBeforeUnmount(() => markers.clear())
</script>

<template>
  <PanelCard
    :title="t('editor.tryIt.heading')"
    compact
    :aria-label="t('editor.tryIt.heading')"
    data-testid="editor-try-it"
  >
    <template #icon>
      <FlaskConical class="size-4" />
    </template>
    <template #actions>
      <div class="join" role="group" :aria-label="t('editor.tryIt.heading')">
        <button
          type="button"
          class="btn btn-sm join-item"
          :class="{ 'btn-active': mode === 'dry' }"
          :aria-pressed="mode === 'dry'"
          data-testid="try-mode-dry"
          @click="pick('dry')"
        >
          {{ t('editor.tryIt.modeDryRun') }}
        </button>
        <button
          type="button"
          class="btn btn-sm join-item"
          :class="{ 'btn-active': mode === 'back' }"
          :aria-pressed="mode === 'back'"
          data-testid="try-mode-back"
          @click="pick('back')"
        >
          {{ t('editor.tryIt.modeBacktest') }}
        </button>
      </div>
      <button
        type="button"
        class="btn btn-sm btn-ghost ms-auto"
        data-testid="try-close"
        @click="close"
      >
        {{ t('editor.tryIt.close') }}
      </button>
    </template>
    <p class="text-base-content/70 text-xs">{{ t('editor.tryIt.hint') }}</p>

    <TryItDryRun v-if="mode === 'dry'" :handle="handle" :markers="markers" :target="target" />
    <TryItBacktest v-else :handle="handle" :markers="markers" :target="target" />
  </PanelCard>
</template>
