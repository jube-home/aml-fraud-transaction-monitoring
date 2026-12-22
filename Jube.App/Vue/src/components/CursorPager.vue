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
import { useI18n } from 'vue-i18n'
import { ChevronLeft, ChevronRight, ChevronsLeft } from 'lucide-vue-next'

defineProps<{
  label: string
  page: number
  hasNext: boolean
  previousLabel: string
  nextLabel: string
  testid: string
  standalone?: boolean
}>()

const emit = defineEmits<{ first: []; previous: []; next: [] }>()

const { t } = useI18n()
</script>

<template>
  <nav
    :aria-label="`${t('grid.pager.navigation')}: ${label}`"
    class="flex flex-wrap items-center justify-end gap-3 border border-base-300 bg-base-200 px-3 py-2 text-sm"
    :class="standalone ? 'rounded-box' : 'rounded-b-box border-t-0'"
    :data-testid="`${testid}-pager`"
  >
    <div class="join">
      <button
        type="button"
        class="btn btn-xs btn-square join-item border-base-300 bg-base-100"
        :aria-label="t('grid.pager.first')"
        :disabled="page <= 1"
        :data-testid="`${testid}-first`"
        @click="emit('first')"
      >
        <ChevronsLeft aria-hidden="true" class="size-4 rtl:rotate-180" />
      </button>
      <button
        type="button"
        class="btn btn-xs btn-square join-item border-base-300 bg-base-100"
        :aria-label="previousLabel"
        :title="previousLabel"
        :disabled="page <= 1"
        :data-testid="`${testid}-newer`"
        @click="emit('previous')"
      >
        <ChevronLeft aria-hidden="true" class="size-4 rtl:rotate-180" />
      </button>
      <span
        class="join-item flex items-center border border-base-300 bg-base-100 px-3 font-mono text-xs tabular-nums"
        role="status"
        :data-testid="`${testid}-page-number`"
      >
        {{ t('grid.pager.pageNumber', { page }) }}
      </span>
      <button
        type="button"
        class="btn btn-xs btn-square join-item border-base-300 bg-base-100"
        :aria-label="nextLabel"
        :title="nextLabel"
        :disabled="!hasNext"
        :data-testid="`${testid}-older`"
        @click="emit('next')"
      >
        <ChevronRight aria-hidden="true" class="size-4 rtl:rotate-180" />
      </button>
    </div>
  </nav>
</template>
