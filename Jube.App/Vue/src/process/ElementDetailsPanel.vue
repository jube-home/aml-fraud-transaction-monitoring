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
import { useI18n } from 'vue-i18n'
import { X } from 'lucide-vue-next'
import type { ElementDetail, Explanation } from './diagramExplain'
import { renderMessage, stateBadge, stateLine } from './diagramText'

defineProps<{ title: string; explanation: Explanation; detail?: ElementDetail }>()

const emit = defineEmits<{ close: [] }>()

const { t, locale } = useI18n()
</script>

<template>
  <section
    tabindex="-1"
    role="region"
    :aria-label="t('processDiagram.panelLabel', { name: title })"
    class="card border-base-300 bg-base-100 min-w-0 rounded-box border"
    data-testid="element-details"
    @keydown.esc.stop="emit('close')"
  >
    <div class="card-body gap-2 p-3">
      <div class="flex items-start justify-between gap-2">
        <h3 class="heading-title text-sm" data-testid="element-details-title">{{ title }}</h3>
        <button
          type="button"
          class="btn btn-ghost btn-xs btn-square"
          :aria-label="t('processDiagram.close')"
          data-testid="element-details-close"
          @click="emit('close')"
        >
          <X class="size-4" aria-hidden="true" />
        </button>
      </div>

      <p class="text-sm" data-testid="element-details-kind">
        {{ renderMessage(t, explanation.kind) }}
      </p>

      <p
        v-if="explanation.who"
        class="text-base-content/70 text-xs"
        data-testid="element-details-who"
      >
        {{ renderMessage(t, explanation.who) }}
      </p>
      <p
        v-if="explanation.due"
        class="text-base-content/70 text-xs"
        data-testid="element-details-due"
      >
        {{ renderMessage(t, explanation.due) }}
      </p>

      <div
        v-if="detail?.instruction || explanation.instruction"
        class="rounded-box bg-base-200 p-2"
        data-testid="element-details-instruction"
      >
        <h4 class="text-xs font-semibold text-secondary">{{ t('processDiagram.whatToDo') }}</h4>
        <p class="text-sm font-medium whitespace-pre-line">
          {{ detail?.instruction || explanation.instruction }}
        </p>
      </div>

      <div v-if="detail" class="flex flex-col gap-1" data-testid="element-details-state">
        <h4 class="text-xs font-semibold text-secondary">{{ t('processDiagram.stateTitle') }}</h4>
        <p class="flex flex-wrap items-center gap-2 text-sm">
          <span
            class="badge badge-sm h-auto py-0.5 text-start whitespace-normal"
            :class="stateBadge[detail.state]"
            >{{ stateLine(t, detail, locale) }}</span
          >
          <span
            v-if="detail.overdue && detail.state === 'waiting'"
            class="badge badge-error badge-sm"
            data-testid="element-details-overdue"
            >{{ t('processDiagram.states.overdue') }}</span
          >
        </p>
        <p
          v-if="detail.attempts"
          class="text-base-content/70 text-xs"
          data-testid="element-details-attempts"
        >
          {{ t('processDiagram.attempts', { count: detail.attempts }) }}
        </p>
        <p
          v-if="detail.stepStatus"
          class="text-base-content/70 text-xs"
          data-testid="element-details-outcome"
        >
          {{
            t('processDiagram.outcome', {
              outcome:
                t(`processInstances.stepStatuses.${detail.stepStatus}`) +
                (detail.errorCode ? ` (${detail.errorCode})` : ''),
            })
          }}
        </p>
      </div>

      <div
        v-if="explanation.next.length > 0"
        class="flex flex-col gap-1"
        data-testid="element-details-next"
      >
        <h4 class="text-xs font-semibold text-secondary">{{ t('processDiagram.nextTitle') }}</h4>
        <ul class="list-disc ps-5 text-sm">
          <li v-for="(step, index) in explanation.next" :key="index">
            {{
              step.flow && step.target
                ? t('processDiagram.nextFlow', { flow: step.flow, target: step.target })
                : (step.target ?? step.flow ?? t('processDiagram.nextUnnamed'))
            }}
          </li>
        </ul>
      </div>
    </div>
  </section>
</template>
