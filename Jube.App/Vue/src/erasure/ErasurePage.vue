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
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { Eraser, Info, ShieldAlert, TriangleAlert } from 'lucide-vue-next'
import PanelCard from '../components/PanelCard.vue'
import SearchCard from '../components/SearchCard.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { meQueryOptions } from '../auth/me'
import { useToasts } from '../stores/toasts'
import {
  canDecide,
  canRetract,
  erasureApi,
  erasureKey,
  erasurePermission,
  maximumKeyName,
  maximumKeyValue,
  maximumReason,
  subjectReady,
  type ErasurePreview,
} from './erasureApi'
import { queryKeys } from '../api/queryKeys'

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const held = computed(() =>
  Array.isArray(me.data.value?.permissions) ? me.data.value.permissions : [],
)
const user = computed(() => me.data.value?.userName ?? null)
const canRequest = computed(() => held.value.includes(erasurePermission.request))
const canApprove = computed(() => held.value.includes(erasurePermission.approve))

const requests = useQuery({
  queryKey: erasureKey,
  queryFn: () => erasureApi.list(),
  enabled: computed(() => canRequest.value || canApprove.value),
  staleTime: 10_000,
  retry: false,
})

const stateClass = (id: number) =>
  id === 3
    ? 'badge-success'
    : id === 4 || id === 6
      ? 'badge-error'
      : id === 5
        ? 'badge-ghost'
        : 'badge-warning'

const keyName = ref('')
const keyValue = ref('')
const reason = ref('')
const preview = ref<ErasurePreview | null>(null)
const notes = ref<Record<string, string>>({})
const ready = computed(() => subjectReady(keyName.value, keyValue.value))

useDirtyGuard(
  computed(
    () =>
      reason.value.trim() !== '' || Object.values(notes.value).some((note) => note.trim() !== ''),
  ),
  () => t('crud.leave'),
)

function runPreview(): void {
  previewing.mutate()
}

function refresh(): void {
  void client.invalidateQueries({ queryKey: queryKeys.service('Erasure') })
}

const previewing = useMutation({
  mutationFn: () => erasureApi.preview(keyName.value.trim(), keyValue.value.trim()),
  onSuccess: (result) => {
    preview.value = result
  },
  onError: (error) => toasts.apiError(error),
})

const requesting = useMutation({
  mutationFn: () =>
    erasureApi.request(keyName.value.trim(), keyValue.value.trim(), reason.value.trim()),
  onSuccess: () => {
    preview.value = null
    reason.value = ''
    toasts.success(t('erasure.recorded'))
    refresh()
  },
  onError: (error) => toasts.apiError(error),
})

const exporting = useMutation({
  mutationFn: () => erasureApi.export(keyName.value.trim(), keyValue.value.trim()),
  onSuccess: (bundle) => {
    const blob = new Blob([JSON.stringify(bundle, null, 2)], { type: 'application/json' })
    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    link.download = `subject-export-${Date.now()}.json`
    link.click()
    URL.revokeObjectURL(link.href)
    toasts.success(bundle.truncated ? t('erasure.truncated') : t('erasure.exported'))
  },
  onError: (error) => toasts.apiError(error),
})

const deciding = useMutation({
  mutationFn: (work: () => Promise<unknown>) => work(),
  onSuccess: () => {
    toasts.success(t('erasure.recorded'))
    refresh()
  },
  onError: (error) => toasts.apiError(error),
})

function approve(guid: string): void {
  deciding.mutate(async () => {
    await erasureApi.approve(guid, notes.value[guid]?.trim() || null)
    delete notes.value[guid]
  })
}

function reject(guid: string): void {
  deciding.mutate(async () => {
    await erasureApi.reject(guid, (notes.value[guid] ?? '').trim())
    delete notes.value[guid]
  })
}

