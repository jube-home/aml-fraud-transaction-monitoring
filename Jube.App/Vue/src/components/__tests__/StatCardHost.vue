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
import StatCard from '../StatCard.vue'

defineProps<{
  title: string
  valueTestid?: string
  small?: boolean
  help?: string
  more?: boolean
}>()

const value = '42'
const trend = 'trend'
</script>

<template>
  <StatCard :title="title" :value-testid="valueTestid" :small="small" :help="help">
    <span data-testid="stat-value-body">{{ value }}</span>
    <template v-if="more" #more>
      <span data-testid="stat-more">{{ trend }}</span>
    </template>
  </StatCard>
</template>
