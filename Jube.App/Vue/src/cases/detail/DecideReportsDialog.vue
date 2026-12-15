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
import { computed, reactive, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { FileText } from 'lucide-vue-next'
import { describeApiError } from '../../api/problems'
import { queryKeys } from '../../api/queryKeys'
import { meQueryOptions } from '../../auth/me'
import ApprovalDecisionCard, {
  type DecisionCardAction,
} from '../../components/ApprovalDecisionCard.vue'
import PanelCard from '../../components/PanelCard.vue'
import { useToasts } from '../../stores/toasts'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import {
  isEditable,
  isValidJsonObject,
  maximumMessage,
  maximumReference,
  mayDownload,
  mayWithdraw,
  reportPermission,
  reportsApi,
  reportsKey,
  reportState,
  type CaseReport,
} from './reportsApi'
import { refusalText } from './refusalText'
import type { CaseDetail } from './types'

const props = defineProps<{
  open: boolean
  detail: CaseDetail
  canFile: boolean
  canApprove: boolean
  focus: string
}>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const held = computed(() => {
  const granted: number[] = []

  if (props.canFile) granted.push(reportPermission.file)
  if (props.canApprove) granted.push(reportPermission.approve)

  return granted
})

const reports = useQuery({
  queryKey: computed(() => reportsKey(props.detail.id)),
  queryFn: () => reportsApi.list(props.detail.id),
  staleTime: 15_000,
  retry: false,
})

const profiles = useQuery({
  queryKey: [...queryKeys.service('CaseReportProfile'), 'list'] as const,
  queryFn: () => reportsApi.profiles(),
  enabled: computed(() => props.canFile),
  staleTime: 60_000,
  retry: false,
})

const profileName = ref('')
const reportCode = ref('')
const problem = ref('')
const fields = reactive<Record<string, string>>({})
const references = reactive<Record<string, string>>({})
const kinds = reactive<Record<string, number>>({})
const messages = reactive<Record<string, string>>({})
const paths = reactive<Record<string, string>>({})

function clear(record: Record<string, unknown>): void {
  for (const key of Object.keys(record)) delete record[key]
}

function seed(): void {
  clear(fields)
  clear(references)
  clear(kinds)
  clear(messages)
  clear(paths)
  problem.value = ''
  decisionNote.value = ''
  reportCode.value = ''
  profileName.value = profiles.data.value?.[0]?.name ?? ''

  for (const report of reports.data.value ?? []) fields[report.guid] = report.fieldsJson
}

watch(
  () => props.open,
  (open) => {
    if (open) seed()
  },
)

watch(
  () => reports.data.value,
  (list) => {
    if (!props.open) return

    for (const report of list ?? [])
      if (!(report.guid in fields)) fields[report.guid] = report.fieldsJson
  },
)

watch(
  () => profiles.data.value,
  (list) => {
    if (props.open && !profileName.value && list && list.length > 0)
      profileName.value = list[0]!.name
  },
)

const ordered = computed(() =>
  [...(reports.data.value ?? [])].sort(
    (a, b) => Number(b.guid === props.focus) - Number(a.guid === props.focus),
  ),
)

const decisionNote = ref('')

function noted(event: Event): void {
  decisionNote.value = (event.target as HTMLInputElement).value
}

const dirty = computed(
  () =>
    decisionNote.value.trim() !== '' ||
    reportCode.value.trim() !== '' ||
    (reports.data.value ?? []).some(
      (report) =>
        (fields[report.guid] ?? report.fieldsJson) !== report.fieldsJson ||
        (references[report.guid] ?? '').trim() !== '' ||
        (kinds[report.guid] ?? 1) !== 1 ||
        (messages[report.guid] ?? '').trim() !== '' ||
        (paths[report.guid] ?? '').trim() !== '',
    ),
)

const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

const stateKeys = [1, 2, 3, 4, 5, 6, 7, 8]

function refresh(): void {
  void client.invalidateQueries({ queryKey: queryKeys.service('CaseReport') })
}

function refused(error: unknown): void {
  const fallback = describeApiError(error, {
    failed: t('caseDetail.decide.refused'),
    refused: t('caseDetail.decide.refused'),
  })[0]

  problem.value = refusalText(error, fallback ?? t('caseDetail.decide.refused'))
}

const step = ref<(() => Promise<CaseReport>) | null>(null)
const closesOnSuccess = ref(false)
let settleDraft: (report: CaseReport) => void = () => {}

const stepper = useMutation({
  mutationFn: () => (step.value ? step.value() : Promise.reject(new Error('none'))),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: (report) => {
    settleDraft(report)
    toasts.success(t('caseDetail.reports.recorded'))
    refresh()

    if (closesOnSuccess.value) emit('close')
  },
  onError: refused,
})

const start = useMutation({
  mutationFn: () => reportsApi.start(props.detail.id, profileName.value, reportCode.value.trim()),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: () => {
    reportCode.value = ''
    toasts.success(t('caseDetail.reports.recorded'))
    refresh()
  },
  onError: refused,
})

function go(
  work: () => Promise<CaseReport>,
  closes = false,
  settle: (report: CaseReport) => void = () => {},
): void {
  settleDraft = settle
  step.value = work
  closesOnSuccess.value = closes
  stepper.mutate()
}

function save(report: CaseReport): void {
  go(
    () => reportsApi.save(report.guid, fields[report.guid] ?? '{}'),
    false,
    (saved) => {
      if (saved?.fieldsJson !== undefined) fields[report.guid] = saved.fieldsJson
    },
  )
}

function validate(report: CaseReport): void {
  go(() => reportsApi.validate(report.guid))
}

function requestApproval(report: CaseReport): void {
  go(() => reportsApi.requestApproval(report.guid))
}

function decide(report: CaseReport, action: DecisionCardAction, note: string): void {
  const text = note.trim()

  if (action === 'approve')
    go(
      () => reportsApi.approve(report.guid, text || null),
      props.focus === report.guid,
      () => (decisionNote.value = ''),
    )
  else if (action === 'reject') {
    if (text === '') problem.value = t('caseDetail.reports.rejectNeedsNote')
    else
      go(
        () => reportsApi.reject(report.guid, text),
        props.focus === report.guid,
        () => (decisionNote.value = ''),
      )
  }
}

function recordSubmission(report: CaseReport): void {
  go(
    () => reportsApi.recordSubmission(report.guid, (references[report.guid] ?? '').trim()),
    false,
    () => delete references[report.guid],
  )
}

function recordFeedback(report: CaseReport): void {
  go(
    () =>
      reportsApi.recordFeedback(
        report.guid,
        kinds[report.guid] ?? 1,
        messages[report.guid]?.trim() || null,
        paths[report.guid]?.trim() || null,
      ),
    false,
    () => {
      delete kinds[report.guid]
      delete messages[report.guid]
      delete paths[report.guid]
    },
  )
}

function newVersion(report: CaseReport): void {
  go(() => reportsApi.newVersion(report.guid))
}

function withdraw(report: CaseReport): void {
  go(() => reportsApi.withdraw(report.guid))
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="lg"
    :title="t('caseDetail.reports.title')"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="dirty"
    :loading="reports.isPending.value"
    :icon="FileText"
    testid="case-reports-dialog"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('caseDetail.reports.hint') }}</p>
    <p v-if="reports.isError.value" role="alert" class="text-sm">
      {{ t('caseDetail.reports.failed') }}
    </p>
    <p
      v-else-if="ordered.length === 0"
      class="text-sm text-base-content/70"
      data-testid="case-reports-empty"
    >
      {{ t('caseDetail.reports.none') }}
    </p>

    <PanelCard
      v-for="report in ordered"
      :key="report.guid"
      compact
      class="min-w-0"
      :title="`${report.reportCode} ${report.profileName} (${report.profileVersion})`"
      :data-testid="`case-report-${report.guid}`"
    >
      <div class="flex min-w-0 flex-col gap-2">
        <div class="flex flex-wrap items-center gap-2 text-sm">
          <span class="badge badge-sm" :data-testid="`case-report-state-${report.guid}`">{{
            stateKeys.includes(report.stateId)
              ? t(`caseDetail.reports.states.${report.stateId}`)
              : ''
          }}</span>
          <bdi v-if="report.fiuReference" class="text-base-content/70"
            >{{ report.fiuReference }}
          </bdi>
        </div>

        <div
          v-if="report.stateId === reportState.pendingApproval && canApprove"
          key="decision"
          @input="noted"
        >
          <ApprovalDecisionCard
            prefix="case-report"
            :suffix="report.guid"
            :busy="stepper.isPending.value"
            @decide="(action, note) => decide(report, action, note)"
          />
        </div>

        <template v-if="isEditable(report) && canFile">
          <textarea
            v-model="fields[report.guid]"
            class="textarea textarea-sm w-full font-mono"
            rows="5"
            dir="ltr"
            :aria-label="t('caseDetail.reports.fields')"
            :data-testid="`case-report-fields-${report.guid}`"
          ></textarea>
          <div class="flex flex-wrap gap-2">
            <button
              type="button"
              class="btn btn-sm"
              :disabled="!isValidJsonObject(fields[report.guid] ?? '')"
              :data-testid="`case-report-save-${report.guid}`"
              @click="save(report)"
            >
              {{ t('caseDetail.reports.save') }}
            </button>
            <button
              v-if="report.stateId === reportState.draft"
              type="button"
              class="btn btn-sm btn-primary"
              :data-testid="`case-report-validate-${report.guid}`"
              @click="validate(report)"
            >
              {{ t('caseDetail.reports.validate') }}
            </button>
            <button
              v-if="report.stateId === reportState.validated"
              type="button"
              class="btn btn-sm btn-primary"
              :data-testid="`case-report-request-${report.guid}`"
              @click="requestApproval(report)"
            >
              {{ t('caseDetail.reports.requestApproval') }}
            </button>
          </div>
        </template>

        <ul
          v-if="report.issues.length > 0 && report.stateId === reportState.draft"
          class="list-disc ps-5 text-sm text-error"
          :aria-label="t('caseDetail.reports.issues')"
          :data-testid="`case-report-issues-${report.guid}`"
        >
          <li v-for="(issue, index) in report.issues" :key="index">
            {{ issue.message }}
            <span v-if="issue.path" class="font-mono text-xs"> ({{ issue.path }})</span>
          </li>
        </ul>

        <div v-if="report.stateId === reportState.approved && canFile" class="join w-full">
          <input
            v-model="references[report.guid]"
            type="text"
            class="input input-sm join-item min-w-0 grow"
            :maxlength="maximumReference"
            :placeholder="t('caseDetail.reports.fiuReference')"
            :aria-label="t('caseDetail.reports.fiuReference')"
            :data-testid="`case-report-reference-${report.guid}`"
          />
          <button
            type="button"
            class="btn btn-sm join-item"
            :disabled="!(references[report.guid] ?? '').trim()"
            :data-testid="`case-report-submit-${report.guid}`"
            @click="recordSubmission(report)"
          >
            {{ t('caseDetail.reports.recordSubmission') }}
          </button>
        </div>

        <div
          v-if="
            (report.stateId === reportState.submitted ||
              report.stateId === reportState.acknowledged) &&
            canFile
          "
          class="flex flex-col gap-1"
        >
          <select
            v-model="kinds[report.guid]"
            class="select select-sm w-full"
            :aria-label="t('caseDetail.reports.feedbackKind')"
            :data-testid="`case-report-kind-${report.guid}`"
          >
            <option v-for="id in [1, 2, 3]" :key="id" :value="id">
              {{ t(`caseDetail.reports.kinds.${id}`) }}
            </option>
          </select>
          <input
            v-model="messages[report.guid]"
            type="text"
            class="input input-sm w-full"
            dir="auto"
            :maxlength="maximumMessage"
            :placeholder="t('caseDetail.reports.message')"
            :aria-label="t('caseDetail.reports.message')"
          />
          <input
            v-model="paths[report.guid]"
            type="text"
            class="input input-sm w-full"
            :placeholder="t('caseDetail.reports.fieldPath')"
            :aria-label="t('caseDetail.reports.fieldPath')"
          />
          <button
            type="button"
            class="btn btn-sm self-start"
            :disabled="!kinds[report.guid]"
            :data-testid="`case-report-feedback-${report.guid}`"
            @click="recordFeedback(report)"
          >
            {{ t('caseDetail.reports.recordFeedback') }}
          </button>
        </div>

        <div class="flex flex-wrap gap-2">
          <a
            v-if="mayDownload(report, held)"
            class="btn btn-sm"
            :href="reportsApi.downloadUrl(report.guid)"
            download
            :data-testid="`case-report-download-${report.guid}`"
            >{{ t('caseDetail.reports.download') }}</a
          >
          <button
            v-if="report.stateId === reportState.rejected && canFile"
            type="button"
            class="btn btn-sm"
            :data-testid="`case-report-new-version-${report.guid}`"
            @click="newVersion(report)"
          >
            {{ t('caseDetail.reports.newVersion') }}
          </button>
          <button
            v-if="mayWithdraw(report, held, me.data.value?.userName)"
            type="button"
            class="btn btn-sm btn-ghost"
            :data-testid="`case-report-withdraw-${report.guid}`"
            @click="withdraw(report)"
          >
            {{ t('caseDetail.reports.withdraw') }}
          </button>
        </div>

        <ul class="text-xs text-base-content/70">
          <li v-for="version in report.versions" :key="`v${version.version}`">
            {{
              t('caseDetail.reports.versionLine', {
                version: version.version,
                user: version.createdUser,
              })
            }}
          </li>
          <li v-for="(approval, index) in report.approvals" :key="`a${index}`">
            {{
              t('caseDetail.reports.approvalLine', {
                user: approval.createdUser,
                decision:
                  approval.decisionId === 1
                    ? t('caseDetail.reports.approved')
                    : t('caseDetail.reports.rejected'),
              })
            }}
            <span v-if="approval.note" dir="auto"> - {{ approval.note }}</span>
          </li>
          <li v-for="(item, index) in report.feedback" :key="`f${index}`">
            {{ t(`caseDetail.reports.kinds.${item.kindId}`) }}
            <span v-if="item.message" dir="auto"> - {{ item.message }}</span>
            <span v-if="item.fieldPath" class="font-mono"> ({{ item.fieldPath }})</span>
          </li>
        </ul>
      </div>
    </PanelCard>

    <PanelCard
      v-if="canFile"
      key="start"
      compact
      class="min-w-0"
      :title="t('caseDetail.reports.start')"
    >
      <p v-if="(profiles.data.value ?? []).length === 0" class="text-sm text-base-content/70">
        {{ t('caseDetail.reports.noProfiles') }}
      </p>
      <div v-else class="join w-full">
        <select
          v-model="profileName"
          class="select select-sm join-item"
          :aria-label="t('caseDetail.reports.profile')"
          data-testid="case-report-profile"
        >
          <option v-for="profile in profiles.data.value" :key="profile.name" :value="profile.name">
            {{ profile.name }}
          </option>
        </select>
        <input
          v-model="reportCode"
          type="text"
          class="input input-sm join-item min-w-0 grow"
          maxlength="50"
          :placeholder="t('caseDetail.reports.code')"
          :aria-label="t('caseDetail.reports.code')"
          data-testid="case-report-code"
        />
        <button
          type="button"
          class="btn btn-sm join-item"
          :disabled="!profileName || !reportCode.trim() || start.isPending.value"
          data-testid="case-report-start"
          @click="start.mutate()"
        >
          {{ t('caseDetail.reports.start') }}
        </button>
      </div>
    </PanelCard>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-reports-close" @click="dismiss">
        {{ t('crud.close') }}
      </button>
    </template>
  </DecideDialog>
</template>
