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
import { computed, ref, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import { Gauge, Send, Square } from 'lucide-vue-next'
import type { JoobyController } from './controller'
import TurnHealthPanel from './TurnHealthPanel.vue'
import { effortClass, isQuiet, levelClass } from './turnHealth'

const props = defineProps<{ controller: JoobyController }>()

const { t } = useI18n()
const state = props.controller.state
const popId = `turn-health-${useId()}`
const anchor = computed(() => `anchor-name: --${popId}`)
const position = computed(() => `position-anchor: --${popId}`)
const guidance = ref('')

const health = computed(() => state.health)
const visible = computed(() => health.value !== null && !isQuiet(health.value))

function sendGuidance(): void {
  const text = guidance.value.trim()

  if (text === '') return

  guidance.value = ''
  void props.controller.send(text, false)
}
</script>

<template>
  <div v-if="visible && health" class="flex flex-wrap items-center gap-2" data-testid="turn-health">
    <button
      type="button"
      class="btn btn-ghost btn-xs gap-1 px-1"
      :popovertarget="popId"
      :style="anchor"
      :aria-label="t('turnHealth.chipLabel')"
      data-testid="turn-health-chip"
    >
      <Gauge aria-hidden="true" class="size-3.5" />
      <span class="badge badge-sm badge-soft whitespace-nowrap" :class="levelClass(health.level)">{{
        t(`turnHealth.levels.${health.level}`)
      }}</span>
      <span
        v-if="health.effort !== 'Proportionate'"
        class="badge badge-sm whitespace-nowrap"
        :class="effortClass(health.effort)"
      >
        {{ t(`turnHealth.efforts.${health.effort}`) }}
      </span>
    </button>
    <span class="sr-only" role="status" aria-live="polite">{{
      t(`turnHealth.levels.${health.level}`)
    }}</span>

    <div
      :id="popId"
      popover
      class="dropdown dropdown-top z-50 mb-2 w-80 max-w-[90vw] rounded-box border border-base-300 bg-base-100 p-3 text-start text-sm text-base-content shadow-md"
      :style="position"
      data-testid="turn-health-popover"
    >
      <div class="flex flex-col gap-3">
        <h2 class="font-semibold">{{ t('turnHealth.title') }}</h2>
        <TurnHealthPanel :health="health" />
        <p class="text-base-content/70 text-xs">{{ t('turnHealth.observeOnly') }}</p>

        <div v-if="state.busy" class="flex flex-col gap-2 border-t border-base-300 pt-2">
          <button
            type="button"
            class="btn btn-sm self-start"
            :disabled="!state.allowStop"
            data-testid="turn-health-stop"
            @click="props.controller.stop()"
          >
            <Square aria-hidden="true" class="size-4" />
            {{ state.stopping ? t('askJooby.forceStop') : t('askJooby.stop') }}
          </button>
          <form class="flex items-center gap-2" @submit.prevent="sendGuidance">
            <input
              v-model="guidance"
              type="text"
              class="input input-sm min-w-0 flex-1"
              maxlength="2000"
              :aria-label="t('turnHealth.steerLabel')"
              :placeholder="t('turnHealth.steerPlaceholder')"
              data-testid="turn-health-steer-text"
            />
            <button
              type="submit"
              class="btn btn-sm"
              :disabled="guidance.trim() === ''"
              data-testid="turn-health-steer"
            >
              <Send aria-hidden="true" class="size-4" />
              {{ t('turnHealth.steer') }}
            </button>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>
