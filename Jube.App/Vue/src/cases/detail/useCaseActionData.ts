/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

import { computed, type ComputedRef } from 'vue'
import { useQuery } from '@tanstack/vue-query'
import { entityRiskApi, entityRiskKey, pendingFor } from '../../entityRisk/entityRiskApi'
import { offerApi, offerKey } from '../../process/offerApi'
import { safetyNetMilliseconds } from '../../process/liveRefresh'
import { taskApi, taskListKey, waitingFor } from '../../process/taskApi'
import { suppressionApi } from '../../suppression/api'
import { progressOf } from '../checklist/gate'
import { useChecklistGate } from '../checklist/useCaseChecklist'
import { caseDetailApi } from './api'
import { agentApi, agentKey, currentRun } from './agentApi'
import { assessmentApi, assessmentKey } from './assessmentApi'
import type { CasePermissions } from './caseActionTypes'
import { legalHoldApi, legalHoldKey } from './legalHoldApi'
import { linksApi, linksKey } from './linksApi'
import { isOwnNote, timelineNotes } from './noteGroups'
import { holdState, operationsApi } from './operationsApi'
import { qaApi, qaKey } from './qaApi'
import { reportsApi, reportsKey, reportState } from './reportsApi'
import type { CaseDetail } from './types'

export function useCaseActionData(options: {
  detail: ComputedRef<CaseDetail | undefined>
  permissions: ComputedRef<CasePermissions>
  open: ComputedRef<boolean>
  mine: ComputedRef<boolean>
  userName: () => string
}) {
  const { detail, permissions } = options
  const caseId = computed(() => detail.value?.id ?? 0)
  const workflow = computed(() => detail.value?.caseWorkflowGuid ?? '')
  const present = computed(() => detail.value !== undefined)

  const { checklist, gate } = useChecklistGate(
    caseId,
    () => ({
      open: options.open.value,
      mine: options.mine.value,
      permitted: permissions.value.canOverrideChecklist,
      userName: options.userName(),
    }),
    present,
  )

  const progress = computed(() => progressOf(checklist.data.value))
  const breached = computed(() => checklist.data.value?.breached ?? 0)

  const statuses = useQuery({
    queryKey: computed(() => ['service', 'Case', 'statuses', workflow.value] as const),
    queryFn: () => caseDetailApi.statuses(workflow.value),
    enabled: present,
    staleTime: 60_000,
  })

  const actions = useQuery({
    queryKey: computed(() => ['service', 'Case', 'actions', workflow.value] as const),
    queryFn: () => operationsApi.actions(workflow.value),
    enabled: present,
    staleTime: 60_000,
  })

  const priorities = useQuery({
    queryKey: computed(() => ['service', 'Case', 'priorities', workflow.value] as const),
    queryFn: () => operationsApi.priorities(workflow.value),
    enabled: present,
    staleTime: 60_000,
  })

  const macros = useQuery({
    queryKey: computed(() => ['service', 'Case', 'macros', workflow.value] as const),
    queryFn: () => operationsApi.macros(workflow.value),
    enabled: present,
    staleTime: 60_000,
  })

  const forms = useQuery({
    queryKey: computed(() => ['service', 'Case', 'forms', workflow.value] as const),
    queryFn: () => operationsApi.forms(workflow.value),
    enabled: present,
    staleTime: 60_000,
  })

  const processTasks = useQuery({
    queryKey: taskListKey,
    queryFn: () => taskApi.list(),
    enabled: computed(() => permissions.value.mayComplete),
    staleTime: 10_000,
    refetchInterval: safetyNetMilliseconds,
    retry: false,
  })

  const nextSteps = computed(() =>
    waitingFor(Array.isArray(processTasks.data.value) ? processTasks.data.value : [], caseId.value),
  )

  const offered = useQuery({
    queryKey: computed(() => [...offerKey, 'forCase', caseId.value] as const),
    queryFn: () => offerApi.forCase(caseId.value),
    enabled: computed(() => present.value && permissions.value.mayStart),
    staleTime: 30_000,
    retry: false,
  })

  const startable = computed(() => (Array.isArray(offered.data.value) ? offered.data.value : []))

  const startGroupShown = computed(
    () =>
      (permissions.value.mayStart && startable.value.length > 0) ||
      (forms.data.value?.length ?? 0) + (macros.data.value?.length ?? 0) > 0,
  )

  const holds = useQuery({
    queryKey: computed(() => ['service', 'Case', 'holds', caseId.value] as const),
    queryFn: () => operationsApi.holds(caseId.value),
    enabled: present,
    staleTime: 15_000,
    retry: false,
  })

  const heldCount = computed(
    () => (holds.data.value ?? []).filter((hold) => hold.stateId === holdState.held).length,
  )

  const suppressions = useQuery({
    queryKey: computed(() => ['service', 'CaseSuppression', 'byCase', caseId.value] as const),
    queryFn: () => suppressionApi.listByCase(caseId.value),
    enabled: present,
    staleTime: 15_000,
    retry: false,
  })

  const actionable = computed(() =>
    (suppressions.data.value ?? []).filter(
      (item) => item.canDecide || item.canRetract || item.canResubmit,
    ),
  )

  const assessment = useQuery({
    queryKey: computed(() => assessmentKey(caseId.value)),
    queryFn: () => assessmentApi.state(caseId.value),
    enabled: present,
    staleTime: 30_000,
    retry: false,
  })

  const tags = useQuery({
    queryKey: computed(() => ['service', 'CaseTag', 'byCase', caseId.value] as const),
    queryFn: () => caseDetailApi.tags(caseId.value),
    enabled: present,
    staleTime: 15_000,
    retry: false,
  })

  const legalHold = useQuery({
    queryKey: computed(() => legalHoldKey(caseId.value)),
    queryFn: () => legalHoldApi.get(caseId.value),
    enabled: computed(() => present.value && permissions.value.mayHold),
    staleTime: 15_000,
    retry: false,
  })

  const links = useQuery({
    queryKey: computed(() => linksKey(caseId.value)),
    queryFn: () => linksApi.list(caseId.value),
    enabled: present,
    staleTime: 15_000,
    retry: false,
  })

  const reports = useQuery({
    queryKey: computed(() => reportsKey(caseId.value)),
    queryFn: () => reportsApi.list(caseId.value),
    enabled: computed(() => present.value && permissions.value.canViewReports),
    staleTime: 15_000,
    retry: false,
  })

  const keyName = computed(() => detail.value?.caseKey ?? '')
  const keyValue = computed(() => detail.value?.caseKeyValue ?? '')
  const rated = computed(
    () => permissions.value.mayRate && keyName.value !== '' && keyValue.value !== '',
  )

  const agent = useQuery({
    queryKey: computed(() => agentKey(caseId.value)),
    queryFn: () => agentApi.list(caseId.value),
    enabled: present,
    staleTime: 30_000,
    retry: false,
  })

  const qa = useQuery({
    queryKey: computed(() => qaKey(caseId.value)),
    queryFn: () => qaApi.state(caseId.value),
    enabled: present,
    staleTime: 30_000,
    retry: false,
  })

  const notesKeyed = computed(() => keyName.value !== '' && keyValue.value !== '')

  const notes = useQuery({
    queryKey: computed(() => ['service', 'Case', 'notes', keyName.value, keyValue.value] as const),
    queryFn: () => caseDetailApi.notes(keyName.value, keyValue.value),
    enabled: computed(() => present.value && notesKeyed.value),
    staleTime: 30_000,
    retry: false,
  })

  const research = useQuery({
    queryKey: computed(
      () => ['service', 'Case', 'research', keyName.value, keyValue.value] as const,
    ),
    queryFn: () => caseDetailApi.research(keyName.value, keyValue.value),
    enabled: computed(() => present.value && notesKeyed.value),
    staleTime: 15_000,
    retry: false,
  })

  const rating = useQuery({
    queryKey: computed(() => [...entityRiskKey, 'byKey', keyName.value, keyValue.value]),
    queryFn: () => entityRiskApi.byKey(keyName.value, keyValue.value),
    enabled: rated,
    retry: false,
  })

  const ratingRequests = useQuery({
    queryKey: [...entityRiskKey, 'requests'],
    queryFn: () => entityRiskApi.requests(),
    enabled: rated,
    retry: false,
  })

  const run = computed(() => currentRun(agent.data.value))

  const view = computed(() => ({
    assessment: {
      loaded: assessment.isSuccess.value,
      likelihoodId:
        assessment.data.value?.current?.mine === true
          ? assessment.data.value.current.likelihoodId
          : 0,
    },
    tags: { loaded: tags.isSuccess.value, count: tags.data.value?.length ?? 0 },
    legalHold: { loaded: legalHold.isSuccess.value, held: legalHold.data.value?.hold === true },
    triage: {
      present: run.value !== null,
      outcomeId: run.value?.recommendedOutcomeId ?? 0,
      stateId: run.value?.stateId ?? 0,
    },
    qa: {
      loaded: qa.isSuccess.value,
      eligible: qa.data.value?.eligible === true,
      reviews: (qa.data.value?.reviews ?? []).length,
    },
    findings: {
      loaded: notes.isSuccess.value,
      count: timelineNotes(notes.data.value ?? []).filter(
        (note) => note.isFinding === true && isOwnNote(note, options.userName()),
      ).length,
    },
    links: { loaded: links.isSuccess.value, count: links.data.value?.length ?? 0 },
    reports: {
      loaded: reports.isSuccess.value,
      count: reports.data.value?.length ?? 0,
      awaiting: (reports.data.value ?? []).filter(
        (report) => report.stateId === reportState.pendingApproval,
      ).length,
    },
    rating: {
      keyed: rated.value,
      loaded: rating.isSuccess.value,
      tierId: rating.data.value?.current?.tierId ?? 0,
      pending:
        pendingFor(ratingRequests.data.value ?? [], keyName.value, keyValue.value) !== undefined,
    },
  }))

  return {
    caseId,
    assessment,
    tags,
    legalHold,
    links,
    reports,
    agent,
    qa,
    notes,
    research,
    notesKeyed,
    rated,
    rating,
    ratingRequests,
    view,
    checklist,
    gate,
    progress,
    breached,
    statuses,
    actions,
    priorities,
    macros,
    forms,
    nextSteps,
    processTasks,
    offered,
    startable,
    startGroupShown,
    holds,
    heldCount,
    suppressions,
    actionable,
  }
}
