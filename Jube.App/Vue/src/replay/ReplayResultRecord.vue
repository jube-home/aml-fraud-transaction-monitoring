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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRouter } from 'vue-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import {
  ClipboardCheck,
  FolderOpen,
  Info,
  MessageSquareText,
  Scale,
  TriangleAlert,
} from 'lucide-vue-next'
import CasePeek from '../cases/CasePeek.vue'
import PanelCard from '../components/PanelCard.vue'
import { useDirtyGuard } from '../composables/useDirtyGuard'
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { useFormat } from '../composables/useFormat'
import { useCollapsedCards } from '../preferences/useCollapsedCards'
import { useToasts } from '../stores/toasts'
import {
  maximumNote,
  nextToAudit,
  outcomeKey,
  replayApi,
  replayDispositions,
  replayKey,
  replayNotesKey,
  replayResultsKey,
  toneClass,
  verdictTone,
} from './replayApi'

const props = defineProps<{ guid: string; resultId: number }>()

const emit = defineEmits<{ open: [id: number]; back: [] }>()

const { t } = useI18n()
const format = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const router = useRouter()
const cards = useCollapsedCards()

const peekCard = 'replayResult:case'
const peekToggled = ref<boolean | null>(null)
const peeking = computed(() => peekToggled.value ?? cards.isOpen(peekCard, true))

function peekWasToggled(event: Event): void {
  peekToggled.value = (event.target as HTMLDetailsElement).open
  cards.toggled(peekCard, event, false, true)
}

const loaded = useQuery({
  queryKey: computed(() => replayResultsKey(props.guid)),
  queryFn: () => replayApi.results(props.guid),
  retry: false,
})

const notes = useQuery({
  queryKey: computed(() => replayNotesKey(props.resultId)),
  queryFn: () => replayApi.notes(props.resultId),
  retry: false,
})

const result = computed(
  () => loaded.data.value?.results.find((row) => row.id === props.resultId) ?? null,
)
const missing = computed(() => loaded.isSuccess.value && result.value === null)
const next = computed(() => nextToAudit(loaded.data.value?.results ?? [], props.resultId))

const disposition = ref<number | null>(null)
const saved = ref<number | null>(null)
const note = ref('')

watch(
  () => result.value?.dispositionId,
  (now) => {
    disposition.value = now ?? null
    saved.value = null
  },
  { immediate: true },
)

const changed = computed(
  () =>
    disposition.value !== null &&
    disposition.value !== (saved.value ?? result.value?.dispositionId ?? null),
)
const noteReady = computed(
  () => note.value.trim().length > 0 && note.value.trim().length <= maximumNote,
)

const dirty = computed(() => changed.value || note.value.trim() !== '')
const discard = useDiscardAsk()

useDirtyGuard(dirty, () => t('crud.leave'))

async function openNext(id: number): Promise<void> {
  if (dirty.value && !(await discard())) return

  emit('open', id)
}

function joined(...parts: (string | null)[]): string {
  return parts.filter((part) => part !== null && part !== '').join(' · ')
}

const save = useMutation({
  mutationFn: () => replayApi.setDisposition(props.resultId, disposition.value ?? 0),
  onSuccess: () => {
    saved.value = disposition.value
    toasts.success(t('crud.saved'))
    void client.invalidateQueries({ queryKey: replayKey })
  },
  onError: (error) => toasts.apiError(error),
})

