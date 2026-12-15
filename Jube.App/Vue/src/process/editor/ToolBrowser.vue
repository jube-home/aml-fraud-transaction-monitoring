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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toolKind, type ProcessTool } from '../toolApi'
import { agentGroup, groupTools } from './toolSteps'

const props = defineProps<{
  tools: ProcessTool[]
  current: string | null
  loading?: boolean
  failed?: boolean
}>()
const emit = defineEmits<{ choose: [tool: ProcessTool]; agent: []; close: [] }>()

const { t } = useI18n()

const query = ref('')

const groups = computed(() => groupTools(props.tools, query.value))
const count = computed(() => groups.value.reduce((total, group) => total + group.tools.length, 0))
const searching = computed(() => query.value.trim() !== '')

function permissionText(tool: ProcessTool): string {
  return tool.requiredPermissions.length === 0
    ? t('editor.tools.noPermission')
    : t('editor.tools.permission', { permissions: tool.requiredPermissions.join(', ') })
}
</script>

<template>
  <section
    class="border-base-300 flex flex-col gap-2 rounded border p-2"
    :aria-label="t('editor.tools.browser')"
    data-testid="editor-tool-browser"
  >
    <div class="flex items-center gap-2">
      <input
        v-model="query"
        type="search"
        class="input input-sm w-full"
        :aria-label="t('editor.tools.search')"
        :placeholder="t('editor.tools.searchHint')"
        data-testid="editor-tool-search"
      />
      <button
        type="button"
        class="btn btn-ghost btn-xs"
        data-testid="editor-tool-close"
        @click="emit('close')"
      >
        {{ t('editor.tools.close') }}
      </button>
    </div>

    <p v-if="loading" class="text-base-content/70 text-xs" role="status">
      {{ t('editor.tools.loading') }}
    </p>
    <p v-else-if="failed" class="text-error text-xs" role="alert" data-testid="editor-tool-failed">
      {{ t('editor.tools.loadFailed') }}
    </p>
    <p v-else class="text-base-content/70 text-xs" data-testid="editor-tool-count">
      {{ t('editor.tools.results', { count }) }}
    </p>

    <div class="flex max-h-96 flex-col gap-1 overflow-auto" data-testid="editor-tool-groups">
      <details
        v-for="group in groups"
        :key="group.name"
        class="border-base-300 rounded border"
        :open="searching || group.tools.some((tool) => tool.name === current)"
        :data-testid="`editor-tool-group-${group.name}`"
      >
        <summary class="cursor-pointer px-2 py-1 text-sm font-semibold">
          {{ group.name }}
          <span class="text-base-content/60 font-normal">({{ group.tools.length }})</span>
        </summary>
        <ul class="flex flex-col">
          <li v-for="tool in group.tools" :key="tool.name">
            <button
              type="button"
              class="hover:bg-base-200 flex w-full flex-col items-start gap-0.5 px-2 py-1 text-start"
              :aria-current="tool.name === current"
              :data-testid="`editor-tool-${tool.name}`"
              @click="emit('choose', tool)"
            >
              <span class="flex flex-wrap items-center gap-1 text-sm">
                {{ tool.title }}
                <span
                  class="badge badge-xs"
                  :class="tool.kindId === toolKind.write ? 'badge-warning' : 'badge-info'"
                  :data-testid="`editor-tool-kind-${tool.name}`"
                >
                  {{
                    tool.kindId === toolKind.write
                      ? t('editor.tools.write')
                      : t('editor.tools.read')
                  }}
                </span>
              </span>
              <span class="text-base-content/70 text-xs">{{ tool.description }}</span>
              <span class="text-base-content/60 text-xs">{{ permissionText(tool) }}</span>
            </button>
          </li>
        </ul>
      </details>

      <p v-if="!loading && !failed && count === 0" class="text-sm" data-testid="editor-tool-none">
        {{ t('editor.tools.nothing') }}
      </p>

      <details
        class="border-base-300 rounded border"
        :open="searching"
        :data-testid="`editor-tool-group-${agentGroup}`"
      >
        <summary class="cursor-pointer px-2 py-1 text-sm font-semibold">{{ agentGroup }}</summary>
        <button
          type="button"
          class="hover:bg-base-200 flex w-full flex-col items-start gap-0.5 px-2 py-1 text-start"
          data-testid="editor-tool-agent"
          @click="emit('agent')"
        >
          <span class="text-sm">{{ t('editor.tools.agentTitle') }}</span>
          <span class="text-base-content/70 text-xs">{{ t('editor.tools.agentHint') }}</span>
        </button>
      </details>
    </div>
  </section>
</template>
