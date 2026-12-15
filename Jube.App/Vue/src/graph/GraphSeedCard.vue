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
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { Search } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'

const props = withDefaults(
  defineProps<{ keyChoices: string[]; seedKey?: string; seedValue?: string; leading?: boolean }>(),
  { seedKey: '', seedValue: '', leading: false },
)

const emit = defineEmits<{ draw: [seed: { key: string; value: string }] }>()

const { t } = useI18n()

const keyDraft = ref(props.seedKey)
const valueDraft = ref(props.seedValue)

watch(
  () => [props.seedKey, props.seedValue] as const,
  ([key, value]) => {
    keyDraft.value = key
    valueDraft.value = value
  },
)

watch(
  () => props.keyChoices,
  (choices) => {
    if (keyDraft.value === '' && choices.length > 0) keyDraft.value = choices[0]!
  },
  { immediate: true },
)

function draw(): void {
  const key = keyDraft.value.trim()
  const value = valueDraft.value.trim()

  if (key === '' || value === '') return

  emit('draw', { key, value })
}
</script>

<template>
  <PanelCard
    compact
    :level="2"
    :title="t('graph.findings.seed.title')"
    :hint="t('graph.findings.seed.hint')"
    data-testid="graph-seed-card"
  >
    <template #icon>
      <Search class="size-4" />
    </template>
    <form class="flex min-w-0 flex-wrap items-end gap-3" @submit.prevent="draw">
      <label class="flex min-w-40 flex-col gap-1 text-xs">
        <span class="text-base-content/70">{{ t('graph.page.seedKey') }}</span>
        <select
          v-if="keyChoices.length > 0"
          key="choices"
          v-model="keyDraft"
          class="select select-sm w-full"
          data-testid="graph-seed-key"
        >
          <option v-for="choice in keyChoices" :key="choice" :value="choice">{{ choice }}</option>
        </select>
        <input
          v-else
          key="free"
          v-model="keyDraft"
          type="text"
          class="input input-sm w-full font-mono"
          :placeholder="t('graph.page.keyPlaceholder')"
          data-testid="graph-seed-key"
        />
      </label>
      <label class="flex min-w-48 flex-1 flex-col gap-1 text-xs">
        <span class="text-base-content/70">{{ t('graph.page.seedValue') }}</span>
        <input
          v-model="valueDraft"
          type="text"
          class="input input-sm w-full font-mono"
          data-testid="graph-seed-value"
        />
      </label>
      <button
        type="submit"
        class="btn btn-sm"
        :class="leading ? 'btn-primary' : ''"
        data-testid="graph-seed-go"
      >
        <Search class="size-4" aria-hidden="true" />
        {{ t('graph.findings.seed.draw') }}
      </button>
    </form>
  </PanelCard>
</template>
