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
import { ChevronDown } from 'lucide-vue-next'

defineProps<{ label: string; busy?: boolean; testid: string }>()

const emit = defineEmits<{ more: [] }>()
</script>

<template>
  <div class="flex justify-center">
    <button
      type="button"
      class="btn btn-sm"
      :disabled="busy"
      :data-testid="testid"
      @click="emit('more')"
    >
      <span v-if="busy" class="loading loading-spinner loading-xs" aria-hidden="true"></span>
      <ChevronDown v-else class="size-4" aria-hidden="true" />
      {{ label }}
    </button>
  </div>
</template>
