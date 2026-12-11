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
import { ArrowRight, X } from 'lucide-vue-next'
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery } from '@tanstack/vue-query'
import { useToasts } from '../../stores/toasts'
import { mapFindings } from './findings'
import {
  cleanPairs,
  defaultSample,
  maximumSample,
  scopesKey,
  tryItApi,
  type BacktestResult,
  type BacktestWeight,
  type Pair,
  type TryItTarget,
} from './tryItApi'
import type { TryItMarkers } from './tryItMarkers'
import TryItVariables from './TryItVariables.vue'
import type { ModelerHandle } from './useBpmnModeler'
import TablePort from '../../components/TablePort.vue'

const props = defineProps<{
  handle: ModelerHandle
  markers: TryItMarkers
  target: TryItTarget
}>()

const { t } = useI18n()
const toasts = useToasts()

const scopes = useQuery({
  queryKey: scopesKey,
  queryFn: () => tryItApi.scopes(),
  staleTime: 60_000,
  retry: false,
})

const workflow = ref('')
const status = ref('')
const sample = ref(defaultSample)
const from = ref('')
const to = ref('')
const variables = ref<Pair[]>([])
const weights = ref<BacktestWeight[]>([])
const result = ref<BacktestResult | null>(null)

const workflows = computed(() => (Array.isArray(scopes.data.value) ? scopes.data.value : []))
const statuses = computed(
  () => workflows.value.find((entry) => entry.guid === workflow.value)?.statuses ?? [],
)
const sampleValid = computed(
  () => Number.isInteger(sample.value) && sample.value >= 1 && sample.value <= maximumSample,
)

const personSteps = computed(() => {
  void props.handle.revision.value

  return props.handle.elements.value
    .filter((element) => element.businessObject.$type === 'bpmn:UserTask')
    .map((element) => ({ id: element.id, name: String(element.businessObject.name ?? element.id) }))
})

function dayStart(value: string): string | null {
  return value === '' ? null : new Date(`${value}T00:00:00Z`).toISOString()
}

function dayEnd(value: string): string | null {
  return value === '' ? null : new Date(`${value}T23:59:59Z`).toISOString()
}

const needsSave = computed(() => props.target.dirty || props.target.versionId === null)

function refused(found: BacktestResult['findings']): BacktestResult {
  return {
    ran: false,
    findings: found,
    sampled: 0,
    completed: 0,
    stopped: 0,
    outcomes: [],
    branches: [],
    neverReached: [],
    stoppedCases: [],
  }
}

const run = useMutation({
  mutationFn: async (): Promise<BacktestResult | null> => {
    let versionId = needsSave.value ? null : props.target.versionId

    if (versionId === null) {
      const saved = await props.target.save()

      if (saved === null) return null

      if (saved.versionId === null) return refused(saved.findings)

      versionId = saved.versionId
    }

    return tryItApi.backtestVersion(versionId, {
      caseWorkflowGuid: workflow.value === '' ? null : workflow.value,
      caseWorkflowStatusGuid: status.value === '' ? null : status.value,
      sampleSize: sample.value,
      from: dayStart(from.value),
      to: dayEnd(to.value),
      variables: cleanPairs(variables.value),
      weights: weights.value
        .filter((entry) => entry.elementId !== '' && entry.key.trim() !== '')
        .map((entry) => ({
          ...entry,
          key: entry.key.trim(),
          weight: Math.max(0, Math.trunc(Number(entry.weight)) || 0),
        })),
    })
  },
  onSuccess: (outcome) => {
    if (outcome === null) {
      toasts.info(t('editor.exportFailed'))

      return
    }

    result.value = outcome

    if (outcome.ran) props.markers.backtest(outcome)
    else props.markers.clear()
  },
  onError: (error) => toasts.apiError(error),
})

const findings = computed(() =>
  result.value === null ? [] : mapFindings(result.value.findings, props.handle.exists),
)

function share(count: number, total: number): string {
  return total === 0 ? '0%' : `${Math.round((count / total) * 100)}%`
}

function chooseWorkflow(event: Event): void {
  workflow.value = (event.target as HTMLSelectElement).value
  status.value = ''
}

function addWeight(): void {
  weights.value = [
    ...weights.value,
    { elementId: personSteps.value[0]?.id ?? '', key: '', weight: 1 },
  ]
}

function changeWeight(index: number, patch: Partial<BacktestWeight>): void {
  weights.value = weights.value.map((entry, position) =>
    position === index ? { ...entry, ...patch } : entry,
  )
}

function removeWeight(index: number): void {
  weights.value = weights.value.filter((_, position) => position !== index)
}

