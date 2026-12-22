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
import { computed, ref, shallowRef, useTemplateRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery } from '@tanstack/vue-query'
import { Funnel } from 'lucide-vue-next'
import { ApiError } from '../api/useApi'
import { roleAllocationApi } from '../roleAllocation/api'
import { useToasts } from '../stores/toasts'
import CaseFilterBuilder from '../components/CaseFilterBuilder.vue'
import type { CaseFilterValue } from '../components/caseFilterValue'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import DecideDialog from './detail/DecideDialog.vue'
import { isolate } from './isolate'
import { searchApi, type CaseSavedSearch } from './searchApi'
import { queryKeys } from '../api/queryKeys'

const props = defineProps<{ open: boolean; workflow: string; searchGuid: string | null }>()

const emit = defineEmits<{ close: []; saved: [guid: string]; deleted: [] }>()

const { t } = useI18n()
const toasts = useToasts()

const builder = useTemplateRef<{ getValue: () => CaseFilterValue }>('builder')

const name = ref('')
const sharedRole = ref('')
const value = ref<CaseFilterValue>()
const confirming = ref(false)
const seeded = ref<CaseSavedSearch>()
const loadedFilter = shallowRef<CaseFilterValue>()
const stored = ref(false)

function settle(next: CaseFilterValue): void {
  loadedFilter.value ??= next
  value.value = next
}

function differs(next: CaseFilterValue | undefined): boolean {
  const loaded = loadedFilter.value

  return (
    loaded !== undefined &&
    next !== undefined &&
    (next.filterJson !== loaded.filterJson || next.selectJson !== loaded.selectJson)
  )
}

const dirty = computed(
  () =>
    props.open &&
    !stored.value &&
    (name.value !== (seeded.value?.name ?? '') ||
      sharedRole.value !== (seeded.value?.sharedRoleRegistryGuid ?? '') ||
      differs(value.value)),
)

const existing = useQuery({
  queryKey: computed(() => ['service', 'Case', 'search', props.searchGuid] as const),
  queryFn: () => searchApi.get(props.searchGuid!),
  enabled: computed(() => props.open && props.searchGuid !== null),
  staleTime: 0,
  gcTime: 0,
})

const roles = useQuery({
  queryKey: [...queryKeys.service('Case'), 'roles'] as const,
  queryFn: roleAllocationApi.roles,
  enabled: computed(() => props.open),
  staleTime: 60_000,
})

const ready = computed(() => props.searchGuid === null || seeded.value !== undefined)

const canSave = computed(
  () => name.value.trim() !== '' && value.value?.valid === true && !saving.value,
)

watch(
  () => props.open,
  (open) => {
    if (open) {
      name.value = ''
      sharedRole.value = ''
      value.value = undefined
      seeded.value = undefined
      loadedFilter.value = undefined
      stored.value = false
    }
  },
)

watch(
  () => existing.data.value,
  (found) => {
    if (!found || seeded.value) return

    seeded.value = found
    name.value = found.name ?? ''
    sharedRole.value = found.sharedRoleRegistryGuid ?? ''
  },
)

const save = useMutation({
  mutationFn: () => {
    const current = builder.value?.getValue() ?? value.value

    if (!current?.valid) throw new Error(t('cases.editor.invalid'))

    const body = {
      caseWorkflowGuid: props.workflow,
      name: name.value.trim(),
      filterJson: current.filterJson,
      selectJson: current.selectJson,
      sharedRoleRegistryGuid: sharedRole.value === '' ? null : sharedRole.value,
    }

    return seeded.value
      ? searchApi.update({ ...body, guid: seeded.value.guid, version: seeded.value.version })
      : searchApi.create(body)
  },
  onSuccess: (saved) => {
    stored.value = true
    toasts.success(t('cases.editor.saved'))
    emit('saved', saved.guid)
  },
  onError: (error) =>
    error instanceof ApiError ? toasts.apiError(error) : toasts.error(error.message),
})

