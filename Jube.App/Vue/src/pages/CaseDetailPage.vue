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
import EntityRatingBadge from '../entityRisk/EntityRatingBadge.vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { useRouter, useRoute } from 'vue-router'
import { FastForward, Files, Lock, LockOpen } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import { queryKeys } from '../api/queryKeys'
import { useCanvasSections } from '../canvas/useCanvasSections'
import ApiAlert from '../components/ApiAlert.vue'
import HotkeyHint from '../hotkeys/HotkeyHint.vue'
import { useHotkey } from '../hotkeys/useHotkey'
import BackLink from '../components/BackLink.vue'
import CanvasIndex from '../components/CanvasIndex.vue'
import LoadingBlock from '../components/LoadingBlock.vue'
import PaneToggles from '../components/PaneToggles.vue'
import { usePanes } from '../composables/usePanes'
import CaseActionLauncher from '../cases/detail/CaseActionLauncher.vue'
import CanvasSection from '../components/CanvasSection.vue'
import { casesApi } from '../cases/api'
import CaseStatusBand from '../cases/detail/CaseStatusBand.vue'
import CaseSummaryBody from '../cases/CaseSummaryBody.vue'
import { caseDetailApi } from '../cases/detail/api'
import { useViewRefresh } from '../cases/detail/useViewRefresh'
import CaseKeyJournal from '../cases/journal/CaseKeyJournal.vue'
import CaseSuppressionSection from '../suppression/CaseSuppressionSection.vue'
import CaseDecide from '../cases/detail/CaseDecide.vue'
import CaseViews from '../cases/detail/CaseViews.vue'
import CaseHistorySection from '../cases/detail/CaseHistorySection.vue'
import ChecklistHistoryList from '../cases/checklist/ChecklistHistoryList.vue'
import { useCaseChecklistHistory } from '../cases/checklist/useCaseChecklist'
import CaseLede from '../cases/detail/CaseLede.vue'
import TallyGroup from '../components/TallyGroup.vue'
import CaseNarrativeBand from '../cases/detail/CaseNarrativeBand.vue'
import CaseNotesSection from '../cases/detail/CaseNotesSection.vue'
import CaseResearchSection from '../cases/detail/CaseResearchSection.vue'
import CaseDispatches from '../cases/detail/CaseDispatches.vue'
import CaseDecisions from '../cases/detail/CaseDecisions.vue'
import CaseProcesses from '../cases/detail/CaseProcesses.vue'
import CaseDecisionLog from '../cases/detail/CaseDecisionLog.vue'
import CaseFormEntries from '../cases/detail/CaseFormEntries.vue'
import CaseNetwork from '../cases/detail/CaseNetwork.vue'
import CaseDashboard from '../cases/detail/CaseDashboard.vue'
import CaseAssessment from '../cases/detail/CaseAssessment.vue'
import CaseSimilar from '../cases/detail/CaseSimilar.vue'
import { similarityApi, similarityKey, similaritySectionId } from '../cases/detail/similarityApi'
import { caseLabel, laneKeys } from '../cases/labels'
import { loadLastUsed } from '../cases/lastUsed'
import { probeRequest, stillFirstCandidate } from '../cases/nextCase'
import { defaultSort, defaultView, requestFor, type CasesPageState } from '../cases/pageState'
import CaseActionHost from '../cases/detail/CaseActionHost.vue'
import { useCaseActions } from '../cases/detail/useCaseActions'
import { useFormat } from '../composables/useFormat'
import { useJoobyPageContext } from '../composables/useJoobyPageContext'

const casesPermission = 1

const ids = [
  'dashboard',
  'summary',
  'journal',
  'network',
  'notes',
  'events',
  'forms',
  'messages',
] as const

const { t } = useI18n()
const panes = usePanes('case')

const columns = computed(() => {
  if (panes.left.value && panes.right.value)
    return 'lg:grid-cols-[15rem_minmax(0,1fr)] 2xl:grid-cols-[15rem_minmax(0,1fr)_40rem]'
  if (panes.left.value) return 'lg:grid-cols-[15rem_minmax(0,1fr)]'
  if (panes.right.value)
    return 'xl:grid-cols-[minmax(0,1fr)_28rem] 2xl:grid-cols-[minmax(0,1fr)_40rem]'

  return ''
})

const stacked = computed(() => panes.left.value && panes.right.value)

