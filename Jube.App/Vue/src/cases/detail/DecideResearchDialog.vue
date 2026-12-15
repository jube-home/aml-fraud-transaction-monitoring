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
import { useMutation, useQueryClient } from '@tanstack/vue-query'
import { Plus, Search, X } from 'lucide-vue-next'
import PanelCard from '../../components/PanelCard.vue'
import { useToasts } from '../../stores/toasts'
import { attachFiles, type FailedFile } from './attachFiles'
import CaseFilesCard from './CaseFilesCard.vue'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import FailedFilesCard from './FailedFilesCard.vue'
import { splitFieldErrors } from './fieldErrors'
import { operationsApi } from './operationsApi'
import { refusalText } from './refusalText'
import {
  emptySource,
  isBlank,
  maximumFindingsLength,
  maximumSources,
  maximumTitleLength,
  maximumTopicLength,
  sourceProblem,
  sourcesValid,
  toCitations,
  type SourceRow,
} from './researchSources'
import type { CaseDetail } from './types'
import { queryKeys } from '../../api/queryKeys'
import TablePort from '../../components/TablePort.vue'

const props = defineProps<{
  open: boolean
  detail: CaseDetail
}>()

const emit = defineEmits<{ close: [] }>()

interface AttachState {
  researchId: number
  total: number
  failed: FailedFile[]
}

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const topic = ref('')
const findings = ref('')
const sources = ref<SourceRow[]>([])
const files = ref<File[]>([])
const fieldProblems = ref<Record<string, string>>({})
const rowProblems = ref<Record<number, string>>({})
const problem = ref('')
const partial = ref<AttachState | null>(null)
let sentRows: number[] = []

watch(
  () => props.open,
  (open) => {
    if (open) {
      topic.value = ''
      findings.value = ''
      sources.value = [emptySource()]
      files.value = []
      fieldProblems.value = {}
      rowProblems.value = {}
      problem.value = ''
      partial.value = null
    }
  },
)

function attach(researchId: number, chosen: File[]): Promise<FailedFile[]> {
  return attachFiles(
    {
      caseKey: props.detail.caseKey ?? '',
      caseKeyValue: props.detail.caseKeyValue ?? '',
      caseId: props.detail.id,
      caseResearchId: researchId,
    },
    chosen,
    t('caseDetail.decide.attachFailed'),
  )
}

function refresh(): void {
  void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
}

function showRefusal(error: unknown): void {
  const names = ['Topic', 'Findings', 'Sources']

  for (let index = 0; index < sentRows.length; index++) {
    names.push(`Sources[${index}].Url`, `Sources[${index}].Title`)
  }

  const split = splitFieldErrors(error, names)
  const rows: Record<number, string> = {}

  sentRows.forEach((key, index) => {
    const messages = [
      split.fields[`Sources[${index}].Title`],
      split.fields[`Sources[${index}].Url`],
    ]
      .filter((message) => message !== undefined)
      .join(' ')

    if (messages !== '') rows[key] = messages
  })

  fieldProblems.value = split.fields
  rowProblems.value = rows
  problem.value =
    Object.keys(split.fields).length > 0
      ? split.rest.join(' ')
      : refusalText(error, t('caseDetail.decide.researchFailed'))
}

const save = useMutation({
  mutationFn: async () => {
    const chosen = [...files.value]
    const sent = sources.value.filter((row) => !isBlank(row))

    sentRows = sent.map((row) => row.key)

    const saved = await operationsApi.addResearch({
      caseId: props.detail.id,
      topic: topic.value.trim(),
      findings: findings.value.trim(),
      sources: toCitations(sent),
    })

    return { researchId: saved.id, total: chosen.length, failed: await attach(saved.id, chosen) }
  },
  onMutate: () => {
    fieldProblems.value = {}
    rowProblems.value = {}
    problem.value = ''
  },
  onSuccess: (state) => {
    refresh()

    if (state.failed.length > 0) {
      partial.value = state

      return
    }

    toasts.success(t('caseDetail.decide.researchAdded'))
    emit('close')
  },
  onError: showRefusal,
})

const retry = useMutation({
  mutationFn: async (state: AttachState) => ({
    ...state,
    failed: await attach(
      state.researchId,
      state.failed.map((entry) => entry.file),
    ),
  }),
  onSuccess: (state) => {
    refresh()

    if (state.failed.length > 0) {
      partial.value = state

      return
    }

    toasts.success(t('caseDetail.decide.researchAdded'))
    emit('close')
  },
})

