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

import { computed, inject, provide, ref, watch, type InjectionKey } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { useRoute, useRouter } from 'vue-router'
import { meQueryOptions } from '../../auth/me'
import { queryKeys } from '../../api/queryKeys'
import { useCommands, useHotkey } from '../../hotkeys/useHotkey'
import type { ProcessTask } from '../../process/taskApi'
import { useToasts } from '../../stores/toasts'
import { checklistKeys } from '../checklist/api'
import { handleChecklistRefusal } from '../checklist/refusal'
import { useFormat } from '../../composables/useFormat'
import { diaryTypeKeys } from '../labels'
import type { CaseRow } from '../types'
import { caseActions, casePermissions } from './caseActions'
import { caseActionHotkeys, hotkeyId, sameAction } from './caseActionKeys'
import {
  carriesCaseLink,
  caseLinkArgs,
  deepLinkIds,
  parseCaseLink,
  strippedQuery,
} from './caseLink'
import type {
  CaseAction,
  CaseActionArgs,
  CaseActionContext,
  CaseActionId,
  CasePanel,
  CasePermissions,
} from './caseActionTypes'
import {
  decisionKey,
  decisionPending,
  noteBlocked,
  noteDecision,
  noteGateRefusal,
  sentNotice,
} from './decisionApi'
import { journalHost } from '../journal/journalHost'
import { timelineNotes } from './noteGroups'
import { closedStatus, operationsApi } from './operationsApi'
import { refusalText } from './refusalText'
import type { CaseDetail } from './types'
import { useCaseActionData } from './useCaseActionData'

export interface CaseActionsOptions {
  detail: () => CaseDetail | undefined
  row: () => CaseRow | null
  userName: () => string
  permissions?: () => Partial<CasePermissions>
}

export type CaseActions = ReturnType<typeof createCaseActions>

const caseActionsKey: InjectionKey<CaseActions> = Symbol('caseActions')

const closeReasonIds = [1, 2, 3, 4, 5, 6, 7, 8]

