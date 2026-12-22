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
import ApiAlert from '../components/ApiAlert.vue'
import { useFormat } from '../composables/useFormat'
import { useToasts } from '../stores/toasts'
import AskJoobySettingLimits from './AskJoobySettingLimits.vue'
import {
  askJoobySettingsApi,
  draftIssue,
  formatWhen,
  isOverridden,
  settingActionKeys,
  settingType,
  storedOf,
  versionsKey,
  type AskJoobySetting,
  type VersionRow,
} from './askJoobySettingsApi'
import { settingVersionColumns } from './askJoobySettingsGrid'
import AskJoobyVersionHistory from './AskJoobyVersionHistory.vue'

const props = defineProps<{ setting: AskJoobySetting; canWrite: boolean; cacheSeconds: number }>()

const emit = defineEmits<{ dirty: [value: boolean]; done: []; close: [] }>()

const { t } = useI18n()
const { dateTime } = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const valueId = `setting-value-${useId()}`

const draft = ref(storedOf(props.setting))
const note = ref('')
const attempted = ref(false)
const reasons = ref<string[]>([])

const editable = computed(() => props.canWrite && props.setting.editable)
const dirty = computed(
  () => editable.value && (draft.value !== storedOf(props.setting) || note.value.trim() !== ''),
)

watch(dirty, (value) => emit('dirty', value), { immediate: true })

const issue = computed(() => (attempted.value ? draftIssue(props.setting, draft.value) : null))
const heading = computed(() =>
  editable.value
    ? t('crud.editTitle', { area: t('environmentSettings.columns.key') })
    : t('environmentSettings.columns.key'),
)

const history = useQuery({
  queryKey: versionsKey(props.setting.key),
  queryFn: () => askJoobySettingsApi.versions(props.setting.key),
  retry: false,
})

const versionRows = computed<VersionRow[]>(() =>
  (history.data.value ?? []).map((version) => {
    const action = t(settingActionKeys[version.actionId] ?? settingActionKeys[1]!)

    return {
      version: version.version,
      versionText: `v${version.version}`,
      actionText:
        version.revertedFromVersion === null
          ? action
          : `${action} (${t('askJoobySettings.revertedFrom', { version: version.revertedFromVersion })})`,
      valueText: version.value ?? t('askJoobySettings.defaultValue'),
      createdUser: version.createdUser ?? '',
      whenText: formatWhen(version.createdDate, dateTime),
      changeNote: version.changeNote ?? '',
      revertable: editable.value && version.value !== null,
    }
  }),
)

const versionColumns = computed(() => settingVersionColumns({ t }))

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
  toasts.success(`${message} ${t('askJoobySettings.takesEffect', { seconds: props.cacheSeconds })}`)
  void client.invalidateQueries({ queryKey: queryKeys.service('AskJoobySetting') })
  emit('done')
}

const save = useMutation({
  mutationFn: () =>
    askJoobySettingsApi.set(
      props.setting.key,
      draft.value.trim(),
      note.value,
      props.setting.latestVersion,
    ),
  onMutate: () => {
    reasons.value = []
  },
  onSuccess: () => succeeded(t('askJoobySettings.saved')),
  onError: failure,
})

const reset = useMutation({
  mutationFn: () =>
    askJoobySettingsApi.reset(props.setting.key, note.value, props.setting.latestVersion),
  onMutate: () => {
    reasons.value = []
  },
  onSuccess: () => succeeded(t('askJoobySettings.resetDone')),
  onError: failure,
})

const revert = useMutation({
  mutationFn: (version: number) =>
    askJoobySettingsApi.revert(props.setting.key, version, note.value, props.setting.latestVersion),
  onMutate: () => {
    reasons.value = []
  },
  onSuccess: () => succeeded(t('askJoobySettings.revertDone')),
  onError: failure,
})

const pending = computed(
  () => save.isPending.value || reset.isPending.value || revert.isPending.value,
)

function submit(): void {
  attempted.value = true

  if (draftIssue(props.setting, draft.value) === null) save.mutate()
}
</script>

<template>
  <section class="card card-border border-base-300 bg-base-100">
    <header
      class="flex flex-wrap items-center gap-3 rounded-t-box border-b-2 border-b-accent bg-primary px-5 py-3 text-primary-content"
    >
      <FilePenLine aria-hidden="true" class="size-5" />
      <h3 class="text-base font-semibold">{{ heading }}</h3>
      <span class="badge badge-sm font-mono" dir="auto">{{ setting.key }}</span>
      <span
        v-if="!setting.editable"
        key="locked"
        class="badge badge-sm"
        data-testid="setting-locked"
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
        data-testid="setting-reasons"
      >
        <ul class="flex flex-col gap-1">
          <li v-for="(reason, index) in reasons" :key="index" dir="auto">{{ reason }}</li>
        </ul>
      </ApiAlert>

      <ApiAlert
        v-if="setting.note !== 'None'"
        key="note"
        kind="warning"
        class="text-sm"
        data-testid="setting-note"
      >
        {{ t(`askJoobySettings.notes.${setting.note}`) }}
      </ApiAlert>

      <p class="text-sm">{{ setting.description }}</p>

      <fieldset class="fieldset">
        <label class="label" :for="valueId">{{ t('ruleBuilder.value') }}</label>
        <input
          v-if="setting.typeId === settingType.bool"
          :id="valueId"
          key="flag"
          type="checkbox"
          class="toggle toggle-sm toggle-primary"
          :checked="draft === 'True'"
          :disabled="!editable"
          data-testid="setting-input"
          @change="draft = ($event.target as HTMLInputElement).checked ? 'True' : 'False'"
        />
        <input
          v-else
          :id="valueId"
          key="text"
          v-model="draft"
          type="text"
          class="input input-sm w-44"
          :disabled="!editable"
          :aria-invalid="issue !== null"
          data-testid="setting-input"
        />
        <AskJoobySettingLimits :setting="setting" />
        <p
          v-if="issue !== null"
          key="issue"
          role="alert"
          class="text-xs text-error"
          data-testid="setting-issue"
        >
          {{
            t(`askJoobySettings.issues.${issue}`, {
              min: setting.min,
              max: setting.max,
              ceiling: setting.ceiling,
            })
          }}
        </p>
      </fieldset>

      <fieldset v-if="editable" key="reason" class="fieldset">
        <label class="label" for="setting-reason">{{ t('askJoobySettings.note') }}</label>
        <input
          id="setting-reason"
          v-model="note"
          type="text"
          maxlength="500"
          class="input input-sm w-full max-w-xl"
          :placeholder="t('askJoobySettings.notePlaceholder')"
          data-testid="setting-note-input"
        />
      </fieldset>

      <AskJoobyVersionHistory
        :columns="versionColumns"
        :rows="versionRows"
        :loading="history.isPending.value"
        :failed="history.isError.value"
        :failed-text="t('askJoobySettings.failed')"
        :busy="pending"
        testid="settings-version"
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
          v-if="editable && isOverridden(setting)"
          key="reset"
          type="button"
          class="btn btn-sm btn-error btn-outline"
          :disabled="pending"
          data-testid="setting-reset"
          @click="reset.mutate()"
        >
          <RotateCcw aria-hidden="true" class="size-4" />
          {{ t('askJoobySettings.reset') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          data-testid="setting-close"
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
          :disabled="!dirty || save.isPending.value"
          data-testid="setting-save"
          @click="submit"
        >
          <Save aria-hidden="true" class="size-4" />
          {{ t('askJoobySettings.save') }}
        </button>
      </div>
    </footer>
  </section>
</template>
