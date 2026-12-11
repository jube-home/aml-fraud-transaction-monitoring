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
import type { CardParameter } from '../datasource/types'
import DashboardTile from './DashboardTile.vue'
import { gridStyle } from './state'
import type { TileDefinition, VisualisationRegistry } from './types'

defineProps<{
  registry: VisualisationRegistry
  tiles: TileDefinition[]
  parameters: CardParameter[]
  generation: number
  contextId?: number
}>()
</script>

<template>
  <div class="@container/dash flex min-w-0 flex-col gap-3">
    <div
      class="grid grid-flow-dense grid-cols-1 gap-3 @2xl/dash:grid-cols-(--dash-columns) @2xl/dash:auto-rows-[minmax(var(--dash-rows),auto)]"
      :style="gridStyle(registry)"
      data-testid="dashboard-tiles"
    >
      <DashboardTile
        v-for="tile in tiles"
        :key="tile.id"
        :registry="registry"
        :tile="tile"
        :parameters="parameters"
        :generation="generation"
        :context-id="contextId"
      />
    </div>
  </div>
</template>
