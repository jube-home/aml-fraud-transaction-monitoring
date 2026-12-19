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
import { useI18n } from 'vue-i18n'
import {
  effortClass,
  isQuiet,
  levelClass,
  measureClass,
  measurePercent,
  meterClass,
  meterValue,
  reasonText,
  visibleMeters,
  type TurnHealth,
} from './turnHealth'

const props = defineProps<{ health: TurnHealth }>()

const { t } = useI18n()

const meters = computed(() => visibleMeters(props.health))
const measures = computed(() => props.health.measures ?? [])
const worse = computed(
  () =>
    props.health.peakLevel !== props.health.level ||
    props.health.peakEffort !== props.health.effort,
)
</script>

<template>
  <div class="flex min-w-0 flex-col gap-2 text-sm" data-testid="turn-health-panel">
    <div class="flex flex-wrap items-center gap-1">
      <span
        class="badge badge-sm whitespace-nowrap"
        :class="levelClass(props.health.level)"
        data-testid="turn-health-level"
      >
        {{ t(`turnHealth.levels.${props.health.level}`) }}
      </span>
      <span
        class="badge badge-sm whitespace-nowrap"
        :class="effortClass(props.health.effort)"
        data-testid="turn-health-effort"
      >
        {{ t(`turnHealth.efforts.${props.health.effort}`) }}
      </span>
    </div>

    <p v-if="isQuiet(props.health)" class="text-base-content/70" data-testid="turn-health-quiet">
      {{ t('turnHealth.quiet') }}
    </p>

    <template v-else>
      <p data-testid="turn-health-advice">{{ t(`turnHealth.advice.${props.health.advice}`) }}</p>
      <p class="text-base-content/70 text-xs" data-testid="turn-health-countermeasures">
        {{ t('turnHealth.countermeasures') }}
      </p>

      <ul class="flex flex-col gap-1" data-testid="turn-health-reasons">
        <li
          v-for="(reason, index) in props.health.reasons"
          :key="index"
          class="flex items-start gap-2"
        >
          <span
            class="badge badge-xs mt-1 shrink-0"
            :class="levelClass(reason.severity)"
            aria-hidden="true"
          ></span>
          <span>{{ reasonText(t, reason) }}</span>
        </li>
      </ul>
    </template>

    <p v-if="worse" class="text-base-content/70 text-xs" data-testid="turn-health-peak">
      {{
        t('turnHealth.peak', {
          level: t(`turnHealth.levels.${props.health.peakLevel}`),
          effort: t(`turnHealth.efforts.${props.health.peakEffort}`),
        })
      }}
    </p>

    <ul
      v-if="meters.length > 0"
      class="flex flex-col gap-1"
      data-testid="turn-health-meters"
      :aria-label="t('turnHealth.metersTitle')"
    >
      <li v-for="meter in meters" :key="meter.key" class="flex flex-col gap-0.5">
        <div class="flex justify-between gap-2 text-xs">
          <span>{{ t(`turnHealth.meters.${meter.key}`) }}</span>
          <span class="font-mono tabular-nums">{{ meterValue(meter) }}</span>
        </div>
        <progress
          class="progress h-1.5 w-full"
          :class="meterClass(meter.percent)"
          :value="Math.min(meter.percent, 100)"
          max="100"
          :aria-label="t(`turnHealth.meters.${meter.key}`)"
        ></progress>
      </li>
    </ul>

    <div v-if="measures.length > 0" class="flex flex-col gap-1" data-testid="turn-health-measures">
      <h3 class="text-xs heading-title">{{ t('turnHealth.measuresTitle') }}</h3>
      <ul class="flex flex-col gap-1" :aria-label="t('turnHealth.measuresTitle')">
        <li v-for="measure in measures" :key="measure.code" class="flex flex-col gap-0.5">
          <div class="flex justify-between gap-2 text-xs">
            <span>{{ t(`turnHealth.measures.${measure.code}`) }}</span>
            <span
              class="font-mono tabular-nums"
              :data-testid="`turn-health-measure-${measure.code}`"
            >
              {{
                t('turnHealth.measureValue', {
                  value: measure.value.toLocaleString('en-US'),
                  heavy: measure.heavy.toLocaleString('en-US'),
                })
              }}
            </span>
          </div>
          <progress
            class="progress h-1.5 w-full"
            :class="measureClass(measure.grade)"
            :value="measurePercent(measure)"
            max="100"
            :aria-label="t(`turnHealth.measures.${measure.code}`)"
          ></progress>
        </li>
      </ul>
    </div>
  </div>
</template>
