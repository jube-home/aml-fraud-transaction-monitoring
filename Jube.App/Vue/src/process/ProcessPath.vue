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
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { Check, ChevronDown, ChevronRight, Circle, CircleDot } from 'lucide-vue-next'
import type { ElementDetail } from './diagramExplain'
import { renderMessage } from './diagramText'
import type { PathStep } from './processPath'
import { plainState } from './pathText'

const props = defineProps<{ steps: PathStep[]; details?: Record<string, ElementDetail> }>()

const { t, locale } = useI18n()

const chosen = ref<string | null>(null)
const fallback = computed(() => props.steps.find((step) => step.state === 'current')?.id ?? null)
const selected = computed(() => chosen.value ?? fallback.value)

function choose(id: string): void {
  chosen.value = selected.value === id ? '' : id
}

function label(step: PathStep): string {
  return step.kind === 'end' && step.state !== 'current'
    ? t('caseProcess.endsAs', { name: step.name })
    : step.name
}
</script>

<template>
  <ol
    class="flex min-w-0 flex-col"
    data-testid="case-process-path"
    :aria-label="t('caseProcess.pathTitle')"
  >
    <li
      v-for="step in steps"
      :key="step.id"
      class="flex min-w-0 flex-col"
      :data-testid="`case-process-step-${step.id}`"
      :data-state="step.state"
    >
      <button
        type="button"
        class="flex min-w-0 items-start gap-2 rounded px-1 py-1 text-start text-sm hover:bg-base-200"
        :aria-expanded="selected === step.id"
        :data-testid="`case-process-step-button-${step.id}`"
        @click="choose(step.id)"
      >
        <Check
          v-if="step.state === 'done'"
          class="text-success mt-0.5 size-4 shrink-0"
          aria-hidden="true"
        />
        <CircleDot
          v-else-if="step.state === 'current'"
          class="text-info mt-0.5 size-4 shrink-0"
          aria-hidden="true"
        />
        <Circle v-else class="text-base-content/40 mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span class="flex min-w-0 flex-1 flex-col">
          <span
            class="flex flex-wrap items-center gap-2"
            :class="
              step.state === 'current'
                ? 'font-semibold'
                : step.state === 'next'
                  ? 'text-base-content/70'
                  : ''
            "
          >
            <span>{{ label(step) }}</span>
            <span v-if="step.state === 'current'" class="badge badge-info badge-sm">{{
              t('caseProcess.now')
            }}</span>
            <span v-else-if="step.state === 'next'" class="text-base-content/60 text-xs">{{
              t('caseProcess.next')
            }}</span>
            <span v-if="step.kind === 'automatic'" class="text-base-content/60 text-xs">{{
              t('caseProcess.automatic')
            }}</span>
          </span>
          <span
            v-if="step.state !== 'next' && plainState(t, details?.[step.id], locale) !== ''"
            class="text-base-content/70 text-xs"
            :data-testid="`case-process-step-state-${step.id}`"
          >
            {{ plainState(t, details?.[step.id], locale) }}
          </span>
        </span>
        <component
          :is="selected === step.id ? ChevronDown : ChevronRight"
          class="text-base-content/50 mt-0.5 size-4 shrink-0"
          aria-hidden="true"
        />
      </button>
      <div
        v-if="selected === step.id"
        class="border-base-300 ms-3 flex min-w-0 flex-col gap-1 border-s-2 ps-4 pb-2 text-sm"
        :data-testid="`case-process-step-explanation-${step.id}`"
      >
        <p
          v-if="step.documentation"
          class="whitespace-pre-line"
          data-testid="case-process-step-documentation"
        >
          {{ step.documentation }}
        </p>
        <p v-else class="text-base-content/60 text-xs" data-testid="case-process-step-fallback">
          {{ renderMessage(t, step.explanation.kind) }}
        </p>
        <p v-if="step.explanation.who" class="text-base-content/70 text-xs">
          {{ renderMessage(t, step.explanation.who) }}
        </p>
        <p v-if="step.explanation.due" class="text-base-content/70 text-xs">
          {{ renderMessage(t, step.explanation.due) }}
        </p>
      </div>
      <ul
        v-if="step.kind === 'decision' && step.branches.length > 0 && step.state !== 'done'"
        class="text-base-content/70 ms-3 list-disc ps-8 text-xs"
        :data-testid="`case-process-branches-${step.id}`"
      >
        <li v-for="(branch, index) in step.branches" :key="index">
          {{
            branch.flow
              ? t('processDiagram.nextFlow', { flow: branch.flow, target: branch.target })
              : branch.target
          }}
        </li>
      </ul>
    </li>
  </ol>
</template>
