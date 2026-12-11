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
import { Search } from 'lucide-vue-next'
import PanelCard from './PanelCard.vue'

const props = defineProps<{
  title: string
  submitLabel: string
  submitTestid: string
  formTestid: string
  busy?: boolean
  disabled?: boolean
  disabledReason?: string
}>()

const emit = defineEmits<{ search: [] }>()

function submit(): void {
  if (!props.disabled && !props.busy) emit('search')
}
</script>

<template>
  <PanelCard :title="title" :level="2">
    <template #icon>
      <Search class="size-4" />
    </template>
    <form class="flex min-w-0 flex-col gap-4" :data-testid="formTestid" @submit.prevent="submit">
      <fieldset class="fieldset grid min-w-0 gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <slot />
      </fieldset>
      <div class="flex flex-wrap justify-end gap-2" data-testid="search-actions">
        <slot name="secondary" />
        <span class="inline-flex" :title="disabled ? disabledReason : undefined">
          <button
            type="submit"
            class="btn btn-sm btn-primary"
            :disabled="disabled || busy"
            :data-testid="submitTestid"
          >
            <span v-if="busy" key="busy" class="loading loading-spinner loading-xs"></span>
            {{ submitLabel }}
          </button>
        </span>
      </div>
      <slot name="result" />
    </form>
  </PanelCard>
</template>
