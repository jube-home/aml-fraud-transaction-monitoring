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
import { computed, onBeforeUnmount, onMounted, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { ApiError } from '../api/useApi'
import type { Me } from '../auth/me'
import { useToasts } from '../stores/toasts'
import PreservationPreview from './PreservationPreview.vue'
import PreservationProgress from './PreservationProgress.vue'
import { preservationApi } from './api'
import {
  canImport,
  outcomeOfError,
  outcomeOfOperation,
  phaseOf,
  transferring,
  type ImportOutcome,
  type ImportProblem,
  type TransferPhase,
} from './state'
import { followOperation, importKinds, resumable, uploadPackage } from './transfer'
import {
  operationKind,
  type Advice,
  type ImportPreview,
  type Operation,
  type Refusal,
  type SkippedDefinition,
} from './types'

const emit = defineEmits<{ imported: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const queryClient = useQueryClient()
const confirmId = useId()
const passwordHintId = useId()

const password = ref('')

const file = ref<File | null>(null)
const packageGuid = ref<string | null>(null)
const operation = ref<Operation | null>(null)
const fraction = ref(0)
const preview = ref<ImportPreview>()
const confirmed = ref(false)
const phase = ref<TransferPhase>('idle')
const problem = ref<ImportProblem | null>(null)
const skipInvalid = ref(false)
const skipId = useId()
const refusal = ref<Refusal | null>(null)
const skipped = ref<SkippedDefinition[]>([])
const warnings = ref<Advice[]>([])
const input = ref<HTMLInputElement | null>(null)
const importing = ref(false)

let controller = new AbortController()
let uploading: string | null = null

const busy = computed(() => transferring(phase.value))
const ready = computed(
  () => canImport(preview.value, confirmed.value) && packageGuid.value !== null,
)

function reset(): void {
  preview.value = undefined
  confirmed.value = false
  problem.value = null
  refusal.value = null
  skipped.value = []
  warnings.value = []

  if (!busy.value) phase.value = 'idle'
}

function discard(guid: string | null): void {
  if (guid) preservationApi.deletePackage(guid)?.catch(() => undefined)
}

function choose(event: Event): void {
  file.value = (event.target as HTMLInputElement).files?.[0] ?? null
  discard(packageGuid.value)
  packageGuid.value = null
  reset()
}

watch([password, skipInvalid], () => reset())

function show(outcome: ImportOutcome): void {
  problem.value = outcome.problem
  refusal.value = outcome.refusal
}

function begin(): AbortSignal {
  controller = new AbortController()
  problem.value = null
  refusal.value = null
  skipped.value = []
  warnings.value = []
  operation.value = null

  return controller.signal
}

async function stored(signal: AbortSignal): Promise<string> {
  if (packageGuid.value) return packageGuid.value

  phase.value = 'uploading'
  fraction.value = 0
  packageGuid.value = await uploadPackage(
    file.value!,
    { signal, progress: (value) => (fraction.value = value) },
    (created) => (uploading = created.guid),
  )
  uploading = null

  return packageGuid.value
}

function follow(started: Operation, signal: AbortSignal): Promise<Operation> {
  return followOperation(started, {
    signal,
    changed: (current) => {
      operation.value = current
      phase.value = phaseOf(current)
    },
  })
}

async function run(kind: number, signal: AbortSignal): Promise<Operation> {
  const request = async () => {
    const guid = await stored(signal)

    phase.value = 'waiting'

    return preservationApi.startOperation({
      preservationOperationKindId: kind,
      packageGuid: guid,
      password: password.value,
      skipInvalidProcessDefinitions: skipInvalid.value,
    })
  }

  let started: Operation

  try {
    started = await request()
  } catch (error) {
    if (!(error instanceof ApiError && error.status === 404 && file.value)) throw error

    packageGuid.value = null
    started = await request()
  }

  return follow(started, signal)
}

function previewed(done: Operation): void {
  const outcome = outcomeOfOperation(done)

  phase.value = 'idle'

  if (outcome) show(outcome)
  else preview.value = done.preview ?? undefined
}

async function imported(done: Operation): Promise<void> {
  const outcome = outcomeOfOperation(done)

  if (outcome) {
    phase.value = 'idle'
    show(outcome)

    return
  }

  skipped.value = done.import?.skippedProcessDefinitions ?? []
  warnings.value = done.import?.warnings ?? []
  phase.value = 'done'
  preview.value = undefined
  confirmed.value = false
  file.value = null
  packageGuid.value = null

  if (input.value) input.value.value = ''

  await queryClient.invalidateQueries({ queryKey: ['preservation'] })
  toasts.success(t('preservation.import.done'))
  emit('imported')
}

function failed(error: unknown, signal: AbortSignal): void {
  if (signal.aborted) return

  phase.value = 'idle'
  show(outcomeOfError(error))
}

async function runPreview(): Promise<void> {
  if (!file.value && !packageGuid.value) {
    problem.value = 'none-chosen'

    return
  }

  const signal = begin()

  preview.value = undefined
  confirmed.value = false

  try {
    previewed(await run(operationKind.importPreview, signal))
  } catch (error) {
    failed(error, signal)
  }
}

async function runImport(): Promise<void> {
  if (!ready.value) return

  const signal = begin()

  importing.value = true

  try {
    await imported(await run(operationKind.import, signal))
  } catch (error) {
    failed(error, signal)
  } finally {
    importing.value = false
  }
}

async function cancel(): Promise<void> {
  if (phase.value === 'uploading') {
    controller.abort()
    discard(uploading)
    uploading = null
    phase.value = 'idle'
    problem.value = 'cancelled'

    return
  }

  if (operation.value)
    await preservationApi.cancelOperation(operation.value.guid)?.catch(() => undefined)
}

async function resume(): Promise<void> {
  const operations = await preservationApi.operations()?.catch(() => undefined)
  const me = queryClient.getQueryData<Me>(queryKeys.me())
  const found = resumable(operations, me?.userName, importKinds)

  if (!found || busy.value) return

  const signal = begin()

  packageGuid.value = found.packageGuid
  importing.value = found.preservationOperationKindId === operationKind.import

  try {
    const done = await follow(found, signal)

    if (done.preservationOperationKindId === operationKind.import) await imported(done)
    else previewed(done)
  } catch (error) {
    failed(error, signal)
  } finally {
    importing.value = false
  }
}

onMounted(resume)
onBeforeUnmount(() => controller.abort())
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="preservation-import">
    <p class="text-sm text-secondary">{{ t('preservation.import.intro') }}</p>

    <div class="flex flex-wrap items-end gap-3">
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('preservation.import.file') }}</span>
        <input
          ref="input"
          type="file"
          accept=".jemp"
          class="file-input file-input-sm w-full max-w-sm"
          :disabled="busy"
          data-testid="import-file"
          @change="choose"
        />
      </label>
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('preservation.import.password') }}</span>
        <input
          v-model="password"
          type="password"
          autocomplete="off"
          class="input input-sm w-full max-w-sm"
          :disabled="busy"
          :aria-describedby="passwordHintId"
          data-testid="import-password"
        />
      </label>
      <button
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="(!file && !packageGuid) || busy"
        :aria-busy="busy && !importing"
        data-testid="import-preview"
        @click="runPreview"
      >
        <span
          v-if="busy && !importing"
          key="busy"
          class="loading loading-spinner loading-xs"
          aria-hidden="true"
        ></span>
        {{ t('preservation.import.preview') }}
      </button>
    </div>

    <p :id="passwordHintId" class="text-xs text-secondary">
      {{ t('preservation.import.passwordHint') }}
    </p>

    <label class="flex items-start gap-3 text-sm" :for="skipId">
      <input
        :id="skipId"
        v-model="skipInvalid"
        type="checkbox"
        class="checkbox checkbox-sm mt-0.5"
        :disabled="busy"
        data-testid="import-skip-invalid"
      />
      <span class="flex flex-col">
        <span>{{ t('preservation.import.skipInvalid') }}</span>
        <span class="text-xs text-secondary">{{ t('preservation.import.skipInvalidHint') }}</span>
      </span>
    </label>

    <PreservationProgress
      :phase="phase"
      :fraction="fraction"
      testid="import-progress"
      @cancel="cancel"
    />

    <p
      v-if="problem"
      key="problem"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="import-problem"
    >
      <template v-if="problem === 'refused' && refusal">
        <span data-testid="import-refused">{{
          refusal.message ||
          t('preservation.import.refused', {
            key: refusal.definitionKey,
            codes: refusal.codes.join(', '),
          })
        }}</span>
      </template>
      <template v-else-if="problem === 'invalid'">{{ t('preservation.import.invalid') }}</template>
      <template v-else-if="problem === 'forbidden'"
        >{{ t('preservation.import.forbidden') }}
      </template>
      <template v-else-if="problem === 'too-large'"
        >{{ t('preservation.import.tooLarge') }}
      </template>
      <template v-else-if="problem === 'cancelled'"
        >{{ t('preservation.transfer.cancelled') }}
      </template>
      <template v-else-if="problem === 'none-chosen'"
        >{{ t('preservation.import.noneChosen') }}
      </template>
      <template v-else>{{ t('preservation.import.failed') }}</template>
    </p>

    <p
      v-if="phase === 'done'"
      key="done"
      role="status"
      class="alert alert-success text-sm"
      data-testid="import-done"
    >
      {{ t('preservation.import.doneDetail') }}
    </p>

    <p
      v-for="warning in phase === 'done' ? warnings : []"
      :key="warning.code"
      role="status"
      class="alert alert-warning text-sm"
      :data-testid="`import-warning-${warning.code}`"
    >
      {{ warning.message }}
    </p>

    <div
      v-if="phase === 'done' && skipped.length > 0"
      key="skipped"
      role="status"
      class="alert alert-warning flex flex-col items-start gap-1 text-sm"
      data-testid="import-skipped"
    >
      <p class="font-medium">
        {{ t('preservation.import.skippedTitle', { count: skipped.length }) }}
      </p>
      <ul class="list-disc ps-5">
        <li v-for="item in skipped" :key="item.definitionKey" data-testid="import-skipped-item">
          {{
            t('preservation.import.skippedItem', {
              key: item.definitionKey,
              version: item.versionNumber,
              codes: item.codes.join(', '),
            })
          }}
        </li>
      </ul>
    </div>

    <template v-if="preview">
      <PreservationPreview :preview="preview" />

      <div class="flex flex-col gap-3 rounded-box border border-base-300 p-4">
        <p class="text-sm font-medium" data-testid="import-replaces">
          {{ t('preservation.import.replaces') }}
        </p>
        <label class="flex items-center gap-3 text-sm" :for="confirmId">
          <input
            :id="confirmId"
            v-model="confirmed"
            type="checkbox"
            class="checkbox checkbox-sm"
            :disabled="preview.blockers.length > 0"
            data-testid="import-confirm"
          />
          <span>{{ t('preservation.import.confirm') }}</span>
        </label>
        <div>
          <button
            type="button"
            class="btn btn-sm btn-error"
            :disabled="!ready || busy"
            :aria-busy="importing"
            data-testid="import-run"
            @click="runImport"
          >
            <span
              v-if="importing"
              key="busy"
              class="loading loading-spinner loading-xs"
              aria-hidden="true"
            ></span>
            {{ t('preservation.import.run') }}
          </button>
        </div>
      </div>
    </template>
  </div>
</template>