const remove = useMutation({
  mutationFn: () => searchApi.remove(props.searchGuid!),
  onSuccess: () => {
    confirming.value = false
    stored.value = true
    toasts.success(t('cases.editor.deleted'))
    emit('deleted')
  },
  onError: (error) => {
    confirming.value = false
    toasts.apiError(error)
  },
})

const saving = computed(() => save.isPending.value)

const initial = computed(() =>
  seeded.value
    ? {
        filterJson: seeded.value.filterJson ?? undefined,
        selectJson: seeded.value.selectJson ?? undefined,
      }
    : undefined,
)
</script>

<template>
  <DecideDialog
    :open="open"
    size="lg"
    :title="searchGuid === null ? t('cases.editor.new') : t('cases.editor.edit')"
    :icon="Funnel"
    testid="cases-editor-dialog"
    :dirty="dirty"
    autofocus="#cases-editor-name"
    @close="emit('close')"
  >
    <div
      v-if="searchGuid !== null && existing.isError.value"
      key="failed"
      role="alert"
      class="alert alert-error"
    >
      <span>{{ t('cases.editor.loadFailed') }}</span>
    </div>

    <div
      v-else-if="!ready"
      key="loading"
      class="flex flex-col gap-2"
      role="status"
      data-testid="cases-editor-loading"
    >
      <span class="sr-only">{{ t('cases.editor.loading') }}</span>
      <div class="skeleton h-10 w-full"></div>
      <div class="skeleton h-40 w-full"></div>
    </div>

    <template v-else>
      <div class="grid gap-3 sm:grid-cols-2">
        <fieldset class="fieldset">
          <label class="label" for="cases-editor-name">{{ t('cases.editor.name') }}</label>
          <input
            id="cases-editor-name"
            v-model="name"
            type="text"
            class="input input-sm w-full"
            maxlength="200"
            data-testid="cases-editor-name"
          />
        </fieldset>
        <fieldset class="fieldset">
          <label class="label" for="cases-editor-share">{{ t('cases.editor.share') }}</label>
          <select
            id="cases-editor-share"
            v-model="sharedRole"
            class="select select-sm w-full"
            :disabled="roles.isError.value"
            data-testid="cases-editor-share"
          >
            <option value="">{{ t('cases.editor.private') }}</option>
            <option v-if="roles.isError.value && sharedRole !== ''" key="kept" :value="sharedRole">
              {{ t('cases.editor.sharedKept') }}
            </option>
            <option v-for="role in roles.data.value ?? []" :key="role.guid" :value="role.guid">
              {{ role.name }}
            </option>
          </select>
          <p
            v-if="roles.isError.value"
            key="roles-refused"
            class="text-xs text-base-content/70"
            data-testid="cases-editor-share-refused"
          >
            {{ t('cases.editor.shareRefused') }}
          </p>
        </fieldset>
      </div>

      <CaseFilterBuilder
        ref="builder"
        :case-workflow="{ kind: 'guid', value: workflow }"
        :initial-value="initial"
        @change="value = $event"
        @settle="settle($event)"
      />
    </template>

    <template #footer="{ dismiss }">
      <button
        v-if="searchGuid !== null"
        key="delete"
        type="button"
        class="btn btn-error btn-sm"
        data-testid="cases-editor-delete"
        @click="confirming = true"
      >
        {{ t('cases.editor.delete') }}
      </button>
      <button type="button" class="btn btn-sm" data-testid="cases-editor-cancel" @click="dismiss">
        {{ t('cases.editor.cancel') }}
      </button>
      <button
        type="button"
        class="btn btn-primary btn-sm"
        :disabled="!canSave"
        data-testid="cases-editor-save"
        @click="save.mutate()"
      >
        {{ t('cases.editor.save') }}
      </button>
    </template>
  </DecideDialog>

  <ConfirmDialog
    id="cases-editor-delete"
    :open="confirming"
    :title="t('cases.editor.deleteTitle')"
    :body="t('cases.editor.deleteBody', { name: isolate(seeded?.name ?? name) })"
    :confirm-label="t('cases.editor.delete')"
    :cancel-label="t('cases.editor.cancel')"
    @confirm="remove.mutate()"
    @cancel="confirming = false"
  />
</template>
