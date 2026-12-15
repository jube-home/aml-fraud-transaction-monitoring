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
import { useMutation } from '@tanstack/vue-query'
import { useToasts } from '../../stores/toasts'
import { mapFindings } from './findings'
import {
  cleanPairs,
  dryRunDecisionKind,
  toPairs,
  tryItApi,
  type DryRunResult,
  type Pair,
  type TryItTarget,
} from './tryItApi'
import { toolKind } from '../toolApi'
import type { TryItMarkers } from './tryItMarkers'
import TryItVariables from './TryItVariables.vue'
import type { ModelerHandle } from './useBpmnModeler'

const props = defineProps<{
  handle: ModelerHandle
  markers: TryItMarkers
  target: TryItTarget
}>()

const { t } = useI18n()
const toasts = useToasts()

const variables = ref<Pair[]>([])
const choices = ref<Record<string, string>>({})
const results = ref<Record<string, string>>({})
const failing = ref<string[]>([])
const result = ref<DryRunResult | null>(null)

const needsSave = computed(() => props.target.dirty || props.target.versionId === null)

const run = useMutation({
  mutationFn: async (): Promise<DryRunResult | null> => {
    let versionId = needsSave.value ? null : props.target.versionId

    if (versionId === null) {
      const saved = await props.target.save()

      if (saved === null) return null

      if (saved.versionId === null) return refused(saved.findings)

      versionId = saved.versionId
    }

    return tryItApi.dryRunVersion(versionId, {
      variables: cleanPairs(variables.value),
      choices: toPairs(choices.value),
      results: toPairs(results.value).filter((pair) => pair.value.trim() !== ''),
      failingSteps: failing.value,
    })
  },
  onSuccess: (outcome) => {
    if (outcome === null) {
      toasts.info(t('editor.exportFailed'))

      return
    }

    result.value = outcome

    if (outcome.ran) props.markers.dryRun(outcome)
    else props.markers.clear()
  },
  onError: (error) => toasts.apiError(error),
})

function refused(found: DryRunResult['findings']): DryRunResult {
  return {
    ran: false,
    findings: found,
    completed: false,
    outcome: null,
    outcomeElementId: null,
    problem: null,
    steps: [],
    flowsTaken: [],
    variables: [],
    decisions: [],
    simulated: [],
    unreached: [],
  }
}

const findings = computed(() =>
  result.value === null ? [] : mapFindings(result.value.findings, props.handle.exists),
)

function again(): void {
  if (result.value !== null && !needsSave.value) run.mutate()
}

function choose(id: string, event: Event): void {
  choices.value = { ...choices.value, [id]: (event.target as HTMLSelectElement).value }
  again()
}

function supply(id: string, event: Event): void {
  results.value = { ...results.value, [id]: (event.target as HTMLTextAreaElement).value }
  again()
}

function toggleFailing(id: string): void {
  failing.value = failing.value.includes(id)
    ? failing.value.filter((other) => other !== id)
    : [...failing.value, id]
  again()
}

function show(id: string | null): void {
  if (id !== null) props.handle.focus(id)
}