function createCaseActions(options: CaseActionsOptions) {
  const { t } = useI18n()
  const { dateTime } = useFormat()
  const toasts = useToasts()
  const client = useQueryClient()
  const route = useRoute()
  const router = useRouter()
  const me = useQuery(meQueryOptions)

  const detail = computed(() => options.detail())
  const row = computed(() => options.row())
  const userName = computed(() => options.userName())
  const permissions = computed<CasePermissions>(() => ({
    ...casePermissions(me.data.value),
    ...options.permissions?.(),
  }))

  const open = computed(() => (detail.value?.closedStatusId ?? 0) !== closedStatus.closed)
  const mine = computed(
    () => detail.value?.locked === true && detail.value.lockedUser === userName.value,
  )
  const heldByOther = computed(() => detail.value?.locked === true && !mine.value)
  const holder = computed(() => detail.value?.lockedUser ?? '')
  const lockedOut = computed(() => heldByOther.value && open.value)
  const materialDisabled = computed(() => lockedOut.value && !permissions.value.mayTakeOver)

  const data = useCaseActionData({ detail, permissions, open, mine, userName: options.userName })

  const panel = ref<CasePanel | null>(null)
  const noteTab = ref<'note' | 'findings'>('note')
  const formId = ref(0)
  const macroId = ref(0)
  const macroProblem = ref('')
  const startKey = ref('')
  const stepTaskId = ref('')
  const approvalId = ref<number | null>(null)
  const holdFocus = ref('')
  const reportFocus = ref('')
  const closing = ref(false)
  const closeReasonId = ref(0)
  const closeNote = ref('')
  const closeProblem = ref('')

  const step = computed<ProcessTask | null>(
    () => data.nextSteps.value.find((task) => task.taskId === stepTaskId.value) ?? null,
  )

  const gateStep = computed(
    () =>
      data.nextSteps.value.find((task) =>
        data.gate.value.steps.some((openStep) => openStep.taskId === task.taskId),
      ) ?? null,
  )

  const statusName = computed(
    () =>
      (data.statuses.data.value ?? []).find(
        (choice) => choice.guid === detail.value?.caseWorkflowStatusGuid,
      )?.name ?? '',
  )

  const overridesOpen = computed(() => panel.value === 'suppress' || panel.value === 'suppression')

  function materialHint(hint = ''): string {
    return lockedOut.value ? t('caseDetail.decide.takeOver.heldHint', { user: holder.value }) : hint
  }

  function materialTip(tip: string): string {
    return lockedOut.value ? t('caseDetail.decide.takeOver.heldTip', { user: holder.value }) : tip
  }

  let afterTakeOver: (() => void) | null = null

  function material(action: () => void): void {
    if (lockedOut.value) {
      afterTakeOver = action
      panel.value = 'takeOver'
    } else action()
  }

  watch(panel, (current) => {
    if (current !== 'takeOver') afterTakeOver = null
  })

  function refresh(): void {
    void client.invalidateQueries({ queryKey: queryKeys.service('Case') })
    void client.invalidateQueries({ queryKey: checklistKeys.all })
  }

  function takenOver(): void {
    const continuation = afterTakeOver

    afterTakeOver = null
    panel.value = null
    refresh()
    continuation?.()
  }

  const link = computed(() => parseCaseLink(route.query))

  function stripLink(): void {
    if (carriesCaseLink(route.query)) void router.replace({ query: strippedQuery(route.query) })
  }

  function settled(query: { isPending: { value: boolean } }, enabled = true): boolean {
    return !enabled || !query.isPending.value
  }

  function linkReady(id: string): boolean {
    if (detail.value === undefined || me.isPending.value) return false

    switch (id) {
      case 'step':
        return settled(data.processTasks, permissions.value.mayComplete)
      case 'overrides':
        return settled(data.suppressions)
      case 'hold':
        return settled(data.holds)
      case 'checklist':
        return settled(data.checklist)
      case 'form':
        return settled(data.forms)
      case 'macro':
        return settled(data.macros)
      case 'assessment':
        return settled(data.assessment)
      case 'tags':
        return settled(data.tags)
      case 'legalHold':
        return settled(data.legalHold, permissions.value.mayHold)
      case 'triage':
        return settled(data.agent)
      case 'qa':
        return settled(data.qa)
      case 'findings':
        return settled(data.notes, data.notesKeyed.value)
      case 'rating':
        return (
          settled(data.rating, data.rated.value) && settled(data.ratingRequests, data.rated.value)
        )
      case 'process':
        return settled(data.offered, permissions.value.mayStart)
      case 'links':
        return settled(data.links)
      case 'reports':
        return settled(data.reports, permissions.value.canViewReports)
      case 'diary':
        return row.value !== null
      case 'journalTags':
      case 'journalViews':
        return journalHost.live
      case 'journalTagAll':
        return journalHost.live && journalHost.loaded
      default:
        return true
    }
  }

  function referenceKnown(id: CaseActionId, args: CaseActionArgs | null | undefined): boolean {
    if (args === undefined || args === null) return true

    switch (id) {
      case 'overrides':
        return (data.suppressions.data.value ?? []).some((item) => item.id === args.id)
      case 'hold':
        return (data.holds.data.value ?? []).some(
          (hold) => hold.entityAnalysisModelInstanceEntryGuid === args.guid,
        )
      case 'reports':
        return (data.reports.data.value ?? []).some((report) => report.guid === args.guid)
      default:
        return true
    }
  }

  let consumed = ''

  function consumeLink(): void {
    const requested = link.value

    if (requested === null) {
      consumed = ''

      return
    }

    if (!linkReady(requested.id) || consumed === `${requested.id}|${requested.ref}`) return

    consumed = `${requested.id}|${requested.ref}`

    const id = requested.id as CaseActionId
    const args = deepLinkIds.includes(id) ? caseLinkArgs(requested) : null
    const target = args === null ? undefined : actionOf(id, id === 'overrides' ? undefined : args)
    const known = referenceKnown(id, args)
    stripLink()

    if (target === undefined || target.disabled || !known) return

    launch(id, args ?? undefined)
  }

  watch(panel, (current) => {
    if (current === null) stripLink()
  })

  function closeOverrides(): void {
    panel.value = null
    approvalId.value = null
    stripLink()
  }

  function openStep(task: ProcessTask): void {
    stepTaskId.value = task.taskId
    panel.value = 'processTask'
  }

  function openGateStep(): void {
    const task = gateStep.value

    if (task === null) return

    openStep(task)
  }

  function openChecklist(): void {
    panel.value = 'checklist'
  }

  function openOverride(): void {
    panel.value = 'override'
  }

  function openForm(id: number | undefined): void {
    const offered = data.forms.data.value ?? []

    formId.value = id ?? (offered.length === 1 ? (offered[0]?.id ?? 0) : 0)
    panel.value = 'forms'
  }

  function openMacro(id: number | undefined): void {
    const offered = data.macros.data.value ?? []

    macroId.value = id ?? (offered.length === 1 ? (offered[0]?.id ?? 0) : 0)
    macroProblem.value = ''
    panel.value = 'macro'
  }

  function macroMessage(id: number, kind: 'successMessage' | 'failureMessage'): string {
    const offered = data.macros.data.value ?? []

    return offered.find((macro) => macro.id === id)?.[kind]?.trim() ?? ''
  }

  function openProcess(key: string | undefined): void {
    const offered = data.startable.value

    startKey.value = key ?? (offered.length === 1 ? (offered[0]?.definitionKey ?? '') : '')
    panel.value = 'processStart'
  }

  const change = useMutation({
    mutationFn: (patch: Parameters<typeof operationsApi.change>[1]) =>
      operationsApi.change(data.caseId.value, patch),
    onSuccess: (result) => {
      if (decisionPending(result)) {
        toasts.info(sentNotice(result, t))
        void client.invalidateQueries({ queryKey: decisionKey(data.caseId.value) })
      } else {
        toasts.success(t('caseDetail.decide.saved'))
      }

      if (closing.value) {
        discardClose()

        if (panel.value === 'close') panel.value = null
      }

      refresh()
    },
    onError: (error) => {
      if (noteBlocked(error, toasts, t)) return

      if (noteGateRefusal(error, toasts, t)) return

      const handled = handleChecklistRefusal(error, {
        client,
        error: toasts.error,
        fallback: t('caseDetail.checklist.gate.refused'),
      })

      if (handled) return

      if (closing.value) closeProblem.value = refusalText(error, t('caseDetail.decide.refused'))
      else toasts.apiError(error)
    },
    onSettled: () => {
      closing.value = false
    },
  })

  const runMacro = useMutation({
    mutationFn: (chosen: number) => operationsApi.runMacro(data.caseId.value, chosen),
    onMutate: () => {
      macroProblem.value = ''
    },
    onSuccess: (result, chosen) => {
      if (!noteDecision(result, toasts, t, client, data.caseId.value))
        toasts.success(macroMessage(chosen, 'successMessage') || t('caseDetail.decide.macroRan'))

      if (panel.value === 'macro') panel.value = null

      refresh()
    },
    onError: (error, chosen) => {
      macroProblem.value = refusalText(error, t('caseDetail.decide.refused'))

      if (noteGateRefusal(error, toasts, t)) return

      const failure = macroMessage(chosen, 'failureMessage')

      if (failure === '') toasts.apiError(error)
      else toasts.error(failure)
    },
  })

  function take(): void {
    change.mutate({ locked: true, lockedUser: userName.value })
  }

  function release(): void {
    change.mutate({ locked: false, lockedUser: null })
  }

  function reopen(): void {
    change.mutate({ closedStatusId: closedStatus.open })
  }

  function prefillClose(note: string): void {
    if (!open.value) {
      panel.value = null

      return
    }

    if (closeNote.value.trim() === '') closeNote.value = note
    panel.value = 'close'
  }

  function discardClose(): void {
    closeReasonId.value = 0
    closeNote.value = ''
    closeProblem.value = ''
  }

  function close(): void {
    closing.value = true
    closeProblem.value = ''
    change.mutate({
      closedStatusId: closedStatus.closed,
      closedReasonId: closeReasonId.value,
      closedReasonNote: closeNote.value.trim() === '' ? null : closeNote.value.trim(),
    })
  }

  const noteSummary = computed(() => {
    const loaded = data.notes.data.value

    if (!loaded) return null

    const timeline = timelineNotes(loaded)
    const latest = timeline
      .map((note) => note.createdDate)
      .sort((a, b) => Date.parse(b) - Date.parse(a))[0]

    return { count: timeline.length, last: latest ? dateTime(latest) : '' }
  })

  const diaryState = computed(() => {
    const current = row.value

    if (!current?.diary || !current.diaryDate) return null

    const type = diaryTypeKeys[current.diaryTypeId]
    const date = dateTime(current.diaryDate)

    return {
      text: type ? `${t(type)} · ${date}` : date,
      overdue: Date.parse(current.diaryDate) < Date.now(),
    }
  })

  const context = computed<CaseActionContext>(() => ({
    permissions: permissions.value,
    open: open.value,
    locked: detail.value?.locked === true,
    mine: mine.value,
    holder: holder.value,
    busy: change.isPending.value,
    hasRow: row.value !== null,
    statusName: statusName.value,
    checklist: {
      required: data.progress.value.required,
      done: data.progress.value.done,
      breached: data.breached.value,
    },
    heldCount: data.heldCount.value,
    suppressionCount: data.suppressions.data.value?.length,
    noteSummary: noteSummary.value,
    researchCount: data.research.data.value?.length ?? null,
    diary: diaryState.value,
    openChecklistItems: data.checklist.data.value ? data.gate.value.names.length : undefined,
    closedBy:
      !open.value && detail.value?.closedUser
        ? t('caseDetail.tileState.closedBy', {
            date: dateTime(detail.value.closedDate),
            user: detail.value.closedUser,
          })
        : '',
    actionableCount: data.actionable.value.length,
    tasks: data.nextSteps.value,
    startable: data.startable.value,
    forms: data.forms.data.value ?? [],
    macros: data.macros.data.value ?? [],
    view: data.view.value,
    journal: {
      live: journalHost.live,
      selected: journalHost.selected,
      views: journalHost.views,
      taggable: journalHost.taggable,
    },
  }))

  const list = computed<CaseAction[]>(() =>
    detail.value === undefined ? [] : caseActions(context.value, t).filter((a) => a.visible),
  )

  function actionOf(id: CaseActionId, args?: CaseActionArgs): CaseAction | undefined {
    return list.value.find((action) => sameAction(action, id, args))
  }

  function unavailable(id: CaseActionId, args?: CaseActionArgs): boolean {
    const action = actionOf(id, args)

    return action !== undefined && action.disabled && !action.blocked
  }

  function launch(id: CaseActionId, args?: CaseActionArgs): void {
    switch (id) {
      case 'take':
        take()
        break
      case 'release':
        release()
        break
      case 'reopen':
        reopen()
        break
      case 'takeOver':
        panel.value = 'takeOver'
        break
      case 'step': {
        const task = data.nextSteps.value.find((item) => item.taskId === args?.taskId)

        if (task !== undefined) openStep(task)
        break
      }
      case 'note':
        noteTab.value = 'note'
        panel.value = 'note'
        break
      case 'research':
      case 'diary':
        panel.value = id
        break
      case 'findings':
        noteTab.value = 'findings'
        panel.value = 'note'
        break
      case 'assessment':
      case 'tags':
      case 'legalHold':
      case 'journalTags':
      case 'journalTagAll':
      case 'journalViews':
      case 'triage':
      case 'qa':
      case 'rating':
        if (actionOf(id)?.disabled === false) panel.value = id
        break
      case 'override':
        material(() => (panel.value = 'suppress'))
        break
      case 'overrides':
        approvalId.value = args?.id ?? null
        panel.value = 'suppression'
        break
      case 'hold':
        material(() => {
          holdFocus.value = args?.guid ?? ''
          panel.value = 'hold'
        })
        break
      case 'status':
        material(() => (panel.value = id))
        break
      case 'checklist':
        if (unavailable(id)) break
        material(() => (panel.value = id))
        break
      case 'links':
        panel.value = 'links'
        break
      case 'reports':
        reportFocus.value = args?.guid ?? ''
        panel.value = 'reports'
        break
      case 'close':
        material(() => (panel.value = 'close'))
        break
      case 'process':
        if (unavailable(id, args)) break
        openProcess(args?.key)
        break
      case 'form':
        if (unavailable(id, args)) break
        material(() => openForm(args?.id))
        break
      case 'macro':
        if (unavailable(id, args)) break
        material(() => openMacro(args?.id))
        break
    }
  }

  watch(
    () =>
      [
        link.value,
        detail.value,
        me.isPending.value,
        row.value,
        data.nextSteps.value,
        journalHost.live,
        journalHost.loaded,
      ] as const,
    consumeLink,
    { immediate: true },
  )

  watch(
    () => [
      data.suppressions.isPending.value,
      data.holds.isPending.value,
      data.forms.isPending.value,
      data.offered.isPending.value,
      data.processTasks.isPending.value,
      data.checklist.isPending.value,
      data.assessment.isPending.value,
      data.tags.isPending.value,
      data.legalHold.isPending.value,
      data.agent.isPending.value,
      data.qa.isPending.value,
      data.notes.isPending.value,
      data.rating.isPending.value,
      data.ratingRequests.isPending.value,
      data.links.isPending.value,
      data.reports.isPending.value,
    ],
    consumeLink,
  )

  useCommands(() =>
    list.value.map((action) => ({
      id: action.commandId,
      title: action.title,
      group: t('palette.group.decide'),
      run: () => launch(action.id, action.args),
      hotkey: action.hotkey,
    })),
  )

  const keyed = (key: string): CaseAction | undefined =>
    list.value.find((action) => action.hotkey === key)

  for (const key of caseActionHotkeys) {
    useHotkey({
      id: hotkeyId(key),
      spec: key,
      labelKey: 'palette.group.decide',
      label: () => keyed(key)?.title ?? '',
      groupKey: 'palette.group.decide',
      enabled: () => keyed(key) !== undefined && !keyed(key)!.blocked,
      handler: () => {
        const action = keyed(key)

        if (action !== undefined) launch(action.id, action.args)
      },
      inPalette: false,
    })
  }

  function keyOf(id: CaseActionId, args?: CaseActionArgs): string | undefined {
    const key = actionOf(id, args)?.hotkey

    return key === undefined ? undefined : hotkeyId(key)
  }

  return {
    detail,
    row,
    userName,
    caseId: data.caseId,
    permissions,
    open,
    mine,
    heldByOther,
    holder,
    lockedOut,
    materialDisabled,
    materialTip,
    materialHint,
    panel,
    noteTab,
    formId,
    macroId,
    macroProblem,
    startKey,
    step,
    approvalId,
    holdFocus,
    reportFocus,
    overridesOpen,
    closeReasonIds,
    closeReasonId,
    closeNote,
    closeProblem,
    change,
    runMacro,
    gate: data.gate,
    gateStep,
    nextSteps: data.nextSteps,
    startable: data.startable,
    startGroupShown: data.startGroupShown,
    statuses: data.statuses,
    actions: data.actions,
    priorities: data.priorities,
    forms: data.forms,
    macros: data.macros,
    list,
    actionOf,
    keyOf,
    launch,
    take,
    release,
    reopen,
    close,
    discardClose,
    prefillClose,
    takenOver,
    closeOverrides,
    openChecklist,
    openOverride,
    openGateStep,
    material,
  }
}

export function useCaseActions(options: CaseActionsOptions): CaseActions {
  const actions = createCaseActions(options)

  provide(caseActionsKey, actions)

  return actions
}

export function injectCaseActionsWhenProvided(): CaseActions | undefined {
  return inject(caseActionsKey, undefined)
}

export function injectCaseActions(): CaseActions {
  const actions = inject(caseActionsKey)

  if (actions === undefined) throw new Error('The Case page actions have not been provided.')

  return actions
}