function show(id: string | null): void {
  if (id !== null) props.handle.focus(id)
}

function branchTotal(fromElementId: string): number {
  return (result.value?.branches ?? [])
    .filter((branch) => branch.fromElementId === fromElementId)
    .reduce((sum, branch) => sum + branch.count, 0)
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-3" data-testid="try-back">
    <p
      v-if="scopes.isError.value"
      role="alert"
      class="text-error text-sm"
      data-testid="try-back-scopes-failed"
    >
      {{ t('editor.tryIt.scopesFailed') }}
    </p>

    <div class="flex flex-wrap items-end gap-3">
      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.tryIt.workflow') }}</span>
        <select
          class="select select-sm w-56"
          :value="workflow"
          data-testid="try-back-workflow"
          @change="chooseWorkflow"
        >
          <option value="">{{ t('editor.tryIt.anyWorkflow') }}</option>
          <option v-for="entry in workflows" :key="entry.guid" :value="entry.guid">
            {{ entry.name }}
          </option>
        </select>
      </label>
      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.tryIt.status') }}</span>
        <select
          v-model="status"
          class="select select-sm w-48"
          :disabled="workflow === ''"
          data-testid="try-back-status"
        >
          <option value="">{{ t('editor.tryIt.anyStatus') }}</option>
          <option v-for="entry in statuses" :key="entry.guid" :value="entry.guid">
            {{ entry.name }}
          </option>
        </select>
      </label>
      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.tryIt.sample', { max: maximumSample }) }}</span>
        <input
          v-model.number="sample"
          type="number"
          min="1"
          :max="maximumSample"
          step="1"
          class="input input-sm w-28"
          :aria-invalid="!sampleValid"
          data-testid="try-back-sample"
        />
      </label>
      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.tryIt.from') }}</span>
        <input v-model="from" type="date" class="input input-sm w-40" data-testid="try-back-from" />
      </label>
      <label class="flex flex-col gap-1 text-sm">
        <span class="font-semibold">{{ t('editor.tryIt.to') }}</span>
        <input v-model="to" type="date" class="input input-sm w-40" data-testid="try-back-to" />
      </label>
    </div>

    <TryItVariables
      v-model="variables"
      testid="try-back-variables"
      :heading="t('editor.tryIt.startVariables')"
    />
    <p class="text-base-content/70 text-xs">{{ t('editor.tryIt.variablesHint') }}</p>

    <fieldset class="fieldset" data-testid="try-back-weights">
      <legend class="fieldset-legend">{{ t('editor.tryIt.weights') }}</legend>
      <p class="text-base-content/70 text-xs">{{ t('editor.tryIt.weightsHint') }}</p>
      <div v-for="(entry, index) in weights" :key="index" class="flex flex-wrap items-center gap-1">
        <select
          class="select select-sm w-48"
          :value="entry.elementId"
          :aria-label="t('editor.tryIt.weightStep')"
          :data-testid="`try-back-weight-step-${index}`"
          @change="changeWeight(index, { elementId: ($event.target as HTMLSelectElement).value })"
        >
          <option v-for="step in personSteps" :key="step.id" :value="step.id">
            {{ step.name }}
          </option>
        </select>
        <input
          type="text"
          class="input input-sm w-36 font-mono"
          maxlength="200"
          :value="entry.key"
          :placeholder="t('editor.tryIt.weightChoice')"
          :aria-label="t('editor.tryIt.weightChoice')"
          :data-testid="`try-back-weight-key-${index}`"
          @input="changeWeight(index, { key: ($event.target as HTMLInputElement).value })"
        />
        <input
          type="number"
          min="0"
          step="1"
          class="input input-sm w-24"
          :value="entry.weight"
          :aria-label="t('editor.tryIt.weightValue')"
          :data-testid="`try-back-weight-value-${index}`"
          @input="
            changeWeight(index, { weight: Number(($event.target as HTMLInputElement).value) })
          "
        />
        <button
          type="button"
          class="btn btn-ghost btn-xs"
          :aria-label="t('editor.tryIt.removeWeight')"
          :data-testid="`try-back-weight-remove-${index}`"
          @click="removeWeight(index)"
        >
          <X class="size-4" aria-hidden="true" />
        </button>
      </div>
      <div>
        <button
          type="button"
          class="btn btn-xs"
          :disabled="personSteps.length === 0"
          data-testid="try-back-weight-add"
          @click="addWeight"
        >
          {{ t('editor.tryIt.addWeight') }}
        </button>
      </div>
    </fieldset>

    <div>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="run.isPending.value || !sampleValid || (needsSave && target.blocked !== null)"
        :title="
          run.isPending.value
            ? t('editor.tryIt.running')
            : needsSave
              ? (target.blocked ?? undefined)
              : undefined
        "
        data-testid="try-back-run"
        @click="run.mutate()"
      >
        {{
          run.isPending.value
            ? t('editor.tryIt.running')
            : needsSave
              ? t('editor.tryIt.saveAndRun')
              : t('editor.tryIt.run')
        }}
      </button>
    </div>

    <template v-if="result !== null">
      <div
        v-if="!result.ran"
        role="alert"
        class="border-error rounded border p-2 text-sm"
        data-testid="try-back-refused"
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

      <p v-else-if="result.sampled === 0" class="text-sm" data-testid="try-back-none">
        {{ t('editor.tryIt.noCases') }}
      </p>

      <template v-else>
        <p class="text-sm font-semibold" data-testid="try-back-summary">
          {{
            t('editor.tryIt.summary', {
              sampled: result.sampled,
              completed: result.completed,
              stopped: result.stopped,
            })
          }}
        </p>

        <section class="flex flex-col gap-1" data-testid="try-back-outcomes">
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.outcomes') }}</h3>
          <TablePort>
            <table class="table table-sm table-zebra table-pin-rows jube-table">
              <thead>
                <tr>
                  <th>{{ t('editor.tryIt.colName') }}</th>
                  <th>{{ t('editor.tryIt.colCount') }}</th>
                  <th>{{ t('editor.tryIt.colShare') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="outcome in result.outcomes" :key="outcome.elementId">
                  <td>
                    <button type="button" class="link" @click="show(outcome.elementId)">
                      {{ outcome.name }}
                    </button>
                  </td>
                  <td>{{ outcome.count }}</td>
                  <td>{{ share(outcome.count, result.sampled) }}</td>
                </tr>
              </tbody>
            </table>
          </TablePort>
        </section>

        <section
          v-if="result.branches.length > 0"
          class="flex flex-col gap-1"
          data-testid="try-back-branches"
        >
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.branches') }}</h3>
          <TablePort>
            <table class="table table-sm table-zebra table-pin-rows jube-table">
              <thead>
                <tr>
                  <th>{{ t('editor.tryIt.colBranch') }}</th>
                  <th>{{ t('editor.tryIt.colCount') }}</th>
                  <th>{{ t('editor.tryIt.colShare') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr
                  v-for="branch in result.branches"
                  :key="branch.flowId"
                  :data-testid="`try-branch-${branch.flowId}`"
                >
                  <td>
                    <button type="button" class="link text-start" @click="show(branch.flowId)">
                      {{ branch.fromName }}
                      <ArrowRight class="inline size-3.5 rtl:rotate-180" aria-hidden="true" />
                      {{ branch.name }}
                    </button>
                  </td>
                  <td>{{ branch.count }}</td>
                  <td>{{ share(branch.count, branchTotal(branch.fromElementId)) }}</td>
                </tr>
              </tbody>
            </table>
          </TablePort>
        </section>

        <section class="flex flex-col gap-1" data-testid="try-back-never">
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.neverReached') }}</h3>
          <p v-if="result.neverReached.length === 0" class="text-sm">
            {{ t('editor.tryIt.neverNone') }}
          </p>
          <ul v-else class="flex flex-wrap gap-1">
            <li v-for="item in result.neverReached" :key="item.elementId">
              <button type="button" class="badge badge-ghost" @click="show(item.elementId)">
                {{ item.name }}
              </button>
            </li>
          </ul>
        </section>

        <section
          v-if="result.stopped > 0"
          class="flex flex-col gap-1"
          data-testid="try-back-stopped"
        >
          <h3 class="text-sm heading-title">{{ t('editor.tryIt.stoppedHeading') }}</h3>
          <p
            v-if="result.stopped > result.stoppedCases.length"
            class="text-base-content/70 text-xs"
          >
            {{ t('editor.tryIt.capHint', { count: result.stoppedCases.length }) }}
          </p>
          <ul class="flex flex-col gap-1 text-sm">
            <li v-for="stopped in result.stoppedCases" :key="stopped.caseId">
              <button
                type="button"
                class="link text-start"
                :data-testid="`try-stopped-${stopped.caseId}`"
                @click="show(stopped.elementId)"
              >
                {{ t('editor.tryIt.stoppedRow', { id: stopped.caseId, message: stopped.message }) }}
              </button>
            </li>
          </ul>
        </section>
      </template>
    </template>
  </div>
</template>