const frame = computed(() =>
  stacked.value
    ? {
        page: '2xl:h-[max(44rem,calc(100dvh-6rem))] 2xl:min-h-0',
        columns: '2xl:min-h-0 2xl:flex-1 2xl:grid-rows-[minmax(0,1fr)]',
        story: '2xl:h-full',
        decide: 'lg:col-span-full 2xl:col-span-1 2xl:h-full',
      }
    : {
        page: 'xl:h-[max(44rem,calc(100dvh-6rem))] xl:min-h-0',
        columns: 'xl:min-h-0 xl:flex-1 xl:grid-rows-[minmax(0,1fr)]',
        story: 'xl:h-full',
        decide: 'lg:col-span-full xl:col-span-1 xl:h-full',
      },
)
const { number, dateTime } = useFormat()
const route = useRoute()
const router = useRouter()
const me = useQuery(meQueryOptions)

const allowed = computed(() => hasPermission(me.data.value, casesPermission))
const caseId = computed(() => Number(route.params.caseId))
const valid = computed(() => Number.isInteger(caseId.value) && caseId.value > 0)

const viewDetail = useViewRefresh()
const viewSummary = useViewRefresh()

const detail = useQuery({
  queryKey: computed(() => ['service', 'Case', 'detail', caseId.value] as const),
  queryFn: () => viewDetail(caseId.value, (refresh) => caseDetailApi.byId(caseId.value, refresh)),
  enabled: computed(() => allowed.value && valid.value),
  retry: false,
})

const summary = useQuery({
  queryKey: computed(() => ['service', 'Case', 'summary', caseId.value] as const),
  queryFn: () => viewSummary(caseId.value, (refresh) => casesApi.summary(caseId.value, refresh)),
  enabled: computed(() => allowed.value && valid.value),
  staleTime: 15_000,
  retry: false,
})

useCaseActions({
  detail: () => detail.data.value,
  row: () => summary.data.value?.case ?? null,
  userName: () => me.data.value?.userName ?? '',
})

const workflow = computed(() => detail.data.value?.caseWorkflowGuid ?? '')
const key = computed(() => detail.data.value?.caseKey ?? '')
const keyValue = computed(() => detail.data.value?.caseKeyValue ?? '')
const emptyGuid = '00000000-0000-0000-0000-000000000000'

const visualisationGuid = computed(() => {
  const detailed = detail.data.value

  return detailed?.enableVisualisation && detailed.visualisationRegistryGuid !== emptyGuid
    ? detailed.visualisationRegistryGuid
    : null
})

const hasKey = computed(() => key.value !== '' && keyValue.value !== '')

const modelId = computed(() => detail.data.value?.entityAnalysisModelId ?? 0)

const workflowSettings = useQuery({
  queryKey: computed(() => queryKeys.caseWorkflowSettings(modelId.value)),
  queryFn: () => caseDetailApi.workflowSettings(modelId.value),
  enabled: computed(() => modelId.value > 0 && workflow.value !== ''),
  staleTime: 60_000,
  retry: false,
})

const narrativeEnabled = computed(() =>
  workflowSettings.data.value === undefined
    ? undefined
    : (workflowSettings.data.value.find((choice) => choice.guid === workflow.value)
        ?.enableNarrative ?? false),
)

const graphGuid = computed(() => {
  const found = workflowSettings.data.value?.find((choice) => choice.guid === workflow.value)

  return found?.enableGraph && found.graphRegistryGuid && found.graphRegistryGuid !== emptyGuid
    ? found.graphRegistryGuid
    : null
})

const statuses = useQuery({
  queryKey: computed(() => ['service', 'Case', 'statuses', workflow.value] as const),
  queryFn: () => caseDetailApi.statuses(workflow.value),
  enabled: computed(() => workflow.value !== ''),
  staleTime: 60_000,
})

const workflows = useQuery({
  queryKey: [...queryKeys.service('Case'), 'workflows'] as const,
  queryFn: casesApi.workflows,
  enabled: allowed,
  staleTime: 60_000,
})

const history = useQuery({
  queryKey: computed(() => ['service', 'Case', 'history', key.value, keyValue.value] as const),
  queryFn: async () => ({
    cases: await caseDetailApi.byKey(key.value, keyValue.value),
    events: await caseDetailApi.events(key.value, keyValue.value),
  }),
  enabled: hasKey,
  staleTime: 30_000,
  retry: false,
})

