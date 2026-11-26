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
import { createMarkers } from './tryItMarkers'
import TryItBacktest from './TryItBacktest.vue'
import TryItDryRun from './TryItDryRun.vue'
import type { ModelerHandle } from './useBpmnModeler'

const props = defineProps<{ handle: ModelerHandle }>()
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
  <section
    class="border-base-300 flex min-w-0 flex-col gap-3 rounded border p-3"
    :aria-label="t('editor.tryIt.heading')"
    data-testid="editor-try-it"
  >
    <div class="flex flex-wrap items-center gap-2">
      <h2 class="text-base font-semibold">{{ t('editor.tryIt.heading') }}</h2>
      <div role="tablist" class="tabs tabs-box tabs-sm">
        <button
          type="button"
          role="tab"
          class="tab"
          :class="{ 'tab-active': mode === 'dry' }"
          :aria-selected="mode === 'dry'"
          data-testid="try-mode-dry"
          @click="pick('dry')"
        >
          {{ t('editor.tryIt.modeDryRun') }}
        </button>
        <button
          type="button"
          role="tab"
          class="tab"
          :class="{ 'tab-active': mode === 'back' }"
          :aria-selected="mode === 'back'"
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
    </div>
    <p class="text-base-content/70 text-xs">{{ t('editor.tryIt.hint') }}</p>

    <TryItDryRun v-if="mode === 'dry'" :handle="handle" :markers="markers" />
    <TryItBacktest v-else :handle="handle" :markers="markers" />
  </section>
</template>