function retract(guid: string): void {
  deciding.mutate(async () => {
    await erasureApi.retract(guid)
    delete notes.value[guid]
  })
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminErasure-page">
    <h1 class="sr-only">{{ t('erasure.title') }}</h1>

    <SearchCard
      v-if="canRequest"
      :title="t('erasure.subject')"
      :submit-label="t('erasure.preview')"
      submit-testid="erasure-preview"
      form-testid="erasure-subject"
      :busy="previewing.isPending.value"
      :disabled="!ready"
      :disabled-reason="t('erasure.needSubject')"
      @search="runPreview"
    >
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('erasure.keyName') }}</span>
        <input
          v-model="keyName"
          type="text"
          class="input input-sm w-full"
          :maxlength="maximumKeyName"
          :placeholder="t('erasure.keyName')"
          data-testid="erasure-key-name"
        />
      </label>
      <label class="flex min-w-0 flex-col gap-1 lg:col-span-3">
        <span class="label text-xs">{{ t('erasure.keyValue') }}</span>
        <input
          v-model="keyValue"
          type="text"
          class="input input-sm w-full"
          :maxlength="maximumKeyValue"
          :placeholder="t('erasure.keyValue')"
          data-testid="erasure-key-value"
        />
      </label>
      <template #secondary>
        <span class="inline-flex" :title="ready ? undefined : t('erasure.needSubject')">
          <button
            type="button"
            class="btn btn-sm"
            :disabled="!ready || exporting.isPending.value"
            data-testid="erasure-export"
            @click="exporting.mutate()"
          >
            {{ t('erasure.export') }}
          </button>
        </span>
      </template>
      <template #result>
        <div
          v-if="preview"
          role="note"
          class="alert alert-soft"
          :class="preview.refusalReasonId ? 'alert-error' : 'alert-info'"
          data-testid="erasure-preview-result"
        >
          <Info class="size-5" aria-hidden="true" />
          <span>
            {{
              preview.archiveRows > 0
                ? t('erasure.rows', { count: preview.archiveRows })
                : t('erasure.noRows')
            }}
            <span v-if="preview.refusalReasonId" class="font-semibold">
              {{ t(`erasure.refusals.${preview.refusalReasonId}`) }}
            </span>
          </span>
        </div>
      </template>
    </SearchCard>

    <PanelCard v-if="canRequest" :title="t('erasure.request')" :level="2">
      <template #icon>
        <Eraser class="size-4" />
      </template>
      <label class="flex min-w-0 flex-col gap-1">
        <span class="label text-xs">{{ t('erasure.reason') }}</span>
        <input
          v-model="reason"
          type="text"
          class="input input-sm w-full"
          :maxlength="maximumReason"
          :placeholder="t('erasure.reason')"
          data-testid="erasure-reason"
        />
      </label>
      <div class="flex justify-end">
        <span
          class="inline-flex"
          :title="ready && reason.trim() ? undefined : t('erasure.needReason')"
        >
          <button
            type="button"
            class="btn btn-sm btn-primary"
            :disabled="!ready || !reason.trim() || requesting.isPending.value"
            data-testid="erasure-request"
            @click="requesting.mutate()"
          >
            {{ t('erasure.request') }}
          </button>
        </span>
      </div>
    </PanelCard>

    <PanelCard :title="t('erasure.requests')" :hint="t('erasure.hint')" :level="2">
      <template #icon>
        <ShieldAlert class="size-4" />
      </template>
      <template #actions>
        <span class="badge badge-primary badge-sm font-mono tabular-nums">{{
          (requests.data.value ?? []).length
        }}</span>
      </template>

      <div v-if="requests.isError.value" role="alert" class="alert alert-error">
        <TriangleAlert class="size-5" aria-hidden="true" />
        <span>{{ t('erasure.failed') }}</span>
      </div>
      <div
        v-else-if="requests.isPending.value && (canRequest || canApprove)"
        class="flex flex-col gap-3"
        role="status"
      >
        <span class="sr-only">{{ t('crud.loading') }}</span>
        <div class="skeleton h-16 w-full"></div>
        <div class="skeleton h-16 w-full"></div>
      </div>
      <p
        v-else-if="(requests.data.value ?? []).length === 0"
        class="text-base-content/70 py-6 text-center text-sm"
        data-testid="erasure-empty"
      >
        {{ t('erasure.none') }}
      </p>

      <ul v-else class="flex flex-col gap-3">
        <li
          v-for="item in requests.data.value ?? []"
          :key="item.guid"
          class="rounded-box border-base-300 bg-base-200 flex min-w-0 flex-col gap-2 border p-3 text-sm"
          :data-testid="`erasure-${item.guid}`"
        >
          <div class="flex flex-wrap items-center gap-2">
            <span class="font-semibold">{{ item.keyName }}</span>
            <span class="font-mono">{{ item.keyValue }}</span>
            <span
              class="badge badge-sm"
              :class="stateClass(item.stateId)"
              :data-testid="`erasure-state-${item.guid}`"
              >{{ t(`erasure.states.${item.stateId}`) }}</span
            >
            <span v-if="item.refusalReasonId" class="text-error">{{
              t(`erasure.refusals.${item.refusalReasonId}`)
            }}</span>
            <span class="text-base-content/70 ms-auto text-xs">{{
              t('erasure.by', { user: item.requestedUser })
            }}</span>
          </div>
          <p class="text-base-content/70">{{ item.reason }}</p>
          <p v-if="item.stateId === 3" class="text-base-content/70 font-mono text-xs">
            {{
              t('erasure.removed', {
                archive: item.archiveRowsRemoved ?? 0,
                nodes: item.graphNodesRemoved ?? 0,
                edges: item.graphEdgesRemoved ?? 0,
                cases: item.casePayloadsNulled ?? 0,
              })
            }}
          </p>

          <input
            v-if="canApprove && canDecide(item, user)"
            v-model="notes[item.guid]"
            type="text"
            class="input input-sm w-full"
            :maxlength="maximumReason"
            :placeholder="t('erasure.decision')"
            :aria-label="t('erasure.decision')"
            :data-testid="`erasure-note-${item.guid}`"
          />
          <div class="flex flex-wrap justify-end gap-2">
            <button
              v-if="canRetract(item, user) && canRequest"
              type="button"
              class="btn btn-sm"
              :data-testid="`erasure-retract-${item.guid}`"
              @click="retract(item.guid)"
            >
              {{ t('erasure.retract') }}
            </button>
            <template v-if="canApprove && canDecide(item, user)">
              <button
                type="button"
                class="btn btn-sm"
                :disabled="!(notes[item.guid] ?? '').trim()"
                :data-testid="`erasure-reject-${item.guid}`"
                @click="reject(item.guid)"
              >
                {{ t('erasure.reject') }}
              </button>
              <button
                type="button"
                class="btn btn-sm btn-primary"
                :data-testid="`erasure-approve-${item.guid}`"
                @click="approve(item.guid)"
              >
                {{ t('erasure.approve') }}
              </button>
            </template>
          </div>
        </li>
      </ul>
    </PanelCard>
  </section>
</template>