const notes = useQuery({
  queryKey: computed(() => ['service', 'Case', 'notes', key.value, keyValue.value] as const),
  queryFn: () => caseDetailApi.notes(key.value, keyValue.value),
  enabled: hasKey,
  staleTime: 30_000,
  retry: false,
})

const research = useQuery({
  queryKey: computed(() => ['service', 'Case', 'research', key.value, keyValue.value] as const),
  queryFn: () => caseDetailApi.research(key.value, keyValue.value),
  enabled: hasKey,
  staleTime: 30_000,
  retry: false,
})

const nothingRecorded = computed(
  () =>
    !(notes.isPending.value && hasKey.value) &&
    !(research.isPending.value && hasKey.value) &&
    !notes.isError.value &&
    !research.isError.value &&
    (notes.data.value ?? []).length === 0 &&
    (research.data.value ?? []).length === 0,
)

const statusName = computed(
  () =>
    statuses.data.value?.find((status) => status.guid === detail.data.value?.caseWorkflowStatusGuid)
      ?.name ?? '',
)

const workflowName = computed(
  () => workflows.data.value?.find((choice) => choice.guid === workflow.value)?.name ?? '',
)

const statusNames = computed(() =>
  Object.fromEntries(
    (statuses.data.value ?? []).map((status) => [status.guid.toLowerCase(), status.name ?? '']),
  ),
)

const risk = computed(() => summary.data.value?.case.risk ?? null)
const nothingNext = ref(false)
const skimFailed = ref(false)

const activationNames = computed(() =>
  (detail.data.value?.activation ?? [])
    .map((item) => item.name ?? '')
    .filter((name) => name !== ''),
)

const { opened, pick } = useCanvasSections<(typeof ids)[number]>('case', ids, ref(true))

watch(
  () => route.query.action,
  (action) => {
    if (typeof action === 'string' && action.startsWith('journal')) opened.value.journal = true
  },
  { immediate: true },
)

const similarity = useQuery({
  queryKey: computed(() => similarityKey(detail.data.value?.id ?? 0)),
  queryFn: () => similarityApi.get(detail.data.value?.id ?? 0),
  enabled: computed(() => detail.data.value !== undefined),
  staleTime: 60_000,
  retry: false,
})

const similarCount = computed(() => similarity.data.value?.similar ?? 0)

async function showSimilar(): Promise<void> {
  opened.value.summary = true
  await nextTick()

  const section = document.getElementById(similaritySectionId)

  section?.scrollIntoView({ block: 'start' })
  section?.focus({ preventScroll: true })
}

const checklistHistory = useCaseChecklistHistory(
  computed(() => detail.data.value?.id ?? 0),
  computed(() => opened.value.events && detail.data.value !== undefined),
)

function titleOf(id: (typeof ids)[number]): string {
  if (id === 'dashboard') return t('caseDetail.section.dashboard')
  if (id === 'journal') return t('caseDetail.section.journal')
  if (id === 'network') return t('caseDetail.section.network')
  if (id === 'notes') return t('caseDetail.section.notes')
  if (id === 'events') return t('caseDetail.section.events')
  if (id === 'forms') return t('caseDetail.section.forms')
  if (id === 'messages') return t('caseDetail.section.messages')

  return t('caseDetail.section.summary')
}

function helpOf(id: (typeof ids)[number]): string {
  if (id === 'dashboard') return t('caseDetail.help.dashboard')
  if (id === 'journal') return t('caseDetail.help.journal')
  if (id === 'network') return t('caseDetail.help.network')
  if (id === 'notes') return t('caseDetail.help.notes')
  if (id === 'events') return t('caseDetail.help.events')
  if (id === 'forms') return t('caseDetail.help.forms')
  if (id === 'messages') return t('caseDetail.help.messages')

  return t('caseDetail.help.summary')
}

function hintOf(id: (typeof ids)[number]): string {
  if (id === 'dashboard') return t('caseDetail.hint.dashboard')
  if (id === 'journal') return t('caseDetail.hint.journal')
  if (id === 'network') return t('caseDetail.hint.network')
  if (id === 'notes') return t('caseDetail.hint.notes')
  if (id === 'events') return t('caseDetail.hint.events')
  if (id === 'forms') return t('caseDetail.hint.forms')
  if (id === 'messages') return t('caseDetail.hint.messages')

  return t('caseDetail.hint.summary')
}

