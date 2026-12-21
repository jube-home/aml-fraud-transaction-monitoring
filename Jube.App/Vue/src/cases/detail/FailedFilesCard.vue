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
import PanelCard from '../../components/PanelCard.vue'
import type { FailedFile } from './attachFiles'

defineProps<{ title: string; failed: FailedFile[]; prefix: string }>()
</script>

<template>
  <PanelCard compact class="min-w-0" :title="title" :data-testid="`${prefix}-partial`">
    <ul class="flex flex-col gap-2 text-sm">
      <li
        v-for="entry in failed"
        :key="entry.file.name"
        class="flex min-w-0 flex-col"
        :data-testid="`${prefix}-failed-file`"
      >
        <span class="break-all font-medium">{{ entry.file.name }}</span>
        <span class="text-error">{{ entry.reason }}</span>
      </li>
    </ul>
  </PanelCard>
</template>