function addSource(): void {
  if (sources.value.length < maximumSources) sources.value = [...sources.value, emptySource()]
}

function removeSource(key: number): void {
  sources.value = sources.value.filter((row) => row.key !== key)
}

function edited(key: number): void {
  if (rowProblems.value[key] === undefined) return

  const rest = { ...rowProblems.value }

  delete rest[key]
  rowProblems.value = rest
}

function rowReason(row: SourceRow): string {
  const found = sourceProblem(row)

  if (found === null) return rowProblems.value[row.key] ?? ''

  return t(`caseDetail.decide.sourceProblem.${found}`, { max: maximumTitleLength })
}

const missing = computed(() =>
  [
    topic.value.trim() === '' ? t('caseDetail.decide.researchTopic') : '',
    findings.value.trim() === '' ? t('caseDetail.decide.researchFindings') : '',
  ].filter((name) => name !== ''),
)

const reason = computed(() => {
  if (missing.value.length > 0) {
    return t('caseDetail.decide.researchMissing', { fields: missing.value.join(', ') })
  }

  return sourcesValid(sources.value) ? '' : t('caseDetail.decide.researchSourcesWrong')
})

const canSave = computed(() => reason.value === '' && !save.isPending.value)
const full = computed(() => sources.value.length >= maximumSources)

const dirty = computed(
  () =>
    partial.value === null &&
    (topic.value.trim() !== '' ||
      findings.value.trim() !== '' ||
      files.value.length > 0 ||
      sources.value.some((row) => !isBlank(row))),
)

const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

