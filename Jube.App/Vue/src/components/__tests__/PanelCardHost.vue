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
import PanelCard from '../PanelCard.vue'

defineProps<{
  title: string
  step?: number
  flush?: boolean
  compact?: boolean
  bodyless?: boolean
  hint?: string
  fill?: boolean
  level?: 2 | 3
  icon?: boolean
  actions?: boolean
}>()

const iconText = 'i'
const actionText = 'Act'
const body = 'Body'
</script>

<template>
  <PanelCard
    :title="title"
    :step="step"
    :flush="flush"
    :compact="compact"
    :bodyless="bodyless"
    :hint="hint"
    :fill="fill"
    :level="level"
  >
    <template v-if="icon" #icon
    ><span data-testid="panel-icon">{{ iconText }}</span></template
    >
    <template v-if="actions" #actions
    >
      <button type="button" data-testid="panel-action">{{ actionText }}</button>
    </template
    >
    <p data-testid="panel-body">{{ body }}</p>
  </PanelCard>
</template>
