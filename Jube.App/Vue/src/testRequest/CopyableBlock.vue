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
import { Copy } from 'lucide-vue-next'
import CodeView from './CodeView.vue'
import type { CodeLanguage } from './languages'

const props = defineProps<{
  text: string
  label: string
  testid: string
  language: CodeLanguage
  empty?: string
  fold?: { collapsed: boolean }
}>()

const { t } = useI18n()

const copied = ref<'yes' | 'failed' | null>(null)

watch(
  () => props.text,
  () => {
    copied.value = null
  },
)

async function copy(): Promise<void> {
  try {
    await navigator.clipboard.writeText(props.text)
    copied.value = 'yes'
  } catch {
    copied.value = 'failed'
  }
}
</script>

<template>
  <div class="flex min-h-0 min-w-0 flex-1 flex-col gap-2">
    <div class="flex flex-wrap items-center gap-x-3 gap-y-2">
      <slot />
      <span class="ms-auto text-xs text-secondary" role="status">
        {{
          copied === 'yes'
            ? t('testRequest.copied')
            : copied === 'failed'
              ? t('testRequest.copyFailed')
              : ''
        }}
      </span>
      <button
        type="button"
        class="btn btn-square btn-sm"
        :disabled="text === ''"
        :aria-label="t('testRequest.copy')"
        :title="t('testRequest.copy')"
        :data-testid="`${testid}-copy`"
        @click="copy"
      >
        <Copy aria-hidden="true" class="size-4" />
      </button>
    </div>
    <div v-if="$slots.tools" key="tools" class="flex flex-wrap items-center gap-x-3 gap-y-2">
      <slot name="tools" />
    </div>
    <p
      v-if="text === '' && empty"
      key="empty"
      class="grid min-h-24 flex-1 place-items-center rounded-field border border-dashed border-base-300 p-3 text-sm text-secondary"
      :data-testid="testid"
    >
      {{ empty }}
    </p>
    <CodeView
      v-else
      key="text"
      :model-value="text"
      :language="language"
      :label="label"
      :testid="testid"
      :fold="fold"
      readonly
    />
  </div>
</template>
