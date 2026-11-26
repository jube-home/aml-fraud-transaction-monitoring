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
import { useFormat } from '../composables/useFormat'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { History, Pencil, Plus, Save, Trash2, X } from 'lucide-vue-next'
import { ApiError } from '../api/useApi'
import { validationReasons } from '../api/problems'
import ApiAlert from '../components/ApiAlert.vue'
import PanelCard from '../components/PanelCard.vue'
import { useToasts } from '../stores/toasts'
import {
  draftIssue,
  draftOf,
  emptyDraft,
  promptAdditionAction,
  promptAdditionsApi,
  promptAdditionsKey,
  promptAdditionVersionsKey,
  type PromptAddition,
  type PromptAdditionDraft,
  type PromptAdditionVersion,
} from './promptAdditionsApi'
import { queryKeys } from '../api/queryKeys'

const props = defineProps<{ tenant: number | null }>()

const { t } = useI18n()
const { dateTime } = useFormat()
const toasts = useToasts()
const client = useQueryClient()

const loaded = useQuery({
  queryKey: computed(() => promptAdditionsKey(props.tenant)),
  queryFn: () => promptAdditionsApi.list(props.tenant),
  retry: false,
})

const draft = ref<PromptAdditionDraft>(emptyDraft())
const editing = ref<PromptAddition | null>(null)
const attempted = ref(false)
const failureText = ref('')
const historyGuid = ref<string | null>(null)
const removing = ref<PromptAddition | null>(null)

const canWrite = computed(() => loaded.data.value?.canWrite === true)
const limits = computed(() => ({
  maximumBodyCharacters: loaded.data.value?.maximumBodyCharacters ?? 2000,
  maximumDescriptionCharacters: loaded.data.value?.maximumDescriptionCharacters ?? 500,
}))
const issue = computed(() => (attempted.value ? draftIssue(draft.value, limits.value) : null))

const history = useQuery({
  queryKey: computed(() => promptAdditionVersionsKey(props.tenant, historyGuid.value ?? '')),
  queryFn: () => promptAdditionsApi.versions(props.tenant, historyGuid.value!),
  enabled: computed(() => historyGuid.value !== null),
  retry: false,
})
const versions = computed<PromptAdditionVersion[]>(() => history.data.value ?? [])

function scopeLabel(scope: string): string {
  if (scope === 'All') return t('promptAdditions.scopeAll')

  if (scope === 'Narrative') return t('promptAdditions.scopeNarrative')

  if (scope === 'Triage') return t('promptAdditions.scopeTriage')

  return scope
}

function failure(error: unknown): void {
  if (error instanceof ApiError && (error.kind === 'validation' || error.kind === 'conflict')) {
    const reason = error.kind === 'validation' ? validationReasons(error, '')[0] : error.body

    if (typeof reason === 'string' && reason !== '') {
      failureText.value = reason

      return
    }
  }

  toasts.apiError(error)
}

function finished(message: string): void {
  toasts.success(message)
  failureText.value = ''
  draft.value = emptyDraft()
  editing.value = null
  removing.value = null
  attempted.value = false
  void client.invalidateQueries({ queryKey: queryKeys.service('AskJoobyPromptAddition') })
}

const save = useMutation({
  mutationFn: () =>
    editing.value === null
      ? promptAdditionsApi.create(props.tenant, draft.value)
      : promptAdditionsApi.update(
          props.tenant,
          editing.value.guid,
          draft.value,
          editing.value.version,
        ),
  onSuccess: () => finished(t('promptAdditions.saved')),
  onError: failure,
})

const remove = useMutation({
  mutationFn: (addition: PromptAddition) =>
    promptAdditionsApi.remove(
      props.tenant,
      addition.guid,
      draft.value.changeNote,
      addition.version,
    ),
  onSuccess: () => finished(t('promptAdditions.deleted')),
  onError: failure,
})

const revert = useMutation({
  mutationFn: ({ addition, version }: { addition: PromptAddition; version: number }) =>
    promptAdditionsApi.revert(props.tenant, addition.guid, version, '', addition.version),
  onSuccess: () => finished(t('promptAdditions.reverted')),
  onError: failure,
})

