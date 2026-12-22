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
import { ShieldAlert } from 'lucide-vue-next'
import PanelCard from './PanelCard.vue'

defineProps<{
  label: string
  notice: string
  parameters: string[]
  hint?: string
}>()
</script>

<template>
  <PanelCard :title="label" :hint="hint" compact>
    <template #actions>
      <div class="ms-auto flex flex-wrap items-center gap-2">
        <slot name="actions" />
      </div>
    </template>
    <p
      role="note"
      class="alert alert-warning alert-soft text-xs"
      data-testid="case-sql-author-access"
    >
      <ShieldAlert aria-hidden="true" class="size-4 shrink-0" />
      <span>{{ notice }}</span>
    </p>
    <ul v-if="parameters.length > 0" class="flex flex-wrap gap-2" data-testid="sql-parameters">
      <li v-for="parameter in parameters" :key="parameter">
        <kbd class="kbd kbd-sm font-mono" dir="ltr">{{ parameter }}</kbd>
      </li>
    </ul>
    <slot />
    <slot name="result" />
  </PanelCard>
</template>
