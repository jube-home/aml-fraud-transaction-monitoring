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
import { useBeatActionsHost } from '../story/beatActions'

const host = useBeatActionsHost()
const inBeat = host !== undefined
const target = computed(() => host?.value ?? null)
</script>

<template>
  <Teleport v-if="target" key="header" :to="target">
    <slot />
  </Teleport>
  <div
    v-else-if="!inBeat"
    key="inline"
    class="ms-auto flex flex-wrap items-center gap-2"
    data-testid="beat-actions-inline"
  >
    <slot />
  </div>
</template>