const add = useMutation({
  mutationFn: () => replayApi.addNote(props.resultId, note.value.trim()),
  onSuccess: () => {
    note.value = ''
    toasts.success(t('replay.audit.noteAdded'))
    void client.invalidateQueries({ queryKey: replayKey })
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="replay-result">
    <p
      v-if="loaded.isError.value || missing"
      key="failed"
      role="alert"
      class="alert alert-error text-sm"
      data-testid="replay-result-failed"
    >
      <TriangleAlert class="size-5" aria-hidden="true" />
      <span>{{ t('replay.result.failed') }}</span>
    </p>

    <div
      v-else-if="loaded.isPending.value"
      key="loading"
      class="skeleton h-64 w-full"
      role="status"
      :aria-label="t('crud.loading')"
    ></div>

    <template v-else-if="result">
      <PanelCard key="case" :title="t('replay.result.caseTitle')" :level="2">
        <template #icon>
          <FolderOpen class="size-4" />
        </template>
        <template #actions>
          <RouterLink
            class="btn btn-sm ms-auto"
            :to="{ name: 'caseDetail', params: { caseId: result.caseId } }"
            data-testid="replay-result-case"
          >
            {{ t('replay.result.openCase') }}
          </RouterLink>
        </template>

        <dl class="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-1 text-sm">
          <dt class="text-secondary">{{ t('replay.result.key') }}</dt>
          <dd dir="auto">{{ joined(result.caseKey, result.caseKeyValue) }}</dd>
          <dt class="text-secondary">{{ t('replay.result.workflow') }}</dt>
          <dd dir="auto">{{ result.caseWorkflowName ?? '–' }}</dd>
          <dt class="text-secondary">{{ t('replay.result.created') }}</dt>
          <dd>{{ result.caseCreatedDate ? format.dateTime(result.caseCreatedDate) : '–' }}</dd>
          <dt class="text-secondary">{{ t('replay.result.cutOff') }}</dt>
          <dd>{{ format.dateTime(result.asOfDate) }}</dd>
          <dt class="text-secondary">{{ t('replay.result.closed') }}</dt>
          <dd dir="auto">
            {{
              joined(
                result.closedDate ? format.dateTime(result.closedDate) : '–',
                result.closedUser,
              )
            }}
          </dd>
        </dl>
      </PanelCard>

      <details
        key="peek"
        class="collapse collapse-arrow border border-base-300 bg-base-100"
        data-testid="replay-result-peek"
        :open="peekToggled ?? cards.isOpen(peekCard, true)"
        @toggle="peekWasToggled($event)"
      >
        <summary class="collapse-title min-h-0 py-2 text-sm font-semibold">
          {{ t('replay.result.peek') }}
        </summary>
        <div class="collapse-content flex min-w-0 flex-col gap-3">
          <p class="text-sm text-base-content/70" data-testid="replay-result-peek-note">
            {{ t('replay.result.peekNote') }}
          </p>
          <CasePeek
            v-if="peeking"
            :case-id="result.caseId"
            read-only
            @open="(caseId) => router.push({ name: 'caseDetail', params: { caseId } })"
          />
        </div>
      </details>

      <PanelCard key="outcomes" :title="t('replay.result.outcomes')" :level="2">
        <template #icon>
          <Scale class="size-4" />
        </template>
        <template #actions>
          <span
            class="badge badge-sm ms-auto"
            :class="toneClass('badge', verdictTone(result.verdictId))"
            data-testid="replay-result-verdict"
            >{{ t(`replay.verdicts.${result.verdictId}`) }}</span
          >
        </template>

        <div class="grid gap-3 sm:grid-cols-2">
          <div class="rounded-box border border-base-300 p-3">
            <div class="text-xs text-secondary">{{ t('replay.result.human') }}</div>
            <div class="text-lg font-semibold" data-testid="replay-result-human">
              {{ t(`replay.outcomes.${outcomeKey(result.humanOutcomeId)}`) }}
            </div>
          </div>
          <div class="rounded-box border border-base-300 p-3">
            <div class="text-xs text-secondary">{{ t('replay.result.agent') }}</div>
            <div class="text-lg font-semibold" data-testid="replay-result-agent">
              {{ t(`replay.outcomes.${outcomeKey(result.recommendedOutcomeId)}`) }}
            </div>
          </div>
        </div>

        <div
          role="note"
          class="alert alert-soft alert-info items-start text-sm"
          data-testid="replay-result-guide"
        >
          <Info class="size-5" aria-hidden="true" />
          <span>{{ t(`replay.guide.${result.verdictId}`) }}</span>
        </div>

        <div class="flex flex-col gap-2">
          <h3 class="text-sm heading-title">{{ t('replay.result.reason') }}</h3>
          <p
            v-if="result.rationale"
            key="reason"
            dir="auto"
            class="text-sm whitespace-pre-wrap"
            data-testid="replay-result-reason"
          >
            {{ result.rationale }}
          </p>
          <p
            v-else
            key="none"
            class="text-sm text-base-content/70"
            data-testid="replay-result-no-reason"
          >
            {{
              result.recommendedOutcomeId === null
                ? t('replay.result.noAnswer')
                : t('replay.result.noReason')
            }}
          </p>
        </div>

        <div v-if="result.evidence.length > 0" key="evidence" class="flex flex-col gap-2">
          <h3 class="text-sm heading-title">{{ t('replay.result.evidence') }}</h3>
          <ul class="list-disc ps-5 text-sm" data-testid="replay-result-evidence">
            <li v-for="(citation, index) in result.evidence" :key="index" dir="auto">
              {{ citation }}
            </li>
          </ul>
        </div>
      </PanelCard>

      <PanelCard
        key="audit"
        :title="t('replay.audit.title')"
        :level="2"
        :hint="t('replay.audit.hint')"
      >
        <template #icon>
          <ClipboardCheck class="size-4" />
        </template>

        <fieldset class="fieldset" data-testid="replay-disposition">
          <legend class="label text-xs">{{ t('replay.audit.disposition') }}</legend>
          <div class="flex flex-wrap gap-4">
            <label
              v-for="id in replayDispositions"
              :key="id"
              class="flex items-center gap-2 text-sm"
            >
              <input
                v-model.number="disposition"
                type="radio"
                class="radio radio-sm"
                name="replay-disposition"
                :value="id"
                :data-testid="`replay-disposition-${id}`"
              />
              <span>{{ t(`replay.dispositions.${id}`) }}</span>
            </label>
          </div>
        </fieldset>

        <p
          v-if="result.dispositionId !== null"
          key="by"
          class="text-xs text-base-content/70"
          data-testid="replay-disposition-by"
        >
          {{
            t('replay.audit.by', {
              user: result.dispositionUser ?? '',
              when: result.dispositionDate ? format.dateTime(result.dispositionDate) : '',
            })
          }}
        </p>

        <div class="flex flex-wrap justify-end gap-2">
          <button
            v-if="next !== undefined"
            type="button"
            class="btn btn-sm"
            data-testid="replay-result-next"
            @click="openNext(next)"
          >
            {{ t('replay.audit.next') }}
          </button>
          <button
            type="button"
            class="btn btn-sm btn-primary"
            :disabled="!changed || save.isPending.value"
            data-testid="replay-disposition-save"
            @click="save.mutate()"
          >
            {{ t('crud.save') }}
          </button>
        </div>
      </PanelCard>

      <PanelCard key="notes" :title="t('replay.audit.notesTitle')" :level="2">
        <template #icon>
          <MessageSquareText class="size-4" />
        </template>
        <template #actions>
          <span class="badge badge-sm font-mono tabular-nums" data-testid="replay-notes-count">{{
            (notes.data.value ?? []).length
          }}</span>
        </template>

        <p v-if="notes.isError.value" key="failed" role="alert" class="alert alert-error text-sm">
          {{ t('replay.audit.notesFailed') }}
        </p>
        <p
          v-else-if="(notes.data.value ?? []).length === 0"
          key="none"
          class="text-sm text-base-content/70"
          data-testid="replay-notes-empty"
        >
          {{ t('replay.audit.notesNone') }}
        </p>
        <ol v-else key="list" class="flex flex-col gap-2" data-testid="replay-notes">
          <li
            v-for="entry in notes.data.value"
            :key="entry.id"
            class="rounded-box border border-base-300 p-3"
          >
            <div class="text-xs text-base-content/70">
              {{ joined(entry.createdUser, format.dateTime(entry.createdDate)) }}
            </div>
            <p dir="auto" class="text-sm whitespace-pre-wrap">{{ entry.note }}</p>
          </li>
        </ol>

        <label class="flex flex-col gap-1">
          <span class="label text-xs">{{ t('replay.audit.note') }}</span>
          <textarea
            v-model="note"
            class="textarea w-full"
            rows="3"
            :maxlength="maximumNote"
            data-testid="replay-note"
          ></textarea>
        </label>
        <div class="flex justify-end">
          <button
            type="button"
            class="btn btn-sm btn-primary"
            :disabled="!noteReady || add.isPending.value"
            data-testid="replay-note-add"
            @click="add.mutate()"
          >
            {{ t('replay.audit.addNote') }}
          </button>
        </div>
      </PanelCard>
    </template>
  </div>
</template>