function accessText(accessId: number): string {
  return accessId === toolKind.read
    ? t('editor.tryIt.reads')
    : accessId === toolKind.write
      ? t('editor.tryIt.writes')
      : t('editor.tryIt.unknownAccess')
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="try-dry">
    <TryItVariables
      v-model="variables"
      testid="try-dry-variables"
      :heading="t('editor.tryIt.startVariables')"
    />

    <div>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="run.isPending.value || (needsSave && target.blocked !== null)"
        :title="
          run.isPending.value
            ? t('editor.tryIt.running')
            : needsSave
              ? (target.blocked ?? undefined)
              : undefined
        "
        data-testid="try-dry-run"
        @click="run.mutate()"
      >
        {{
          run.isPending.value
            ? t('editor.tryIt.running')
            : needsSave
              ? t('editor.tryIt.saveAndRun')
              : result === null
                ? t('editor.tryIt.run')
                : t('editor.tryIt.runAgain')
        }}
      </button>
    </div>

    <template v-if="result !== null">
      <div
        v-if="!result.ran"
        role="alert"
        class="border-error rounded border p-2 text-sm"
        data-testid="try-dry-refused"
      >
        <p class="font-semibold">{{ t('editor.tryIt.refused') }}</p>
        <ul class="flex flex-col gap-1">
          <li v-for="finding in findings" :key="finding.id" class="flex items-start gap-2">
            <span
              class="badge badge-sm"
              :class="finding.isWarning ? 'badge-warning' : 'badge-error'"
            >
              {{ finding.isWarning ? t('editor.warning') : t('editor.error') }}
            </span>
            <button
              v-if="finding.elementId !== null"
              type="button"
              class="link text-start"
              :data-testid="`try-finding-${finding.id}`"
              @click="show(finding.elementId)"
            >
              <code>{{ finding.code }}</code> {{ finding.message }}
            </button>
            <span v-else
              ><code>{{ finding.code }}</code> {{ finding.message }}</span
            >
          </li>
        </ul>
      </div>

      <template v-else>
        <p
          v-if="result.problem !== null"
          role="alert"
          class="alert alert-error alert-soft text-sm"
          data-testid="try-dry-problem"
        >
          <span>{{ t('editor.tryIt.stopped', { message: result.problem.message }) }}</span>
          <button
            v-if="result.problem.elementId !== null"
            type="button"
            class="link"
            data-testid="try-dry-problem-show"
            @click="show(result.problem.elementId)"
          >
            {{ t('editor.tryIt.showOnDiagram') }}
          </button>
        </p>
        <p
          v-else-if="result.outcome !== null"
          class="alert alert-success alert-soft text-sm"
          data-testid="try-dry-outcome"
        >
          {{ t('editor.tryIt.outcome', { name: result.outcome }) }}
        </p>
        <p v-else class="text-sm" data-testid="try-dry-no-outcome">
          {{ t('editor.tryIt.outcomeNone') }}
        </p>

        <section
          v-if="result.decisions.length > 0"
          class="flex flex-col gap-1"
          data-testid="try-dry-decisions"
        >
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.decisions') }}</h3>
          <label
            v-for="decision in result.decisions"
            :key="decision.elementId"
            class="flex flex-col gap-1 text-sm"
          >
            <span>{{
              decision.kindId === dryRunDecisionKind.wait
                ? t('editor.tryIt.decisionWait', { name: decision.name })
                : t('editor.tryIt.decisionTask', { name: decision.name })
            }}</span>
            <select
              class="select select-sm w-full"
              :value="choices[decision.elementId] ?? decision.used"
              :data-testid="`try-decision-${decision.elementId}`"
              @change="choose(decision.elementId, $event)"
            >
              <option v-for="option in decision.options" :key="option.key" :value="option.key">
                {{ option.label }}
              </option>
            </select>
          </label>
        </section>

        <section
          v-if="result.simulated.length > 0"
          class="flex flex-col gap-2"
          data-testid="try-dry-simulated"
        >
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.simulated') }}</h3>
          <p class="text-base-content/70 text-xs">{{ t('editor.tryIt.simulatedHint') }}</p>
          <div
            v-for="step in result.simulated"
            :key="step.elementId"
            class="border-base-300 flex flex-col gap-1 rounded border p-2 text-sm"
            :data-testid="`try-simulated-${step.elementId}`"
          >
            <div class="flex flex-wrap items-center gap-2">
              <button type="button" class="link font-semibold" @click="show(step.elementId)">
                {{ step.name }}
              </button>
              <code>{{ step.target }}</code>
              <span
                class="badge badge-sm"
                :class="step.accessId === toolKind.write ? 'badge-warning' : 'badge-ghost'"
                >{{ accessText(step.accessId) }}</span
              >
            </div>
            <ul v-if="step.arguments.length > 0" class="text-base-content/70 text-xs">
              <li v-for="argument in step.arguments" :key="argument.name">
                <code>{{ argument.name }}</code> {{ '=' }} {{ argument.value }}
              </li>
            </ul>
            <label class="flex flex-col gap-1 text-xs">
              <span>{{ t('editor.tryIt.resultFor', { name: step.name }) }}</span>
              <textarea
                class="textarea textarea-sm w-full font-mono"
                rows="2"
                maxlength="20000"
                :value="results[step.elementId] ?? step.result"
                :data-testid="`try-result-${step.elementId}`"
                @change="supply(step.elementId, $event)"
              ></textarea>
            </label>
            <label class="flex items-center gap-2 text-xs">
              <input
                type="checkbox"
                class="checkbox checkbox-xs"
                :checked="failing.includes(step.elementId)"
                :data-testid="`try-fail-${step.elementId}`"
                @change="toggleFailing(step.elementId)"
              />
              {{ t('editor.tryIt.makeFail', { name: step.name }) }}
            </label>
          </div>
        </section>

        <section class="flex flex-col gap-1" data-testid="try-dry-path">
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.path') }}</h3>
          <ol class="flex list-decimal flex-col gap-1 ps-5 text-sm">
            <li v-for="step in result.steps" :key="step.sequence">
              <button
                type="button"
                class="link text-start"
                :data-testid="`try-step-${step.sequence}`"
                @click="show(step.elementId)"
              >
                {{ step.sentence }}
              </button>
            </li>
          </ol>
        </section>

        <section
          v-if="result.variables.length > 0"
          class="flex flex-col gap-1"
          data-testid="try-dry-variables-end"
        >
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.finalVariables') }}</h3>
          <ul class="text-xs">
            <li v-for="variable in result.variables" :key="variable.name">
              <code>{{ variable.name }}</code> {{ '=' }} {{ variable.value }}
            </li>
          </ul>
        </section>

        <section class="flex flex-col gap-1" data-testid="try-dry-unreached">
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.unreached') }}</h3>
          <p v-if="result.unreached.length === 0" class="text-sm">
            {{ t('editor.tryIt.unreachedNone') }}
          </p>
          <ul v-else class="flex flex-wrap gap-1">
            <li v-for="item in result.unreached" :key="item.elementId">
              <button type="button" class="badge badge-ghost" @click="show(item.elementId)">
                {{ item.name }}
              </button>
            </li>
          </ul>
        </section>
      </template>
    </template>
  </div>
</template>
