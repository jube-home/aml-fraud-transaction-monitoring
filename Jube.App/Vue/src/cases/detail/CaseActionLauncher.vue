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
import type { CaseActionArgs, CaseActionId } from './caseActionTypes'
import DecideTile from './DecideTile.vue'
import { injectCaseActionsWhenProvided } from './useCaseActions'

const props = withDefaults(
  defineProps<{
    action: CaseActionId
    args?: CaseActionArgs
    density?: 'tile' | 'button'
    place?: string
  }>(),
  { args: undefined, density: 'tile', place: 'canvas' },
)

const actions = injectCaseActionsWhenProvided()

const descriptor = computed(() => actions?.actionOf(props.action, props.args))

function launch(): void {
  if (actions !== undefined && descriptor.value !== undefined)
    actions.launch(descriptor.value.id, props.args ?? descriptor.value.args)
}
</script>

<template>
  <template v-if="descriptor">
    <DecideTile
      v-if="density === 'tile' && descriptor.icon"
      key="tile"
      :icon="descriptor.icon"
      :label="descriptor.label"
      :tip="
        descriptor.disabled && descriptor.disabledReason
          ? descriptor.disabledReason
          : descriptor.tip
      "
      :hint="descriptor.state"
      :badge="descriptor.badge"
      :tone="descriptor.tone"
      :disabled="descriptor.disabled"
      :hotkey="descriptor.tileHotkey"
      :testid="descriptor.testid"
      @select="launch()"
    />
    <div
      v-else-if="density === 'button'"
      key="button"
      class="tooltip tooltip-bottom"
      :data-tip="
        descriptor.disabled && descriptor.disabledReason
          ? descriptor.disabledReason
          : descriptor.tip || undefined
      "
    >
      <button
        type="button"
        class="btn btn-sm"
        :class="descriptor.tone === 'error' ? 'text-error' : ''"
        :disabled="descriptor.disabled"
        :data-testid="`case-launch-${descriptor.id}-${place}`"
        @click="launch()"
      >
        <component :is="descriptor.icon" v-if="descriptor.icon" class="size-4" aria-hidden="true" />
        {{ descriptor.label }}
        <span
          v-if="descriptor.badge"
          key="badge"
          class="badge badge-sm badge-warning"
          :data-testid="`case-launch-${descriptor.id}-${place}-badge`"
          >{{ descriptor.badge }}</span
        >
      </button>
    </div>
  </template>
</template>