const items = computed(() =>
  ids
    .filter((id) => id !== 'dashboard' || visualisationGuid.value !== null)
    .filter((id) => id !== 'network' || graphGuid.value !== null)
    .map((id, index) => ({ id, label: `${index + 1}  ${titleOf(id)}` })),
)

function labelOf(id: (typeof ids)[number]): string {
  return items.value.find((item) => item.id === id)?.label ?? titleOf(id)
}

useHotkey({
  id: 'case.next',
  spec: 'w',
  labelKey: 'hotkeys.case.next',
  groupKey: 'hotkeys.group.case',
  enabled: () => canNext.value,
  handler: () => void next(),
})

useHotkey({
  id: 'case.back',
  spec: 'g c',
  labelKey: 'hotkeys.case.back',
  groupKey: 'hotkeys.group.case',
  handler: () => void router.push({ name: 'cases' }),
})

async function jumpTo(id: (typeof ids)[number]): Promise<void> {
  pick(id)
  await nextTick()
  document.getElementById(id)?.querySelector('summary')?.focus({ preventScroll: true })
}

for (let position = 1; position <= ids.length; position++) {
  useHotkey({
    id: `case.section.${position}`,
    spec: `g ${position}`,
    labelKey: 'hotkeys.case.section',
    label: () =>
      t('hotkeys.case.section', { name: titleOf(items.value[position - 1]?.id ?? ids[0]) }),
    groupKey: 'hotkeys.group.case',
    enabled: () => items.value[position - 1] !== undefined,
    handler: () => {
      const target = items.value[position - 1]

      if (target) void jumpTo(target.id as (typeof ids)[number])
    },
  })
}

useHotkey({
  id: 'case.decide',
  spec: 'g d',
  labelKey: 'hotkeys.case.decide',
  groupKey: 'hotkeys.group.case',
  handler: () => void focusDecide(),
})

async function focusDecide(): Promise<void> {
  if (!panes.right.value) {
    panes.toggleRight()
    await nextTick()
  }

  const root = document.querySelector<HTMLElement>('[data-testid="case-decide"]')

  root?.scrollIntoView({ block: 'start' })

  const target =
    root?.querySelector<HTMLElement>(
      '[data-testid="case-decide-actions"] button:not([disabled])',
    ) ?? root?.querySelector<HTMLElement>('button:not([disabled])')

  target?.focus({ preventScroll: true })
}

useHotkey({
  id: 'case.toggleLeft',
  spec: '[',
  labelKey: 'hotkeys.case.toggleLeft',
  groupKey: 'hotkeys.group.case',
  handler: () => panes.toggleLeft(),
})

useHotkey({
  id: 'case.toggleRight',
  spec: ']',
  labelKey: 'hotkeys.case.toggleRight',
  groupKey: 'hotkeys.group.case',
  handler: () => panes.toggleRight(),
})

watch(
  () => detail.data.value?.id,
  async (id, before) => {
    if (id === undefined) return

    await nextTick()

    const idle = document.activeElement === null || document.activeElement === document.body

    if (before !== undefined || idle)
      document
        .querySelector<HTMLElement>('[data-testid="case-title"]')
        ?.focus({ preventScroll: true })
  },
)

const nextState = computed<CasesPageState>(() => {
  const last = loadLastUsed(
    me.data.value
      ? { userName: me.data.value.userName, tenantRegistryId: me.data.value.tenantRegistryId }
      : undefined,
  )

  return {
    workflow: workflow.value,
    source: last?.source ?? { kind: 'view', view: defaultView },
    sort: last?.sort ?? defaultSort,
    caseId: null,
    tab: 'queue',
  }
})

const nextProbe = useQuery({
  queryKey: computed(
    () => ['service', 'Case', 'nextProbe', caseId.value, nextState.value] as const,
  ),
  queryFn: () => casesApi.page(probeRequest(nextState.value, keyValue.value)),
  enabled: computed(() => detail.data.value !== undefined),
  staleTime: 15_000,
  retry: false,
})

const canNext = computed(() => {
  if (detail.data.value === undefined) return false
  if (nextProbe.isError.value) return true

  const page = nextProbe.data.value

  return (
    page !== undefined &&
    !stillFirstCandidate(page.rows, caseId.value, me.data.value?.userName ?? '')
  )
})

const nextReason = computed(() => {
  if (canNext.value) return undefined

  return nextProbe.data.value === undefined
    ? t('cases.loading')
    : t('caseDetail.header.nextBlocked')
})

