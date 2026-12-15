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
import { useDiscardAsk } from '../../composables/useDiscardAsk'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { FolderOpen, Trash2 } from 'lucide-vue-next'
import { queryKeys } from '../../api/queryKeys'
import PanelCard from '../../components/PanelCard.vue'
import { useToasts } from '../../stores/toasts'
import DecideDialog from '../detail/DecideDialog.vue'
import { refusalText } from '../detail/refusalText'
import { journalApi } from './api'
import { serialiseFilter } from './filter'
import { journalHost } from './journalHost'
import { mergeText, viewPatch } from './saved'
import {
  defaultJournalState,
  defaultLimitKmh,
  defaultMinimumKilometres,
  type JournalState,
} from './state'
import type { SavedView } from './types'

const props = defineProps<{
  open: boolean
  caseId: number
  state: JournalState
  subtitle: string
}>()

const emit = defineEmits<{ close: []; load: [patch: Partial<JournalState>] }>()

const { t } = useI18n()
const toasts = useToasts()
const queryClient = useQueryClient()

const viewName = ref('')
const problem = ref('')

const saved = useQuery({
  queryKey: computed(() => ['service', 'Case', 'keyjournal', 'replays', props.caseId] as const),
  queryFn: () => journalApi.replays(props.caseId),
  staleTime: 30_000,
  retry: false,
})

const views = computed(() => saved.data.value?.replays ?? [])

watch(
  () => views.value.length,
  (count) => {
    journalHost.views = count
  },
  { immediate: true },
)

watch(
  () => props.open,
  (open) => {
    if (!open) return

    viewName.value = ''
    problem.value = ''
  },
  { immediate: true },
)

function invalidate(): void {
  void queryClient.invalidateQueries({
    queryKey: [...queryKeys.service('Case'), 'keyjournal', 'replays'],
  })
}

const saving = useMutation({
  mutationFn: (name: string) =>
    journalApi.saveReplay({
      caseId: props.caseId,
      name,
      days: props.state.days,
      merge: mergeText(props.state.merge),
      filter: serialiseFilter(props.state.filter),
      limitKmh: props.state.speed === defaultLimitKmh ? undefined : props.state.speed,
      minimumKilometres:
        props.state.distance === defaultMinimumKilometres ? undefined : props.state.distance,
      impossibleOnly: props.state.improbable ? true : undefined,
      showAll: props.state.all ? true : undefined,
      lens: props.state.lens === defaultJournalState.lens ? undefined : props.state.lens,
    }),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: () => {
    toasts.success(t('journal.views.done'))
    viewName.value = ''
    invalidate()
    emit('close')
  },
  onError: (error) => {
    problem.value = refusalText(error, t('caseDetail.decide.refused'))
  },
})

const deleting = useMutation({
  mutationFn: (guid: string) => journalApi.deleteReplay(guid),
  onSuccess: () => {
    toasts.success(t('journal.views.removed'))
    invalidate()
  },
  onError: (error) => toasts.apiError(error),
})

const discard = useDiscardAsk()

async function load(view: SavedView): Promise<void> {
  if (viewName.value.trim() !== '' && !(await discard())) return

  emit('load', viewPatch(view))
  emit('close')
}

function submitSave(): void {
  const name = viewName.value.trim()

  if (name !== '' && !saving.isPending.value) saving.mutate(name)
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="md"
    :title="t('journal.views.label')"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="viewName.trim() !== ''"
    :icon="FolderOpen"
    autofocus="#journal-views-name"
    testid="journal-views-dialog"
    @close="emit('close')"
  >
    <form id="journal-views-form" class="flex min-w-0 flex-col" @submit.prevent="submitSave">
      <PanelCard compact class="min-w-0" :title="t('journal.views.title')">
        <p class="text-sm text-base-content/70">{{ t('journal.views.hint') }}</p>
        <label class="flex min-w-0 flex-col gap-1">
          <span class="text-xs">{{ t('journal.views.name') }}</span>
          <input
            id="journal-views-name"
            v-model="viewName"
            type="text"
            maxlength="100"
            dir="auto"
            class="input input-sm w-full"
            data-testid="journal-views-name"
          />
        </label>
      </PanelCard>
    </form>

    <PanelCard
      compact
      class="min-w-0"
      :title="t('journal.views.label')"
      :hint="t('journal.views.help')"
      data-testid="journal-views"
    >
      <p v-if="views.length === 0" key="none" class="text-sm" data-testid="journal-views-none">
        {{ t('journal.views.none') }}
      </p>
      <ul v-else key="list" class="flex min-w-0 flex-col gap-2">
        <li
          v-for="view in views"
          :key="view.guid"
          class="flex min-w-0 items-center justify-between gap-2"
          data-testid="journal-views-item"
        >
          <span class="flex min-w-0 flex-col">
            <span class="truncate text-sm font-semibold" dir="auto">{{ view.name }}</span>
            <span class="text-xs">{{ t('journal.window.days', { n: view.days }) }}</span>
          </span>
          <span class="flex shrink-0 gap-1">
            <button
              type="button"
              class="btn btn-sm"
              :aria-label="t('journal.views.open', { name: view.name })"
              data-testid="journal-views-load"
              @click="load(view)"
            >
              {{ t('journal.views.load') }}
            </button>
            <button
              type="button"
              class="btn btn-ghost btn-sm btn-square"
              :aria-label="t('journal.views.delete', { name: view.name })"
              :disabled="deleting.isPending.value"
              data-testid="journal-views-delete"
              @click="deleting.mutate(view.guid)"
            >
              <Trash2 class="size-4" aria-hidden="true" />
            </button>
          </span>
        </li>
      </ul>
    </PanelCard>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="journal-views-cancel" @click="dismiss">
        {{ t('journal.views.cancel') }}
      </button>
      <button
        type="submit"
        form="journal-views-form"
        class="btn btn-sm btn-primary"
        :disabled="viewName.trim() === '' || saving.isPending.value"
        data-testid="journal-views-apply"
      >
        <span
          v-if="saving.isPending.value"
          key="busy"
          class="loading loading-spinner loading-xs"
        ></span>
        {{ t('journal.views.save') }}
      </button>
    </template>
  </DecideDialog>
</template>
