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
import { FilePenLine, Save, Trash2, X } from 'lucide-vue-next'
import { queryKeys } from '../api/queryKeys'
import { validationReasons } from '../api/problems'
import { ApiError } from '../api/useApi'
import ApiAlert from '../components/ApiAlert.vue'
import { useFormat } from '../composables/useFormat'
import { useConfirmStore } from '../stores/confirm'
import { useToasts } from '../stores/toasts'
import { formatWhen, type VersionRow } from './askJoobySettingsApi'
import AskJoobyVersionHistory from './AskJoobyVersionHistory.vue'
import { actionLabel, additionVersionColumns, scopeLabel } from './promptAdditionsGrid'
import {
  draftIssue,
  draftOf,
  emptyDraft,
  promptAdditionAction,
  promptAdditionsApi,
  promptAdditionVersionsKey,
  type PromptAddition,
  type PromptAdditionDraft,
  type PromptAdditionList,
} from './promptAdditionsApi'

const props = defineProps<{ addition?: PromptAddition; list: PromptAdditionList }>()

const emit = defineEmits<{ dirty: [value: boolean]; done: []; close: [] }>()

const { t } = useI18n()
const { dateTime } = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const confirm = useConfirmStore()
const bodyId = `prompt-additions-body-${useId()}`
const descriptionId = `prompt-additions-description-${useId()}`
const noteId = `prompt-additions-note-${useId()}`

const draft = ref<PromptAdditionDraft>(props.addition ? draftOf(props.addition) : emptyDraft())
const attempted = ref(false)
const reasons = ref<string[]>([])

const canWrite = computed(() => props.list.canWrite)
const base = computed(() => (props.addition ? draftOf(props.addition) : emptyDraft()))
const dirty = computed(() => JSON.stringify(draft.value) !== JSON.stringify(base.value))
const limits = computed(() => ({
  maximumBodyCharacters: props.list.maximumBodyCharacters,
  maximumDescriptionCharacters: props.list.maximumDescriptionCharacters,
}))
const issue = computed(() => (attempted.value ? draftIssue(draft.value, limits.value) : null))
const heading = computed(() =>
  props.addition ? t('promptAdditions.edit') : t('promptAdditions.add'),
)

watch(dirty, (value) => emit('dirty', value), { immediate: true })

const history = useQuery({
  queryKey: promptAdditionVersionsKey(props.addition?.guid ?? ''),
  queryFn: () => promptAdditionsApi.versions(props.addition!.guid),
  enabled: props.addition !== undefined,
  retry: false,
})

const versionRows = computed<VersionRow[]>(() =>
  (history.data.value ?? []).map((version) => {
    const action = actionLabel(t, version.actionId)

    return {
      version: version.version,
      versionText: `v${version.version}`,
      actionText:
        version.revertedFromVersion === null
          ? action
          : `${action} (${t('askJoobySettings.revertedFrom', { version: version.revertedFromVersion })})`,
      valueText: version.body ?? '',
      scopeText: scopeLabel(t, version.scope),
      createdUser: version.createdUser ?? '',
      whenText: formatWhen(version.createdDate, dateTime),
      changeNote: version.changeNote ?? '',
      revertable:
        canWrite.value &&
        version.body !== null &&
        version.actionId !== promptAdditionAction.delete &&
        version.version !== props.addition?.version,
      detail: version.body ?? '',
    }
  }),
)

const versionColumns = computed(() => additionVersionColumns({ t }))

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
  toasts.success(message)
  void client.invalidateQueries({ queryKey: queryKeys.service('AskJoobyPromptAddition') })
  emit('done')
}

const save = useMutation({
  mutationFn: () =>
    props.addition
      ? promptAdditionsApi.update(props.addition.guid, draft.value, props.addition.version)
      : promptAdditionsApi.create(draft.value),
  onMutate: () => {
    reasons.value = []
  },
  onSuccess: () => succeeded(t('promptAdditions.saved')),
  onError: failure,
})

const remove = useMutation({
  mutationFn: () =>
    promptAdditionsApi.remove(
      props.addition!.guid,
      draft.value.changeNote,
      props.addition!.version,
    ),
  onMutate: () => {
    reasons.value = []
  },
  onSuccess: () => succeeded(t('promptAdditions.deleted')),
  onError: failure,
})

const revert = useMutation({
  mutationFn: (version: number) =>
    promptAdditionsApi.revert(props.addition!.guid, version, '', props.addition!.version),
  onMutate: () => {
    reasons.value = []
  },
  onSuccess: () => succeeded(t('promptAdditions.reverted')),
  onError: failure,
})

const pending = computed(
  () => save.isPending.value || remove.isPending.value || revert.isPending.value,
)

function submit(): void {
  attempted.value = true

  if (draftIssue(draft.value, limits.value) === null) save.mutate()
}

async function drop(): Promise<void> {
  if (
    !(await confirm.ask({
      title: t('crud.confirmTitle'),
      body: t('promptAdditions.confirmDelete'),
      confirmLabel: t('promptAdditions.delete'),
      cancelLabel: t('story.discard.cancel'),
    }))
  )
    return

  remove.mutate()
}
</script>

