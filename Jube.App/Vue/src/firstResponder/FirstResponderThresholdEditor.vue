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
import { computed, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { FilePenLine, Lock, RotateCcw, Save, X } from 'lucide-vue-next'
import { queryKeys } from '../api/queryKeys'
import { validationReasons } from '../api/problems'
import { ApiError } from '../api/useApi'
import type { VersionRow } from '../askjooby/askJoobySettingsApi'
import AskJoobyVersionHistory from '../askjooby/AskJoobyVersionHistory.vue'
import ApiAlert from '../components/ApiAlert.vue'
import { useFormat } from '../composables/useFormat'
import { useToasts } from '../stores/toasts'
import { comparisonLabelKey, familyLabelKey, severityLabelKey, unitText } from './firstResponderApi'
import {
  draftIssue,
  draftValue,
  firstResponderThresholdsApi,
  formatWhen,
  savesAsReset,
  storedOf,
  thresholdActionKeys,
  thresholdVersionsKey,
  versionValueKey,
  type FirstResponderThreshold,
} from './firstResponderThresholdsApi'
import { thresholdVersionColumns } from './firstResponderThresholdsGrid'

const props = defineProps<{ threshold: FirstResponderThreshold }>()

const emit = defineEmits<{ dirty: [value: boolean]; done: []; close: [] }>()

const { t } = useI18n()
const format = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const valueId = `threshold-value-${useId()}`
const activeId = `threshold-active-${useId()}`

const draft = ref(storedOf(props.threshold))
const active = ref(props.threshold.active)
const note = ref('')
const attempted = ref(false)
const reasons = ref<string[]>([])

const editable = computed(() => !props.threshold.orphaned)
const unit = computed(() => unitText(props.threshold.unit, t))
const dirty = computed(
  () =>
    editable.value &&
    (draft.value.trim() !== storedOf(props.threshold) ||
      active.value !== props.threshold.active ||
      note.value.trim() !== ''),
)

watch(dirty, (value) => emit('dirty', value), { immediate: true })

const issue = computed(() =>
  attempted.value ? draftIssue(props.threshold, draft.value, active.value) : null,
)

const heading = computed(() =>
  editable.value
    ? t('crud.editTitle', { area: t('firstResponder.thresholds.one') })
    : t('firstResponder.thresholds.one'),
)

function measure(value: number | null): string {
  return value === null ? '–' : `${format.evidenceNumber(value)} ${unit.value}`
}

const facts = computed(() => [
  {
    label: t('firstResponder.thresholds.family'),
    value: t(familyLabelKey(props.threshold.familyId)),
  },
  {
    label: t('firstResponder.record.severity'),
    value: t(severityLabelKey(props.threshold.severityId)),
  },
  {
    label: t('firstResponder.thresholds.columns.comparison'),
    value: t(comparisonLabelKey(props.threshold.comparisonId)),
  },
  {
    label: t('firstResponder.thresholds.columns.default'),
    value: measure(props.threshold.default),
  },
  {
    label: t('firstResponder.thresholds.columns.effective'),
    value: measure(props.threshold.effectiveValue),
  },
])

const history = useQuery({
  queryKey: thresholdVersionsKey(props.threshold.key),
  queryFn: () => firstResponderThresholdsApi.versions(props.threshold.key),
  retry: false,
})

const versionRows = computed<VersionRow[]>(() =>
  (history.data.value ?? []).map((version) => {
    const action = t(thresholdActionKeys[version.actionId] ?? thresholdActionKeys[1]!)
    const valueKey = versionValueKey(version)
    const value = valueKey === null ? measure(version.overrideValue) : t(valueKey)

    return {
      version: version.version,
      versionText: `v${version.version}`,
      actionText:
        version.revertedFromVersion === null
          ? action
          : `${action} (${t('firstResponder.thresholds.revertedFrom', { version: version.revertedFromVersion })})`,
      valueText:
        version.overrideValue !== null && !version.active
          ? `${value}, ${t('firstResponder.thresholds.off')}`
          : value,
      createdUser: version.createdUser ?? '',
      whenText: formatWhen(version.createdDate, format.dateTime),
      changeNote: version.changeNote ?? '',
      revertable:
        editable.value && version.actionId !== 2 && version.version !== props.threshold.version,
    }
  }),
)

const versionColumns = computed(() => thresholdVersionColumns({ t }))

function failure(error: unknown): void {
  if (error instanceof ApiError && (error.kind === 'validation' || error.kind === 'conflict')) {
    const found =
      error.kind === 'validation'
        ? validationReasons(error, '').filter((reason) => reason !== '')
        : typeof error.body === 'string' && error.body !== ''
          ? [error.body]
          : []

    if (found.length > 0) {
      reasons.value = found

      return
    }
  }

  toasts.apiError(error)
}

function succeeded(message: string): void {
  toasts.success(`${message} ${t('firstResponder.thresholds.takesEffect')}`)
  void client.invalidateQueries({ queryKey: queryKeys.service('FirstResponderThreshold') })
  emit('done')
}

function clear(): void {
  reasons.value = []
}

const save = useMutation({
  mutationFn: () =>
    firstResponderThresholdsApi.set(
      props.threshold.key,
      draftValue(props.threshold, draft.value),
      active.value,
      note.value,
      props.threshold.version,
    ),
  onMutate: clear,
  onSuccess: () => succeeded(t('firstResponder.thresholds.saved')),
  onError: failure,
})

const reset = useMutation({
  mutationFn: () =>
    firstResponderThresholdsApi.reset(props.threshold.key, note.value, props.threshold.version),
  onMutate: clear,
  onSuccess: () => succeeded(t('firstResponder.thresholds.resetDone')),
  onError: failure,
})

const revert = useMutation({
  mutationFn: (version: number) =>
    firstResponderThresholdsApi.revert(
      props.threshold.key,
      version,
      note.value,
      props.threshold.version,
    ),
  onMutate: clear,
  onSuccess: () => succeeded(t('firstResponder.thresholds.revertDone')),
  onError: failure,
})

const pending = computed(
  () => save.isPending.value || reset.isPending.value || revert.isPending.value,
)

function submit(): void {
  attempted.value = true

  if (draftIssue(props.threshold, draft.value, active.value) !== null) return

  if (savesAsReset(props.threshold, draft.value, active.value)) reset.mutate()
  else save.mutate()
}
</script>

<template>
  <section class="card card-border border-base-300 bg-base-100" data-testid="threshold-editor">
    <header
      class="flex flex-wrap items-center gap-3 rounded-t-box border-b-2 border-b-accent bg-primary px-5 py-3 text-primary-content"
    >
      <FilePenLine aria-hidden="true" class="size-5" />
      <h3 class="text-base font-semibold" dir="auto">{{ threshold.title || heading }}</h3>
      <span class="badge badge-sm font-mono" dir="auto">{{ threshold.key }}</span>
      <span
        v-if="!threshold.valueEditable || threshold.orphaned"
        key="locked"
        class="badge badge-sm"
        data-testid="threshold-locked"
      >
        <Lock class="size-3" aria-hidden="true" />
        {{ t('crud.locked') }}
      </span>
    </header>

    <div class="isolate flex flex-col gap-4 p-5">
      <ApiAlert
        v-if="reasons.length > 0"
        key="reasons"
        class="text-sm"
        data-testid="threshold-reasons"
      >
        <ul class="flex flex-col gap-1">
          <li v-for="(reason, index) in reasons" :key="index" dir="auto">{{ reason }}</li>
        </ul>
      </ApiAlert>

      <ApiAlert
        v-if="threshold.orphaned"
        key="orphaned"
        kind="warning"
        class="text-sm"
        data-testid="threshold-orphaned"
      >
        {{ t('firstResponder.thresholds.orphaned') }}
      </ApiAlert>
      <ApiAlert
        v-else-if="!threshold.valueEditable"
        key="fixed"
        kind="info"
        class="text-sm"
        data-testid="threshold-fixed"
      >
        {{ t('firstResponder.thresholds.fixed') }}
      </ApiAlert>

      <p v-if="threshold.meaning" key="meaning" class="text-sm" dir="auto">
        {{ threshold.meaning }}
      </p>

      <dl
        class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm"
        data-testid="threshold-facts"
      >
        <template v-for="fact in facts" :key="fact.label">
          <dt class="text-secondary">{{ fact.label }}</dt>
          <dd dir="auto">{{ fact.value }}</dd>
        </template>
      </dl>

      <fieldset v-if="threshold.valueEditable && editable" key="value" class="fieldset">
        <label class="label" :for="valueId">{{ t('firstResponder.thresholds.value') }}</label>
        <label class="input input-sm w-56">
          <input
            :id="valueId"
            v-model="draft"
            type="text"
            inputmode="decimal"
            class="grow font-mono tabular-nums"
            :placeholder="threshold.default === null ? '' : String(threshold.default)"
            :aria-invalid="issue !== null"
            data-testid="threshold-input"
          />
          <span class="text-xs text-secondary">{{ unit }}</span>
        </label>
        <p class="label flex-wrap gap-x-3 gap-y-1 whitespace-normal" data-testid="threshold-limits">
          <span v-if="threshold.default !== null">{{
            t('firstResponder.thresholds.defaultIs', { value: measure(threshold.default) })
          }}</span>
          <span>{{
            t('firstResponder.thresholds.range', {
              min: format.evidenceNumber(threshold.min),
              max: format.evidenceNumber(threshold.max),
              unit,
            })
          }}</span>
          <span>{{ t('firstResponder.thresholds.emptyMeansDefault') }}</span>
        </p>
        <p
          v-if="issue !== null"
          key="issue"
          role="alert"
          class="text-xs text-error"
          data-testid="threshold-issue"
        >
          {{
            t(`firstResponder.thresholds.issues.${issue}`, {
              min: format.evidenceNumber(threshold.min),
              max: format.evidenceNumber(threshold.max),
            })
          }}
        </p>
      </fieldset>

      <fieldset v-if="editable" key="active" class="fieldset">
        <label class="label cursor-pointer gap-3" :for="activeId">
          <input
            :id="activeId"
            v-model="active"
            type="checkbox"
            class="toggle toggle-sm toggle-primary"
            data-testid="threshold-active"
          />
          {{ t('firstResponder.thresholds.evaluate') }}
        </label>
        <p class="label whitespace-normal">
          {{
            active
              ? t('firstResponder.thresholds.evaluateOn')
              : t('firstResponder.thresholds.evaluateOff')
          }}
        </p>
      </fieldset>

      <fieldset key="reason" class="fieldset">
        <label class="label" for="threshold-reason">{{
          t('firstResponder.thresholds.note')
        }}</label>
        <input
          id="threshold-reason"
          v-model="note"
          type="text"
          maxlength="500"
          dir="auto"
          class="input input-sm w-full max-w-xl"
          :placeholder="t('firstResponder.thresholds.notePlaceholder')"
          data-testid="threshold-note-input"
        />
      </fieldset>

      <AskJoobyVersionHistory
        :columns="versionColumns"
        :rows="versionRows"
        :loading="history.isPending.value"
        :failed="history.isError.value"
        :failed-text="t('firstResponder.thresholds.failed')"
        :busy="pending"
        testid="threshold-version"
        @revert="(version) => revert.mutate(version)"
      />
    </div>

    <footer
      class="sticky bottom-0 z-10 flex flex-wrap items-center gap-2 rounded-b-box border-t border-base-300 bg-base-100 px-5 py-3"
    >
      <span v-if="dirty" key="dirty" class="flex items-center gap-2 text-sm font-medium">
        <span class="status status-warning" aria-hidden="true"></span>
        {{ t('crud.unsaved') }}
      </span>
      <span v-else key="clean" class="flex items-center gap-2 text-sm text-secondary">
        <span class="status status-success" aria-hidden="true"></span>
        {{ t('crud.upToDate') }}
      </span>
      <div class="ms-auto flex flex-wrap items-center gap-2">
        <button
          v-if="threshold.isSet"
          key="reset"
          type="button"
          class="btn btn-sm btn-error btn-outline"
          :disabled="pending"
          data-testid="threshold-reset"
          @click="reset.mutate()"
        >
          <RotateCcw aria-hidden="true" class="size-4" />
          {{ t('firstResponder.thresholds.reset') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          data-testid="threshold-close"
          @click="emit('close')"
        >
          <X aria-hidden="true" class="size-4" />
          {{ t('crud.close') }}
        </button>
        <button
          v-if="editable"
          key="save"
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!dirty || pending"
          data-testid="threshold-save"
          @click="submit"
        >
          <Save aria-hidden="true" class="size-4" />
          {{ t('firstResponder.thresholds.save') }}
        </button>
      </div>
    </footer>
  </section>
</template>
