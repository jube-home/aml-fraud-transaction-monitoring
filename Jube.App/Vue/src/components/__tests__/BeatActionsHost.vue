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
import BeatActions from '../BeatActions.vue'
import StoryBeat from '../StoryBeat.vue'

defineProps<{ inBeat: boolean }>()

const title = 'Dashboard'
const label = 'Edit'
</script>

<template>
  <ol v-if="inBeat" key="beat">
    <StoryBeat id="dashboard" :title="title" :working="true">
      <div data-testid="beat-body-probe">
        <BeatActions>
          <button type="button" data-testid="probe-action">{{ label }}</button>
        </BeatActions>
      </div>
    </StoryBeat>
  </ol>
  <div v-else key="plain" data-testid="plain-probe">
    <BeatActions>
      <button type="button" data-testid="probe-action">{{ label }}</button>
    </BeatActions>
  </div>
</template>