const toggle = useMutation({
  mutationFn: (addition: PromptAddition) =>
    promptAdditionsApi.update(
      props.tenant,
      addition.guid,
      { ...draftOf(addition), active: !addition.active },
      addition.version,
    ),
  onSuccess: (_, addition) =>
    finished(addition.active ? t('promptAdditions.retired') : t('promptAdditions.activated')),
  onError: failure,
})

function submit(): void {
  attempted.value = true

  if (draftIssue(draft.value, limits.value) === null) save.mutate()
}

function edit(addition: PromptAddition): void {
  editing.value = addition
  draft.value = draftOf(addition)
  failureText.value = ''
  attempted.value = false
}

function cancel(): void {
  editing.value = null
  draft.value = emptyDraft()
  failureText.value = ''
  attempted.value = false
}

function toggleHistory(addition: PromptAddition): void {
  historyGuid.value = historyGuid.value === addition.guid ? null : addition.guid
}

function when(value: string | null): string {
  if (value === null) return ''

  const date = new Date(value)

  return Number.isNaN(date.getTime()) ? value : dateTime(date)
}

function actionLabel(actionId: number): string {
  if (actionId === promptAdditionAction.delete) return t('promptAdditions.actionDelete')

  if (actionId === promptAdditionAction.revert) return t('promptAdditions.actionRevert')

  return t('promptAdditions.actionSet')
}
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="prompt-additions">
    <ApiAlert kind="info" data-testid="prompt-additions-note">{{
      t('promptAdditions.note')
    }}</ApiAlert>

    <ApiAlert v-if="loaded.isError.value" key="failed" data-testid="prompt-additions-failed">
      {{ t('promptAdditions.failed') }}
    </ApiAlert>

    <div
      v-else-if="loaded.isLoading.value"
      key="loading"
      class="skeleton h-48 w-full"
      role="status"
      :aria-label="t('crud.loading')"
      data-testid="prompt-additions-loading"
    ></div>

    <div v-else-if="loaded.data.value" key="loaded" class="flex min-w-0 flex-col gap-4">
      <p
        class="flex flex-wrap gap-x-4 gap-y-1 text-sm text-base-content/80"
        data-testid="prompt-additions-summary"
      >
        <span>{{
          t('promptAdditions.used', {
            used: loaded.data.value.activeCharacters,
            total: loaded.data.value.maximumTotalCharacters,
          })
        }}</span>
        <span v-if="loaded.data.value.hash" data-testid="prompt-additions-hash">
          {{ t('promptAdditions.hash') }}
          <code class="font-mono">{{ loaded.data.value.hash }}</code>
        </span>
        <span v-else data-testid="prompt-additions-no-hash">{{
          t('promptAdditions.noneActive')
        }}</span>
      </p>

      <PanelCard
        v-if="canWrite"
        :title="editing === null ? t('promptAdditions.add') : t('promptAdditions.edit')"
        :level="2"
        compact
        data-testid="prompt-additions-editor"
      >
        <template #icon>
          <Plus class="size-4" />
        </template>
        <div class="flex min-w-0 flex-col gap-3">
          <label class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('promptAdditions.scope') }}</span>
            <select
              v-model="draft.scope"
              class="select select-sm w-72"
              data-testid="prompt-additions-scope"
            >
              <option v-for="scope in loaded.data.value.scopes" :key="scope" :value="scope">
                {{ scopeLabel(scope) }}
              </option>
            </select>
          </label>
          <label class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('promptAdditions.body') }}</span>
            <textarea
              v-model="draft.body"
              class="textarea w-full"
              rows="5"
              :maxlength="loaded.data.value.maximumBodyCharacters + 200"
              :aria-invalid="issue === 'noBody' || issue === 'longBody'"
              data-testid="prompt-additions-body"
            ></textarea>
            <span class="text-xs text-base-content/70" data-testid="prompt-additions-count">
              {{
                t('promptAdditions.count', {
                  used: draft.body.trim().length,
                  total: loaded.data.value.maximumBodyCharacters,
                })
              }}
            </span>
          </label>
          <label class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('promptAdditions.description') }}</span>
            <textarea
              v-model="draft.description"
              class="textarea w-full"
              rows="2"
              :maxlength="loaded.data.value.maximumDescriptionCharacters"
              :aria-invalid="issue === 'longDescription'"
              data-testid="prompt-additions-description"
            ></textarea>
          </label>
          <label class="flex items-center gap-2">
            <input
              v-model="draft.active"
              type="checkbox"
              class="checkbox checkbox-sm"
              data-testid="prompt-additions-active"
            />
            <span class="text-sm">{{ t('promptAdditions.active') }}</span>
          </label>
          <label class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('askJoobySettings.note') }}</span>
            <input
              v-model="draft.changeNote"
              type="text"
              maxlength="500"
              class="input input-sm w-full max-w-xl"
              :placeholder="t('askJoobySettings.notePlaceholder')"
              data-testid="prompt-additions-note-input"
            />
          </label>
          <p
            v-if="issue !== null"
            role="alert"
            class="text-xs text-error"
            data-testid="prompt-additions-issue"
          >
            {{
              issue === 'noBody'
                ? t('promptAdditions.issueNoBody')
                : issue === 'longBody'
                  ? t('promptAdditions.issueLongBody', {
                      max: loaded.data.value.maximumBodyCharacters,
                    })
                  : t('promptAdditions.issueLongDescription', {
                      max: loaded.data.value.maximumDescriptionCharacters,
                    })
            }}
          </p>
          <p
            v-if="failureText"
            role="alert"
            class="text-xs text-error"
            data-testid="prompt-additions-error"
          >
            {{ failureText }}
          </p>
          <div class="flex flex-wrap gap-2">
            <button
              type="button"
              class="btn btn-sm btn-primary"
              :disabled="save.isPending.value"
              data-testid="prompt-additions-save"
              @click="submit"
            >
              <Save class="size-4" aria-hidden="true" />
              {{ t('askJoobySettings.save') }}
            </button>
            <button
              v-if="editing !== null"
              type="button"
              class="btn btn-sm"
              data-testid="prompt-additions-cancel"
              @click="cancel"
            >
              <X class="size-4" aria-hidden="true" />
              {{ t('promptAdditions.cancel') }}
            </button>
          </div>
        </div>
      </PanelCard>

      <PanelCard
        :title="t('promptAdditions.title')"
        :level="2"
        flush
        data-testid="prompt-additions-list"
      >
        <p
          v-if="loaded.data.value.additions.length === 0"
          class="px-3 py-4 text-sm text-base-content/70"
          data-testid="prompt-additions-empty"
        >
          {{ t('promptAdditions.empty') }}
        </p>
        <div
          v-for="addition in loaded.data.value.additions"
          :key="addition.guid"
          class="flex flex-col gap-2 border-t border-base-300 px-3 py-4 first:border-t-0"
          :data-testid="`prompt-additions-row-${addition.guid}`"
        >
          <div class="flex flex-wrap items-center gap-2">
            <span class="badge badge-sm badge-primary">{{ scopeLabel(addition.scope) }}</span>
            <span
              class="badge badge-sm"
              :class="addition.active ? 'badge-success' : 'badge-ghost'"
              :data-testid="`prompt-additions-state-${addition.guid}`"
            >
              {{
                addition.active
                  ? t('promptAdditions.stateActive')
                  : t('promptAdditions.stateRetired')
              }}
            </span>
            <span class="font-mono text-xs">{{ `v${addition.version}` }}</span>
            <span class="text-xs text-base-content/70">{{ addition.updatedUser }}</span>
            <span class="text-xs text-base-content/70">{{ when(addition.updatedDate) }}</span>
          </div>
          <p
            class="whitespace-pre-wrap text-sm"
            :data-testid="`prompt-additions-text-${addition.guid}`"
          >
            {{ addition.body }}
          </p>
          <p v-if="addition.description" class="text-xs italic text-base-content/70">
            {{ addition.description }}
          </p>
          <div class="flex flex-wrap gap-2">
            <template v-if="canWrite">
              <button
                type="button"
                class="btn btn-xs"
                :data-testid="`prompt-additions-edit-${addition.guid}`"
                @click="edit(addition)"
              >
                <Pencil class="size-3" aria-hidden="true" />
                {{ t('promptAdditions.edit') }}
              </button>
              <button
                type="button"
                class="btn btn-xs"
                :disabled="toggle.isPending.value"
                :data-testid="`prompt-additions-toggle-${addition.guid}`"
                @click="toggle.mutate(addition)"
              >
                {{ addition.active ? t('promptAdditions.retire') : t('promptAdditions.activate') }}
              </button>
              <button
                type="button"
                class="btn btn-xs btn-error btn-outline"
                :data-testid="`prompt-additions-delete-${addition.guid}`"
                @click="removing = addition"
              >
                <Trash2 class="size-3" aria-hidden="true" />
                {{ t('promptAdditions.delete') }}
              </button>
            </template>
            <button
              type="button"
              class="btn btn-xs btn-ghost"
              :aria-expanded="historyGuid === addition.guid"
              :data-testid="`prompt-additions-history-${addition.guid}`"
              @click="toggleHistory(addition)"
            >
              <History class="size-3" aria-hidden="true" />
              {{ t('askJoobySettings.history') }}
            </button>
          </div>

          <div
            v-if="removing?.guid === addition.guid"
            class="alert alert-warning flex-wrap"
            :data-testid="`prompt-additions-confirm-${addition.guid}`"
          >
            <span>{{ t('promptAdditions.confirmDelete') }}</span>
            <button
              type="button"
              class="btn btn-xs btn-error"
              :disabled="remove.isPending.value"
              :data-testid="`prompt-additions-confirm-yes-${addition.guid}`"
              @click="remove.mutate(addition)"
            >
              {{ t('promptAdditions.delete') }}
            </button>
            <button type="button" class="btn btn-xs" @click="removing = null">
              {{ t('promptAdditions.cancel') }}
            </button>
          </div>

          <div
            v-if="historyGuid === addition.guid"
            class="flex flex-col gap-1 rounded-field bg-base-200 p-3 text-sm"
            :data-testid="`prompt-additions-versions-${addition.guid}`"
          >
            <p v-if="versions.length === 0" class="text-xs text-base-content/70">
              {{ t('askJoobySettings.noHistory') }}
            </p>
            <div
              v-for="version in versions"
              :key="version.version"
              class="flex flex-wrap items-center gap-2"
              :data-testid="`prompt-additions-version-${addition.guid}-${version.version}`"
            >
              <span class="font-mono text-xs">{{ `v${version.version}` }}</span>
              <span class="badge badge-sm badge-outline">{{ actionLabel(version.actionId) }}</span>
              <span class="badge badge-sm badge-ghost">{{ scopeLabel(version.scope) }}</span>
              <span class="text-xs text-base-content/70">{{ version.createdUser }}</span>
              <span class="text-xs text-base-content/70">{{ when(version.createdDate) }}</span>
              <span v-if="version.revertedFromVersion !== null" class="text-xs">{{
                t('askJoobySettings.revertedFrom', { version: version.revertedFromVersion })
              }}</span>
              <span v-if="version.changeNote" class="text-xs italic">{{ version.changeNote }}</span>
              <span
                v-if="version.body"
                class="w-full whitespace-pre-wrap text-xs text-base-content/80"
                >{{ version.body }}</span
              >
              <button
                v-if="
                  canWrite &&
                  version.body !== null &&
                  version.actionId !== promptAdditionAction.delete &&
                  version.version !== addition.version
                "
                type="button"
                class="btn btn-xs"
                :disabled="revert.isPending.value"
                :data-testid="`prompt-additions-revert-${addition.guid}-${version.version}`"
                @click="revert.mutate({ addition, version: version.version })"
              >
                {{ t('askJoobySettings.revert') }}
              </button>
            </div>
          </div>
        </div>
      </PanelCard>
    </div>
  </div>
</template>
