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
import VisualisationRecord from './VisualisationRecord.vue'

defineProps<{ path: string; subtitle?: string; testid: string; startNew?: boolean }>()
const emit = defineEmits<{ close: []; created: [guid: string | undefined] }>()
</script>

<template>
  <section class="flex min-w-0 flex-col gap-3" :data-testid="testid">
    <p v-if="subtitle" class="text-xs text-secondary">{{ subtitle }}</p>
    <VisualisationRecord
      :path="path"
      :start-new="startNew"
      @exit="emit('close')"
      @created="emit('created', $event)"
    />
  </section>
</template>
