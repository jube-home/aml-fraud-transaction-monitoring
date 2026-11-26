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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import type { ProcessTool } from '../toolApi'
import {
  composePurpose,
  documentEverything,
  parsePurpose,
  type PurposeParts,
} from './documentation'
import {
  readProcessDocumentation,
  writeProcessDocumentation,
  type ElementLike,
  type Services,
} from './moddleAccess'

const props = withDefaults(
  defineProps<{
    services: Services
    element: ElementLike
    revision: number
    elements?: ElementLike[]
    tools?: ProcessTool[]
  }>(),
  { elements: () => [], tools: () => [] },
)

const { t, locale } = useI18n()

const parts = ref<PurposeParts>(parsePurpose(readProcessDocumentation(props.element)))
const done = ref<number | null>(null)

const stored = computed(() => {
  void props.revision

  return readProcessDocumentation(props.element)
})

watch(stored, (value) => {
  if (value !== composePurpose(parts.value)) parts.value = parsePurpose(value)
})

const missing = computed(() => parts.value.purpose.trim() === '')

function commit(): void {
  writeProcessDocumentation(props.services, props.element, composePurpose(parts.value))
}

function fillDocumentation(): void {
  done.value = documentEverything({
    services: props.services,
    elements: props.elements,
    tools: props.tools,
    locale: String(locale.value),
    t: (key, params) => t(key, params ?? {}),
  })
}

const fields = [
  {
    key: 'purpose',
    label: 'editor.docs.purpose',
    hint: 'editor.docs.purposeHint',
    test: 'editor-doc-purpose',
  },
  {
    key: 'startsWhen',
    label: 'editor.docs.startsWhen',
    hint: 'editor.docs.startsWhenHint',
    test: 'editor-doc-starts',
  },
  {
    key: 'produces',
    label: 'editor.docs.produces',
    hint: 'editor.docs.producesHint',
    test: 'editor-doc-produces',
  },
  {
    key: 'owner',
    label: 'editor.docs.owner',
    hint: 'editor.docs.ownerHint',
    test: 'editor-doc-owner',
  },
] as const
</script>

<template>
  <fieldset class="fieldset" data-testid="editor-docs">
    <legend class="fieldset-legend">{{ t('editor.docs.heading') }}</legend>
    <p class="text-base-content/70 text-xs">{{ t('editor.docs.hint') }}</p>

    <label v-for="field in fields" :key="field.key" class="flex flex-col gap-1 text-sm">
      <span class="font-semibold">{{ t(field.label) }}</span>
      <textarea
        v-model="parts[field.key]"
        class="textarea textarea-sm w-full"
        rows="2"
        :data-testid="field.test"
        @change="commit"
      ></textarea>
      <span class="text-base-content/70 text-xs">{{ t(field.hint) }}</span>
    </label>

    <p
      v-if="missing"
      role="status"
      class="alert alert-warning alert-soft text-sm"
      data-testid="editor-docs-missing"
    >
      {{ t('editor.docs.missing') }}
    </p>

    <div class="flex flex-wrap items-center gap-2">
      <button
        type="button"
        class="btn btn-sm"
        data-testid="editor-document-everything"
        @click="fillDocumentation"
      >
        {{ t('editor.docs.documentEverything') }}
      </button>
      <span v-if="done !== null" role="status" class="text-xs" data-testid="editor-document-result">
        {{
          done === 0
            ? t('editor.docs.nothingToDocument')
            : t('editor.docs.documented', { count: done })
        }}
      </span>
    </div>
    <p class="text-base-content/70 text-xs">{{ t('editor.docs.documentEverythingHint') }}</p>
  </fieldset>
</template>