function submit(): void {
  if (canSave.value) save.mutate()
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="lg"
    :title="t('caseDetail.decide.researchTitle')"
    :subtitle="subtitle"
    :problem="problem"
    :icon="Search"
    testid="case-research-dialog"
    :dirty="dirty"
    @close="emit('close')"
  >
    <FailedFilesCard
      v-if="partial"
      key="partial"
      prefix="case-research"
      :title="
        t('caseDetail.decide.researchAttachedSome', {
          n: partial.total - partial.failed.length,
          m: partial.total,
        })
      "
      :failed="partial.failed"
    />

    <form
      v-else
      id="case-research-form"
      key="form"
      class="flex min-w-0 flex-col gap-4"
      data-testid="case-decide-research"
      novalidate
      @submit.prevent="submit()"
    >
      <PanelCard compact class="min-w-0" :title="t('caseDetail.decide.researchWhat')">
        <fieldset class="fieldset">
          <label class="label" for="case-research-topic">{{
            t('caseDetail.decide.researchTopic')
          }}</label>
          <input
            id="case-research-topic"
            v-model="topic"
            type="text"
            class="input input-sm w-full"
            :maxlength="maximumTopicLength"
            :placeholder="t('caseDetail.decide.researchTopicPlaceholder')"
            data-testid="case-research-topic"
          />
          <p v-if="fieldProblems.Topic" class="label whitespace-normal text-error" role="alert">
            {{ fieldProblems.Topic }}
          </p>
        </fieldset>
        <fieldset class="fieldset">
          <label class="label" for="case-research-findings">{{
            t('caseDetail.decide.researchFindings')
          }}</label>
          <textarea
            id="case-research-findings"
            v-model="findings"
            class="textarea min-h-40 w-full"
            :maxlength="maximumFindingsLength"
            :placeholder="t('caseDetail.decide.researchFindingsPlaceholder')"
            dir="auto"
            data-testid="case-research-findings"
          ></textarea>
          <p v-if="fieldProblems.Findings" class="label whitespace-normal text-error" role="alert">
            {{ fieldProblems.Findings }}
          </p>
          <span class="label ms-auto font-mono text-xs">{{
            t('caseDetail.decide.noteCount', { n: findings.length, max: maximumFindingsLength })
          }}</span>
        </fieldset>
      </PanelCard>
      <PanelCard
        compact
        class="min-w-0"
        :title="t('caseDetail.decide.researchSources')"
        :hint="t('caseDetail.cardHints.sources')"
        data-testid="case-research-sources-editor"
      >
        <template #actions>
          <button
            type="button"
            class="btn btn-sm ms-auto"
            :disabled="full"
            :title="full ? t('caseDetail.decide.sourcesLimit', { max: maximumSources }) : undefined"
            data-testid="case-research-source-add"
            @click="addSource"
          >
            <Plus class="size-4" aria-hidden="true" />
            {{ t('caseDetail.decide.addSource') }}
          </button>
        </template>
        <p
          v-if="full"
          key="limit"
          class="text-xs text-base-content/70"
          data-testid="case-research-sources-limit"
        >
          {{ t('caseDetail.decide.sourcesLimit', { max: maximumSources }) }}
        </p>
        <p v-if="fieldProblems.Sources" key="many" class="text-sm text-error" role="alert">
          {{ fieldProblems.Sources }}
        </p>
        <TablePort>
          <table class="table table-sm table-zebra table-pin-rows jube-table">
            <thead>
              <tr>
                <th class="w-52">
                  {{ t('caseDetail.decide.sourceColumns.title') }}
                </th>
                <th class="px-1 text-base-content">
                  {{ t('caseDetail.decide.sourceColumns.address') }}
                </th>
                <th class="w-40">
                  {{ t('caseDetail.decide.sourceColumns.retrieved') }}
                </th>
                <td class="w-8"></td>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="(row, index) in sources"
                :key="row.key"
                class="align-top"
                data-testid="case-research-source"
              >
                <td class="px-1">
                  <input
                    v-model="row.title"
                    type="text"
                    class="input input-sm w-full min-w-36"
                    :maxlength="maximumTitleLength"
                    :placeholder="t('caseDetail.decide.sourceTitlePlaceholder')"
                    :aria-label="t('caseDetail.decide.sourceTitle', { n: index + 1 })"
                    data-testid="case-research-source-title"
                    @input="edited(row.key)"
                  />
                </td>
                <td class="px-1">
                  <input
                    v-model="row.url"
                    type="url"
                    class="input input-sm w-full min-w-48"
                    :placeholder="t('caseDetail.decide.sourceUrlPlaceholder')"
                    :aria-label="t('caseDetail.decide.sourceUrl', { n: index + 1 })"
                    :aria-invalid="rowReason(row) !== ''"
                    :aria-describedby="
                      rowReason(row) !== '' ? `case-research-source-error-${row.key}` : undefined
                    "
                    data-testid="case-research-source-url"
                    @input="edited(row.key)"
                  />
                  <p
                    v-if="rowReason(row) !== ''"
                    :id="`case-research-source-error-${row.key}`"
                    class="pt-1 text-xs text-error"
                    role="alert"
                    data-testid="case-research-source-error"
                  >
                    {{ rowReason(row) }}
                  </p>
                </td>
                <td class="px-1">
                  <input
                    v-model="row.retrieved"
                    type="date"
                    class="input input-sm w-full min-w-36"
                    :aria-label="t('caseDetail.decide.sourceRetrieved', { n: index + 1 })"
                    data-testid="case-research-source-date"
                  />
                </td>
                <td class="px-1">
                  <button
                    type="button"
                    class="btn btn-ghost btn-sm btn-square"
                    :aria-label="t('caseDetail.decide.removeSource', { n: index + 1 })"
                    data-testid="case-research-source-remove"
                    @click="removeSource(row.key)"
                  >
                    <X class="size-4" aria-hidden="true" />
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </TablePort>
      </PanelCard>
    </form>

    <template #aside>
      <CaseFilesCard
        v-if="!partial"
        key="files"
        prefix="case-research"
        :files="files"
        :help="t('caseDetail.decide.researchAttachHint')"
        @change="files = $event"
      />
    </template>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-research-cancel" @click="dismiss">
        {{ partial ? t('caseDetail.decide.done') : t('caseDetail.decide.cancel') }}
      </button>
      <button
        v-if="partial"
        key="retry"
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="retry.isPending.value"
        data-testid="case-research-retry"
        @click="retry.mutate(partial!)"
      >
        {{ t('caseDetail.decide.retry') }}
      </button>
      <div v-else key="add" class="tooltip tooltip-left" :data-tip="reason || undefined">
        <button
          type="submit"
          form="case-research-form"
          class="btn btn-sm btn-primary"
          :disabled="!canSave"
          :title="reason || undefined"
          data-testid="case-research-add"
        >
          {{ t('caseDetail.decide.addResearch') }}
        </button>
      </div>
    </template>
  </DecideDialog>
</template>
