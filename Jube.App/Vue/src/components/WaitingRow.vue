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
import {useI18n} from 'vue-i18n'
import {formatWhen} from '../process/instanceApi'

defineProps<{
  rowId: string
  text: string
  title?: string | null
  overdue: boolean
  dueDate: string | null
  heldBy?: string | null
  prefix?: string
}>()

const {t, locale} = useI18n()
</script>

<template>
  <li class="flex flex-wrap items-center gap-x-4 gap-y-1 py-2 first:pt-0 last:pb-0"
      :data-testid="`${prefix ?? 'needs-action'}-${rowId}`">
    <span class="min-w-0 flex-1 text-sm">
      <strong v-if="title" class="block font-semibold" :data-testid="`${prefix ?? 'needs-action'}-title-${rowId}`">{{ title }}</strong>
      {{ text }}
    </span>
    <slot/>
    <span v-if="overdue" class="badge badge-error badge-sm"
          :data-testid="`${prefix ?? 'needs-action'}-overdue-${rowId}`">{{ t('cases.needsAction.overdue') }}</span>
    <span v-if="dueDate !== null" class="font-mono text-xs text-base-content/70"
          :data-testid="`${prefix ?? 'needs-action'}-due-${rowId}`">
      {{ t('cases.needsAction.due', {when: formatWhen(dueDate, locale)}) }}
    </span>
    <span v-if="heldBy" class="text-xs text-base-content/70"
          :data-testid="`${prefix ?? 'needs-action'}-held-${rowId}`">
      {{ t('cases.needsAction.heldBy', {name: heldBy}) }}
    </span>
  </li>
</template>
