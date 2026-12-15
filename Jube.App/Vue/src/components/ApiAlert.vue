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
import { Info, ShieldAlert, TriangleAlert } from 'lucide-vue-next'

const props = withDefaults(defineProps<{ kind?: 'error' | 'denied' | 'warning' | 'info' }>(), {
  kind: 'error',
})

const note = computed(() => props.kind === 'info')
</script>

<template>
  <div
    :role="note ? 'note' : 'alert'"
    class="alert"
    :class="{
      'alert-error': kind === 'error' || kind === 'denied',
      'alert-warning': kind === 'warning',
      'alert-soft alert-info': kind === 'info',
    }"
  >
    <ShieldAlert v-if="kind === 'denied'" class="size-5" aria-hidden="true" />
    <Info v-else-if="kind === 'info'" class="size-5" aria-hidden="true" />
    <TriangleAlert v-else class="size-5" aria-hidden="true" />
    <span class="min-w-0"><slot /></span>
  </div>
</template>
