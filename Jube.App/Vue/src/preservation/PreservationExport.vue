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
import { computed, onBeforeUnmount, onMounted, ref, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import type { ApiDownload } from '../api/useApi'
import type { Me } from '../auth/me'
import DownloadButton from '../components/DownloadButton.vue'
import { useFormat, intlTag } from '../composables/useFormat'
import { saveBlob, filenameFromDisposition } from '../download/file'
import { useToasts } from '../stores/toasts'
import PreservationProgress from './PreservationProgress.vue'
import { preservationApi } from './api'
import {
  defaultMinimumPasswordLength,
  exportRefusalOf,
  exportedOptions,
  formatBytes,
  largeOptionAvailable,
  passwordAcceptable,
  phaseOf,
  sectionOf,
  selectedBytes,
  transferring,
  type TransferPhase,
} from './state'
import { downloadPackage, exportKinds, followOperation, resumable } from './transfer'
import {
  operationKind,
  operationStatus,
  type MoveOptions,
  type Operation,
  type OptionKey,
} from './types'

const options = defineModel<MoveOptions>({ required: true })

const { t, locale } = useI18n()
const format = useFormat()
const toasts = useToasts()
const passwordHintId = useId()

const summaryQuery = useQuery({
  queryKey: queryKeys.preservationSummary(),
  queryFn: () => preservationApi.summary(),
  staleTime: 60_000,
})

const tag = computed(() => intlTag(locale.value))

const acceptable = computed(() =>
  passwordAcceptable(options.value.password, summaryQuery.data.value),
)
const minimum = computed(
  () => summaryQuery.data.value?.minimumPasswordLength ?? defaultMinimumPasswordLength,
)

const flags = computed<{ key: OptionKey; label: string; hint: string }[]>(() => [
  {
    key: 'visualisations',
    label: t('preservation.flag.visualisations'),
    hint: t('preservation.flag.visualisationsHint'),
  },
  { key: 'roles', label: t('preservation.flag.roles'), hint: t('preservation.flag.rolesHint') },
  { key: 'lists', label: t('preservation.flag.lists'), hint: t('preservation.flag.listsHint') },
  {
    key: 'dictionaries',
    label: t('preservation.flag.dictionaries'),
    hint: t('preservation.flag.dictionariesHint'),
  },
  {
    key: 'exhaustive',
    label: t('preservation.flag.exhaustive'),
    hint: t('preservation.flag.exhaustiveHint'),
  },
  {
    key: 'exhaustiveTrainingDetail',
    label: t('preservation.flag.exhaustiveTrainingDetail'),
    hint: t('preservation.flag.exhaustiveTrainingDetailHint'),
  },
  {
    key: 'exhaustiveDatasetRows',
    label: t('preservation.flag.exhaustiveDatasetRows'),
    hint: t('preservation.flag.exhaustiveDatasetRowsHint'),
  },
  {
    key: 'datasetUploadContent',
    label: t('preservation.flag.datasetUploadContent'),
    hint: t('preservation.flag.datasetUploadContentHint'),
  },
  {
    key: 'advancedAnalytics',
    label: t('preservation.flag.askJoobyAnalytics'),
    hint: t('preservation.flag.askJoobyAnalyticsHint'),
  },
])

const always = computed(() => [
  { key: 'models', label: t('preservation.flag.models') },
  { key: 'approvals', label: t('preservation.flag.approvals') },
  { key: 'processes', label: t('preservation.flag.processes') },
  { key: 'graphs', label: t('preservation.flag.graphs') },
])

const total = computed(() =>
  formatBytes(selectedBytes(summaryQuery.data.value, options.value), tag.value),
)

function describe(key: string): string {
  const section = sectionOf(summaryQuery.data.value, key)

  return section
    ? t('preservation.summary.line', {
        count: format.number(section.count),
        rows: format.number(section.rows),
      })
    : ''
}

function size(key: string): string {
  const section = sectionOf(summaryQuery.data.value, key)

  return section ? formatBytes(section.bytes, tag.value) : ''
}

function setFlag(key: OptionKey, event: Event): void {
  options.value = { ...options.value, [key]: (event.target as HTMLInputElement).checked }
}

function setPassword(event: Event): void {
  options.value = { ...options.value, password: (event.target as HTMLInputElement).value }
}

function available(key: OptionKey): boolean {
  return largeOptionAvailable(key, options.value)
}

const queryClient = useQueryClient()
const phase = ref<TransferPhase>('idle')
const fraction = ref(0)

let controller = new AbortController()
let operation: Operation | null = null
let cancelled = false

async function collect(started: Operation, signal: AbortSignal): Promise<ApiDownload> {
  const done = await followOperation(started, {
    signal,
    changed: (current) => {
      operation = current
      phase.value = phaseOf(current)
    },
  })

  if (done.statusId === operationStatus.cancelled) cancelled = true

  if (done.statusId !== operationStatus.succeeded || !done.packageGuid)
    throw Object.assign(new Error(done.errorMessage ?? 'export'), {
      body: done.refusal ?? undefined,
      sentence: done.errorMessage,
    })

  phase.value = 'downloading'
  fraction.value = 0

  const collected = await downloadPackage(done.packageGuid, {
    signal,
    progress: (value) => (fraction.value = value),
  })

  preservationApi.deletePackage(done.packageGuid)?.catch(() => undefined)

  return collected
}

async function download(): Promise<ApiDownload> {
  const { password, ...switches } = exportedOptions(options.value)

  controller = new AbortController()
  cancelled = false
  operation = null
  phase.value = 'waiting'

  try {
    const started = await preservationApi.startOperation({
      preservationOperationKindId: operationKind.export,
      password,
      export: switches,
    })

    return await collect(started, controller.signal)
  } finally {
    phase.value = 'idle'
  }
}

function failed(error: unknown): void {
  if (controller.signal.aborted || cancelled) {
    toasts.error(t('preservation.transfer.cancelled'))

    return
  }

  const sentence = (error as { sentence?: string | null } | null)?.sentence
  const body = (error as { body?: { message?: string } } | null)?.body

  toasts.error(
    exportRefusalOf(error) ?? sentence ?? body?.message ?? t('preservation.export.failed'),
  )
}

async function cancel(): Promise<void> {
  if (phase.value === 'downloading' || !operation) {
    cancelled = true
    controller.abort()

    return
  }

  await preservationApi.cancelOperation(operation.guid)?.catch(() => undefined)
}

async function resume(): Promise<void> {
  const operations = await preservationApi.operations()?.catch(() => undefined)
  const me = queryClient.getQueryData<Me>(queryKeys.me())
  const found = resumable(operations, me?.userName, exportKinds)

  if (!found || transferring(phase.value)) return

  controller = new AbortController()
  cancelled = false

  try {
    const { blob, disposition } = await collect(found, controller.signal)

    saveBlob(blob, filenameFromDisposition(disposition, 'export.jemp'))
  } catch (error) {
    failed(error)
  } finally {
    phase.value = 'idle'
  }
}

onMounted(resume)
onBeforeUnmount(() => controller.abort())
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="preservation-export">
    <p class="text-sm text-secondary">{{ t('preservation.export.intro') }}</p>

    <div
      v-if="summaryQuery.isPending.value"
      key="loading"
      class="skeleton h-32 w-full"
      data-testid="export-loading"
    ></div>

    <p
      v-else-if="summaryQuery.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="export-summary-failed"
    >
      {{ t('preservation.export.summaryFailed') }}
    </p>

    <ul
      v-else
      key="flags"
      class="flex flex-col divide-y divide-base-300 rounded-box border border-base-300"
    >
      <li
        v-for="item in always"
        :key="item.key"
        class="flex flex-wrap items-center gap-3 px-4 py-3"
        :data-testid="`flag-${item.key}`"
      >
        <span class="min-w-48 flex-1 text-sm font-medium">{{ item.label }}</span>
        <span class="badge badge-sm badge-soft">{{ t('preservation.flag.always') }}</span>
        <span class="text-xs text-secondary">{{ describe(item.key) }}</span>
        <span class="badge badge-sm font-mono">{{ size(item.key) }}</span>
      </li>
      <li
        v-for="flag in flags"
        :key="flag.key"
        class="flex flex-wrap items-center gap-3 px-4 py-3"
        :data-testid="`flag-${flag.key}`"
      >
        <label class="flex min-w-48 flex-1 items-center gap-3 text-sm font-medium">
          <input
            type="checkbox"
            class="toggle toggle-sm toggle-primary"
            :checked="options[flag.key] && available(flag.key)"
            :disabled="!available(flag.key)"
            :data-testid="`flag-${flag.key}-toggle`"
            @change="setFlag(flag.key, $event)"
          />
          <span class="flex flex-col">
            {{ flag.label }}
            <span class="text-xs font-normal text-secondary">{{ flag.hint }}</span>
          </span>
        </label>
        <span class="text-xs text-secondary" :data-testid="`flag-${flag.key}-count`">{{
          describe(flag.key)
        }}</span>
        <span class="badge badge-sm font-mono" :data-testid="`flag-${flag.key}-size`">{{
          size(flag.key)
        }}</span>
      </li>
    </ul>

    <p
      v-for="warning in summaryQuery.data.value?.warnings ?? []"
      :key="warning.code"
      role="status"
      class="alert alert-warning text-sm"
      :data-testid="`export-warning-${warning.code}`"
    >
      {{ warning.message }}
    </p>

    <p
      v-if="summaryQuery.data.value && summaryQuery.data.value.maximumExportBytes > 0"
      class="text-xs text-secondary"
      data-testid="export-limit"
    >
      {{
        t('preservation.export.limit', {
          size: formatBytes(summaryQuery.data.value.maximumExportBytes, tag),
        })
      }}
    </p>

    <div class="flex flex-col gap-1">
      <label class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('preservation.export.password') }}</span>
        <input
          type="password"
          autocomplete="off"
          class="input input-sm w-full max-w-sm"
          :value="options.password"
          :aria-describedby="passwordHintId"
          data-testid="export-password"
          @input="setPassword"
        />
      </label>
      <p :id="passwordHintId" class="text-xs text-secondary">
        {{ t('preservation.export.passwordHint') }}
      </p>
    </div>

    <p
      v-if="!acceptable"
      key="short"
      role="status"
      class="alert alert-warning text-sm"
      data-testid="export-password-short"
    >
      {{ t('preservation.export.passwordShort', { count: minimum }) }}
    </p>

    <div class="flex flex-wrap items-center gap-3">
      <DownloadButton
        :label="t('preservation.export.download')"
        :fetcher="download"
        fallback-name="export.jemp"
        :disabled="summaryQuery.isPending.value || !acceptable || transferring(phase)"
        @failed="failed"
      />
      <span class="text-sm text-secondary" data-testid="export-total">
        {{ t('preservation.export.total', { size: total }) }}
      </span>
    </div>

    <PreservationProgress
      :phase="phase"
      :fraction="fraction"
      testid="export-progress"
      @cancel="cancel"
    />
  </div>
</template>
