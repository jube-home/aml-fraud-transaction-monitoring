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
import { computed, onBeforeUnmount, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { ListChecks } from 'lucide-vue-next'
import { currentStep, doneCount, secondsOn, stepClass, type PlanTiming } from './planTracker'
import { planMarks } from './render'
import type { PlanStepStatus, PlanView } from './types'

const props = defineProps<{ plan: PlanView; timing: PlanTiming; running: boolean }>()

const { t } = useI18n()
const popId = `plan-tracker-${useId()}`
const anchor = computed(() => `anchor-name: --${popId}`)
const position = computed(() => `position-anchor: --${popId}`)
const at = ref(Date.now())

let timer: ReturnType<typeof setInterval> | undefined

watch(
  () => props.running,
  (running) => {
    clearInterval(timer)
    at.value = Date.now()

    if (running)
      timer = setInterval(() => {
        at.value = Date.now()
      }, 1000)
  },
  { immediate: true },
)

onBeforeUnmount(() => clearInterval(timer))

const done = computed(() => doneCount(props.plan))
const total = computed(() => props.plan.steps.length)
const current = computed(() => currentStep(props.plan))

const statusKeys: Record<PlanStepStatus, string> = {
  pending: 'askJooby.planPending',
  in_progress: 'askJooby.planInProgress',
  done: 'askJooby.planDone',
  blocked: 'askJooby.planBlocked',
  skipped: 'askJooby.planSkipped',
  returned: 'askJooby.planReturned',
}

const headline = computed(() =>
  current.value
    ? t('askJooby.planStep', { current: current.value.number, total: total.value })
    : t('askJooby.planProgress', { done: done.value, total: total.value }),
)

function time(step: number): string {
  const seconds = secondsOn(props.timing, step, props.running ? at.value : null)

  return seconds === null ? '' : t('askJooby.elapsed', { seconds })
}
</script>

<template>
  <div class="min-w-0">
    <button
      type="button"
      class="btn btn-ghost btn-xs w-full min-w-0 flex-nowrap justify-start gap-2 px-1"
      :popovertarget="popId"
      :style="anchor"
      :aria-label="t('askJooby.planTrackerLabel', { progress: headline })"
      data-testid="plan-tracker"
    >
      <ListChecks aria-hidden="true" class="size-3.5 shrink-0" />
      <span class="badge badge-sm font-mono whitespace-nowrap tabular-nums">{{ headline }}</span>
      <span v-if="current" class="hidden min-w-0 truncate text-xs @sm:inline" dir="auto">{{
        current.step
      }}</span>
      <progress
        class="progress hidden w-12 shrink-0 @sm:block"
        :value="done"
        :max="total"
        aria-hidden="true"
      ></progress>
    </button>
    <span class="sr-only" role="status" aria-live="polite">{{ headline }} {{ current?.step }}</span>

    <div
      :id="popId"
      popover
      class="dropdown dropdown-top z-50 mb-2 max-h-96 w-96 max-w-[90vw] overflow-y-auto rounded-box border border-base-300 bg-base-100 p-3 text-start text-sm text-base-content shadow-md"
      :style="position"
      data-testid="plan-tracker-popover"
    >
      <div class="flex flex-col gap-3">
        <div class="flex flex-wrap items-center gap-2">
          <h2 class="font-semibold">{{ t('askJooby.planTitle') }}</h2>
          <span class="badge badge-ghost badge-sm">{{
            t('askJooby.planProgress', { done, total })
          }}</span>
          <span class="badge badge-ghost badge-sm">{{
            t('askJooby.planRevision', { revision: props.plan.revision })
          }}</span>
          <span v-if="props.plan.auto" class="badge badge-ghost badge-sm">{{
            t('askJooby.planAuto')
          }}</span>
        </div>
        <ul class="steps steps-vertical w-full">
          <li
            v-for="step in props.plan.steps"
            :key="step.number"
            :class="stepClass(step.status)"
            :data-content="planMarks[step.status]"
            :aria-current="step.number === props.plan.current ? 'step' : undefined"
          >
            <div class="min-w-0 py-1 text-start">
              <p dir="auto" :class="{ 'font-semibold': step.number === props.plan.current }">
                {{ step.step }}
              </p>
              <span class="sr-only">{{ t(statusKeys[step.status]) }}</span>
              <span v-if="step.specialist" class="badge badge-ghost badge-sm me-1">{{
                step.specialist
              }}</span>
              <span v-if="time(step.number)" class="badge badge-ghost badge-sm font-mono">{{
                time(step.number)
              }}</span>
              <p
                v-if="step.number === props.plan.current && step.check"
                class="text-xs text-base-content/70"
                dir="auto"
              >
                {{ t('askJooby.planCheck', { check: step.check }) }}
              </p>
            </div>
          </li>
        </ul>
        <p v-if="props.plan.reason" class="text-xs text-base-content/70" dir="auto">
          {{ t('askJooby.planReason', { reason: props.plan.reason }) }}
        </p>
      </div>
    </div>
  </div>
</template>