<template>
  <section class="card card-border border-base-300 bg-base-100">
    <header
      class="flex flex-wrap items-center gap-3 rounded-t-box border-b-2 border-b-accent bg-primary px-5 py-3 text-primary-content"
    >
      <FilePenLine aria-hidden="true" class="size-5" />
      <h3 class="text-base font-semibold">{{ heading }}</h3>
      <span v-if="addition" key="version" class="badge badge-sm font-mono">{{
        `v${addition.version}`
      }}</span>
    </header>

    <div class="isolate flex flex-col gap-4 p-5">
      <ApiAlert
        v-if="reasons.length > 0"
        key="reasons"
        class="text-sm"
        data-testid="prompt-additions-error"
      >
        <ul class="flex flex-col gap-1">
          <li v-for="(reason, index) in reasons" :key="index" dir="auto">{{ reason }}</li>
        </ul>
      </ApiAlert>

      <fieldset class="fieldset">
        <label class="label" for="prompt-additions-scope">{{ t('promptAdditions.scope') }}</label>
        <select
          id="prompt-additions-scope"
          v-model="draft.scope"
          class="select select-sm w-72"
          :disabled="!canWrite"
          data-testid="prompt-additions-scope"
        >
          <option v-for="scope in list.scopes" :key="scope" :value="scope">
            {{ scopeLabel(t, scope) }}
          </option>
        </select>
      </fieldset>

      <fieldset class="fieldset">
        <label class="label" :for="bodyId">{{ t('promptAdditions.body') }}</label>
        <textarea
          :id="bodyId"
          v-model="draft.body"
          class="textarea w-full"
          rows="5"
          :maxlength="list.maximumBodyCharacters + 200"
          :disabled="!canWrite"
          :aria-invalid="issue === 'noBody' || issue === 'longBody'"
          data-testid="prompt-additions-body"
        ></textarea>
        <p class="label justify-between">
          <span data-testid="prompt-additions-used">{{
            t('promptAdditions.used', {
              used: list.activeCharacters,
              total: list.maximumTotalCharacters,
            })
          }}</span>
          <span class="font-mono tabular-nums" data-testid="prompt-additions-count">{{
            t('caseDetail.checklist.override.counter', {
              n: draft.body.trim().length,
              max: list.maximumBodyCharacters,
            })
          }}</span>
        </p>
      </fieldset>

      <fieldset class="fieldset">
        <label class="label" :for="descriptionId">{{ t('promptAdditions.description') }}</label>
        <textarea
          :id="descriptionId"
          v-model="draft.description"
          class="textarea w-full"
          rows="2"
          :maxlength="list.maximumDescriptionCharacters"
          :disabled="!canWrite"
          :aria-invalid="issue === 'longDescription'"
          data-testid="prompt-additions-description"
        ></textarea>
      </fieldset>

      <fieldset class="fieldset">
        <label class="label gap-3 text-sm font-medium text-base-content">
          <input
            v-model="draft.active"
            type="checkbox"
            class="toggle toggle-sm toggle-primary"
            :disabled="!canWrite"
            data-testid="prompt-additions-active"
          />
          {{ t('promptAdditions.active') }}
        </label>
      </fieldset>

      <fieldset v-if="canWrite" key="reason" class="fieldset">
        <label class="label" :for="noteId">{{ t('askJoobySettings.note') }}</label>
        <input
          :id="noteId"
          v-model="draft.changeNote"
          type="text"
          maxlength="500"
          class="input input-sm w-full max-w-xl"
          :placeholder="t('askJoobySettings.notePlaceholder')"
          data-testid="prompt-additions-note-input"
        />
      </fieldset>

      <p
        v-if="issue !== null"
        key="issue"
        role="alert"
        class="text-xs text-error"
        data-testid="prompt-additions-issue"
      >
        {{
          issue === 'noBody'
            ? t('promptAdditions.issueNoBody')
            : issue === 'longBody'
              ? t('promptAdditions.issueLongBody', { max: list.maximumBodyCharacters })
              : t('promptAdditions.issueLongDescription', {
                  max: list.maximumDescriptionCharacters,
                })
        }}
      </p>

      <AskJoobyVersionHistory
        v-if="addition"
        key="history"
        :columns="versionColumns"
        :rows="versionRows"
        :loading="history.isPending.value"
        :failed="history.isError.value"
        :failed-text="t('promptAdditions.failed')"
        :busy="pending"
        testid="prompt-additions-version"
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
          v-if="addition && canWrite"
          key="delete"
          type="button"
          class="btn btn-sm btn-error btn-outline"
          :disabled="pending"
          data-testid="prompt-additions-delete"
          @click="drop"
        >
          <Trash2 aria-hidden="true" class="size-4" />
          {{ t('promptAdditions.delete') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-ghost"
          data-testid="prompt-additions-close"
          @click="emit('close')"
        >
          <X aria-hidden="true" class="size-4" />
          {{ t('crud.close') }}
        </button>
        <button
          v-if="canWrite"
          key="save"
          type="button"
          class="btn btn-sm btn-primary"
          :disabled="!dirty || save.isPending.value"
          data-testid="prompt-additions-save"
          @click="submit"
        >
          <Save aria-hidden="true" class="size-4" />
          {{ t('askJoobySettings.save') }}
        </button>
      </div>
    </footer>
  </section>
</template>
