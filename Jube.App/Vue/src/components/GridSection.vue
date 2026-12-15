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
import FieldHelp from './FieldHelp.vue'

defineProps<{ title?: string; hint?: string; level?: 2 | 3 }>()
</script>

<template>
  <section class="flex min-w-0 flex-col gap-2">
    <header class="flex flex-wrap items-center gap-2">
      <template v-if="title">
        <h2 v-if="level !== 3" class="heading-title text-sm">{{ title }}</h2>
        <h3 v-else class="heading-title text-sm">{{ title }}</h3>
        <FieldHelp v-if="hint" :label="title" :text="hint" />
      </template>
      <slot name="actions" />
    </header>
    <slot />
  </section>
</template>