async function next(): Promise<void> {
  nothingNext.value = false
  skimFailed.value = false

  try {
    const result = await casesApi.skim(requestFor(nextState.value))

    if (result.case && result.case.caseId !== caseId.value)
      void router.push({ name: 'caseDetail', params: { caseId: result.case.caseId } })
    else nothingNext.value = true
  } catch {
    skimFailed.value = true
  }
}

useJoobyPageContext(() => ({ pageName: 'Case', state: 'edit', record: { id: caseId.value } }))
</script>

<template>
  <section
    class="flex min-h-[calc(100dvh-6rem)] min-w-0 flex-col gap-4 rounded-box border border-base-300 bg-base-100 p-4"
    :class="frame.page"
    data-testid="case-page"
  >
    <LoadingBlock
      v-if="me.isPending.value"
      key="loading"
      :blocks="['h-16', 'h-64']"
      :label="t('cases.loading')"
    />

    <ApiAlert v-else-if="!allowed" key="refused" kind="denied">{{ t('cases.refused') }}</ApiAlert>

    <div
      v-else-if="!valid || (detail.isError.value && detail.data.value === undefined)"
      key="failed"
      class="flex flex-col gap-3"
    >
      <ApiAlert data-testid="case-failed">{{ t('caseDetail.failed') }}</ApiAlert>
      <BackLink :to="{ name: 'cases' }">{{ t('caseDetail.back') }}</BackLink>
    </div>

    <LoadingBlock
      v-else-if="detail.isPending.value"
      key="pending"
      :blocks="['h-16', 'h-64']"
      :label="t('cases.loading')"
    />

    <template v-else-if="detail.data.value">
      <ApiAlert v-if="detail.isError.value" key="stale" data-testid="case-stale"
        >{{ t('caseDetail.failed') }}
      </ApiAlert>
      <header class="flex flex-wrap items-center justify-between gap-3" data-testid="case-header">
        <div class="flex min-w-0 flex-wrap items-center gap-3">
          <BackLink :to="{ name: 'cases' }" data-testid="case-back">
            {{ t('caseDetail.back') }}
            <HotkeyHint id="case.back" />
          </BackLink>
          <h1
            class="font-mono text-xl font-semibold tabular-nums focus:outline-none"
            tabindex="-1"
            data-testid="case-title"
          >
            {{ caseLabel(detail.data.value.id) }}
          </h1>
          <span
            v-if="risk && risk.assessed"
            class="badge badge-ghost badge-sm gap-2"
            data-testid="case-risk"
          >
            <span>{{ t(laneKeys[risk.lane] ?? 'cases.lane.standard') }}</span>
            <span class="font-mono tabular-nums">
              {{ t('caseDetail.header.priority', { n: number(risk.priority) }) }}
            </span>
          </span>
          <span class="badge badge-ghost badge-sm gap-1" data-testid="case-lock">
            <Lock v-if="detail.data.value.locked" class="size-3" aria-hidden="true" />
            <LockOpen v-else class="size-3" aria-hidden="true" />
            {{
              detail.data.value.locked
                ? t('caseDetail.header.heldBy', { user: detail.data.value.lockedUser ?? '' })
                : t('caseDetail.header.free')
            }}
          </span>
          <EntityRatingBadge
            :key-name="detail.data.value.caseKey ?? ''"
            :key-value="detail.data.value.caseKeyValue ?? ''"
          />
          <button
            v-if="similarCount > 0"
            key="similar"
            type="button"
            class="badge badge-ghost badge-sm cursor-pointer gap-1"
            :title="t('caseDetail.similar.jump', { n: number(similarCount) })"
            data-testid="case-similar-badge"
            @click="showSimilar()"
          >
            <Files class="size-3" aria-hidden="true" />
            {{ t('caseDetail.similar.badge', { n: number(similarCount) }) }}
          </button>
        </div>

        <div class="flex flex-wrap items-center gap-3">
          <span v-if="nothingNext" class="text-sm" role="status" data-testid="case-next-empty">
            {{ t('cases.skim.empty') }}
          </span>
          <span v-if="skimFailed" class="text-sm" role="alert">{{ t('cases.skim.failed') }}</span>
          <div class="tooltip tooltip-left" :data-tip="nextReason">
            <button
              type="button"
              class="btn btn-sm btn-primary"
              data-testid="case-next"
              :disabled="!canNext"
              :title="nextReason"
              @click="next()"
            >
              <FastForward class="size-4" aria-hidden="true" />
              {{ t('caseDetail.header.next') }}
              <HotkeyHint id="case.next" />
            </button>
          </div>
        </div>
      </header>

      <CaseStatusBand
        :detail="detail.data.value"
        :summary="summary.data.value"
        :statuses="statuses.data.value ?? []"
        :status-name="statusName"
      />

      <h2 class="sr-only">{{ t('caseDetail.story') }}</h2>

      <PaneToggles
        :left="panes.left.value"
        :right="panes.right.value"
        :left-name="t('caseDetail.panes.left')"
        :right-name="t('caseDetail.panes.right')"
        left-hotkey="case.toggleLeft"
        right-hotkey="case.toggleRight"
        @toggle-left="panes.toggleLeft"
        @toggle-right="panes.toggleRight"
      />

      <div class="grid min-w-0 gap-4" :class="[frame.columns, columns]" data-testid="case-columns">
        <div
          v-show="panes.left.value"
          class="flex min-w-0 flex-col gap-3 lg:self-start"
          data-testid="case-left-pane"
        >
          <div class="hidden lg:block">
            <CanvasIndex :items="items" :label="t('caseDetail.section.label')" @pick="pick" />
            <p class="text-base-content/70 mt-2 text-xs">{{ t('caseDetail.section.keyHint') }}</p>
          </div>
        </div>

        <div
          class="flex min-h-0 min-w-0 flex-col gap-3 overflow-x-hidden overflow-y-auto pe-1 [--grid-port:max(16rem,calc(100dvh-22rem))] lg:h-[max(24rem,calc(100dvh-14rem))]"
          :class="frame.story"
          tabindex="0"
          role="region"
          :aria-label="t('caseDetail.story')"
          data-testid="case-story"
        >
          <aside
            class="rounded-box border border-base-300 bg-base-100 px-4 py-3"
            :aria-label="t('caseDetail.panel.label')"
            data-testid="case-key-panel"
          >
            <dl class="flex min-w-0 flex-wrap gap-x-8 gap-y-3 text-sm">
              <div class="flex min-w-0 flex-col gap-0.5">
                <dt class="text-xs text-base-content/70">{{ detail.data.value.caseKey }}</dt>
                <dd class="break-all font-mono font-semibold" data-testid="case-key-value">
                  {{ detail.data.value.caseKeyValue }}
                </dd>
              </div>
              <div v-if="workflowName !== ''" key="workflow" class="flex min-w-0 flex-col gap-0.5">
                <dt class="text-xs text-base-content/70">{{ t('caseDetail.panel.workflow') }}</dt>
                <dd>{{ workflowName }}</dd>
              </div>
              <div class="flex min-w-0 flex-col gap-0.5">
                <dt class="text-xs text-base-content/70">{{ t('caseDetail.panel.created') }}</dt>
                <dd class="font-mono">{{ dateTime(detail.data.value.createdDate) }}</dd>
              </div>
            </dl>
          </aside>

          <CaseNarrativeBand
            :case-id="detail.data.value.id"
            :closed="
              detail.data.value.closedStatusId === 2 ||
              detail.data.value.closedStatusId === 3 ||
              detail.data.value.closedStatusId === 4
            "
            :narrative-enabled="narrativeEnabled"
            :notes="notes.data.value ?? []"
          />

          <CaseProcesses :case-id="detail.data.value.id" />

          <CaseDecisionLog :case-id="detail.data.value.id" left-over />

          <CanvasSection
            v-if="visualisationGuid"
            id="dashboard"
            v-model:open="opened.dashboard"
            :title="labelOf('dashboard')"
            :hint="hintOf('dashboard')"
            :help="helpOf('dashboard')"
          >
            <CaseDashboard :guid="visualisationGuid ?? ''" :case-id="detail.data.value.id" />
          </CanvasSection>

          <CanvasSection
            id="summary"
            v-model:open="opened.summary"
            :title="labelOf('summary')"
            :hint="hintOf('summary')"
            :help="helpOf('summary')"
          >
            <div v-if="summary.isPending.value" key="loading" class="skeleton h-32 w-full"></div>
            <CaseLede
              v-else-if="summary.data.value"
              key="lede"
              :case-id="detail.data.value.id"
              :summary="summary.data.value"
            />
            <ApiAlert v-else key="failed">{{ t('cases.peek.failed') }}</ApiAlert>
            <CaseSimilar :case-id="detail.data.value.id" />
            <CaseViews :detail="detail.data.value" />
            <CaseAssessment :case-id="detail.data.value.id" />
          </CanvasSection>

          <CanvasSection
            id="journal"
            v-model:open="opened.journal"
            :title="labelOf('journal')"
            :hint="hintOf('journal')"
            :help="helpOf('journal')"
          >
            <CaseKeyJournal
              v-if="hasKey"
              key="journal"
              :workflow="workflow"
              :case-key="key"
              :case-key-value="keyValue"
              :case-id="detail.data.value.id"
              :own-activations="activationNames"
            />
            <CaseSuppressionSection
              v-if="hasKey"
              key="suppressions"
              :case-id="detail.data.value.id"
            />
            <p v-else key="nokey" class="text-sm text-base-content/70" role="status">
              {{ t('caseDetail.journal.noKey') }}
            </p>
          </CanvasSection>

          <CanvasSection
            v-if="graphGuid && hasKey"
            id="network"
            v-model:open="opened.network"
            :title="labelOf('network')"
            :hint="hintOf('network')"
            :help="helpOf('network')"
          >
            <CaseNetwork
              :registry-guid="graphGuid"
              :case-id="detail.data.value.id"
              :case-key="key"
              :case-key-value="keyValue"
              :workflow="workflow"
            />
          </CanvasSection>

          <CanvasSection
            id="notes"
            v-model:open="opened.notes"
            :title="labelOf('notes')"
            :hint="hintOf('notes')"
            :help="helpOf('notes')"
          >
            <TallyGroup
              testid="case-notes-tally"
              :note="nothingRecorded ? t('caseDetail.notes.nothing') : undefined"
            >
              <CaseNotesSection
                :case-id="detail.data.value.id"
                :closed="
                  detail.data.value.closedStatusId === 2 ||
                  detail.data.value.closedStatusId === 3 ||
                  detail.data.value.closedStatusId === 4
                "
                :narrative-enabled="narrativeEnabled"
                :notes="notes.data.value ?? []"
                :loading="notes.isPending.value && hasKey"
                :failed="notes.isError.value"
              />
              <CaseResearchSection
                :research="research.data.value ?? []"
                :loading="research.isPending.value && hasKey"
                :failed="research.isError.value"
              />
            </TallyGroup>
          </CanvasSection>

          <CanvasSection
            id="events"
            v-model:open="opened.events"
            :title="labelOf('events')"
            :hint="hintOf('events')"
            :help="helpOf('events')"
          >
            <CaseHistorySection
              :cases="history.data.value?.cases ?? []"
              :events="history.data.value?.events ?? []"
              :status-names="statusNames"
              :loading="history.isPending.value && hasKey"
              :failed="history.isError.value"
            />
            <ChecklistHistoryList
              v-if="detail.data.value"
              key="checklist-history"
              :entries="checklistHistory.data.value ?? []"
              :loading="checklistHistory.isPending.value"
              :failed="checklistHistory.isError.value"
            />
            <CaseSummaryBody
              v-if="summary.data.value"
              key="record"
              :case-id="detail.data.value.id"
              :data="summary.data.value"
              part="record"
            />
          </CanvasSection>

          <CanvasSection
            id="forms"
            v-model:open="opened.forms"
            :title="labelOf('forms')"
            :hint="hintOf('forms')"
            :help="helpOf('forms')"
          >
            <template #actions>
              <CaseActionLauncher action="form" density="button" place="forms" />
            </template>
            <CaseFormEntries :case-id="detail.data.value.id" />
          </CanvasSection>

          <CanvasSection
            id="messages"
            v-model:open="opened.messages"
            :title="labelOf('messages')"
            :hint="hintOf('messages')"
            :help="helpOf('messages')"
          >
            <CaseDispatches :case-id="detail.data.value.id" />
            <CaseDecisions :case-id="detail.data.value.id" />
          </CanvasSection>
        </div>

        <div
          v-show="panes.right.value"
          class="flex min-h-0 min-w-0 flex-col gap-3 overflow-x-hidden overflow-y-auto pe-1 [--grid-port:max(16rem,calc(100dvh-22rem))]"
          :class="frame.decide"
          data-testid="case-right-pane"
        >
          <CaseDecide v-if="panes.right.value" key="decide-side" />
        </div>
      </div>

      <CaseActionHost />
    </template>
  </section>
</template>
