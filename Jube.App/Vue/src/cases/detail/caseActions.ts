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

import {
  ArrowRightLeft,
  Banknote,
  Bot,
  CalendarClock,
  CircleX,
  ClipboardCheck,
  ClipboardList,
  GitBranch,
  FileText,
  Flag,
  FolderOpen,
  Link2,
  ListChecks,
  NotebookPen,
  RotateCcw,
  Scale,
  Search,
  ShieldAlert,
  ShieldCheck,
  Tag,
  Tags,
  UserCheck,
  Zap,
} from 'lucide-vue-next'
import { hasPermission, type Me } from '../../auth/me'
import { entityRiskPermission } from '../../entityRisk/entityRiskApi'
import { startPermission } from '../../process/instanceApi'
import { completePermission } from '../../process/taskApi'
import { checklistOverridePermission } from '../checklist/types'
import { takeOverPermission } from '../supervisionApi'
import { hotkeyId } from './caseActionKeys'
import { acceptedState, overriddenState } from './agentApi'
import { analystLikelihoodKeys } from './assessmentApi'
import { legalHoldPermission } from './legalHoldApi'
import { reportPermission } from './reportsApi'
import type {
  CaseAction,
  CaseActionContext,
  CaseActionId,
  CasePermissions,
  Translate,
} from './caseActionTypes'

const overridePermission = 2
const forceOverridePermission = 62

export function casePermissions(loaded: Me | undefined): CasePermissions {
  const me = Array.isArray(loaded?.permissions) ? loaded : undefined

  return {
    canSuppress: hasPermission(me, overridePermission),
    canForce: hasPermission(me, forceOverridePermission),
    canOverrideChecklist: hasPermission(me, checklistOverridePermission),
    mayTakeOver: hasPermission(me, takeOverPermission),
    mayComplete: hasPermission(me, completePermission),
    mayStart: hasPermission(me, startPermission),
    mayHold: hasPermission(me, legalHoldPermission),
    mayRate: hasPermission(me, entityRiskPermission.write),
    canViewReports: [reportPermission.file, reportPermission.approve, reportPermission.view].some(
      (id) => hasPermission(me, id),
    ),
    canFileReports: hasPermission(me, reportPermission.file),
    canApproveReports: hasPermission(me, reportPermission.approve),
  }
}

export function caseActions(context: CaseActionContext, t: Translate): CaseAction[] {
  const { permissions } = context
  const lockedOut = context.locked && !context.mine && context.open
  const blocked = lockedOut && !permissions.mayTakeOver
  const heldTip = t('caseDetail.decide.takeOver.heldTip', { user: context.holder })
  const heldHint = t('caseDetail.decide.takeOver.heldHint', { user: context.holder })
  const list: CaseAction[] = []

  const add = (
    id: CaseActionId,
    commandId: string,
    title: string,
    patch: Partial<CaseAction> & { testid?: string },
  ): void => {
    const material = patch.material ?? false
    const isBlocked = material && blocked

    list.push({
      id,
      commandId,
      title,
      label: title,
      tip: '',
      state: '',
      tone: 'neutral',
      visible: true,
      disabled: isBlocked,
      blocked: isBlocked,
      disabledReason: isBlocked ? heldTip : '',
      material,
      testid: `case-decide-tab-${id}`,
      ...patch,
    })
  }

  const unavailable = (none: boolean, reason: string, key?: string): Partial<CaseAction> => {
    if (none) {
      return {
        tip: reason,
        state: t('caseDetail.decide.tile.noneAvailable'),
        tone: 'neutral',
        disabled: true,
        blocked: false,
        disabledReason: reason,
        hotkey: undefined,
        tileHotkey: undefined,
      }
    }

    return key === undefined ? {} : { hotkey: key, tileHotkey: hotkeyId(key) }
  }

  const materialTip = (tip: string): string => (lockedOut ? heldTip : tip)
  const materialHint = (hint = ''): string => (lockedOut ? heldHint : hint)

  context.tasks.forEach((task, index) => {
    add('step', `decide.step.${task.taskId}`, t('palette.nextStep', { name: task.name }), {
      args: { taskId: task.taskId },
      hotkey: index === 0 ? '.' : undefined,
    })
  })

  add('take', 'decide.take', t('caseDetail.decide.tile.take.label'), {
    visible: context.open && !context.locked,
    disabled: context.busy,
    hotkey: 't',
    tip: t('caseDetail.decide.tile.take.tip'),
    testid: 'case-take',
  })

  add('release', 'decide.release', t('caseDetail.decide.tile.release.label'), {
    visible: context.open && context.locked && context.mine,
    disabled: context.busy,
    hotkey: 't',
    tip: t('caseDetail.decide.tile.release.tip'),
    testid: 'case-release',
  })

  add('note', 'decide.note', t('caseDetail.decide.tile.note.label'), {
    icon: NotebookPen,
    tip: t('caseDetail.decide.tile.note.tip'),
    state: !context.noteSummary
      ? ''
      : context.noteSummary.count === 0
        ? t('caseDetail.tileState.noNotes')
        : t('caseDetail.tileState.notes', {
            n: context.noteSummary.count,
            date: context.noteSummary.last,
          }),
    hotkey: 'n',
    tileHotkey: hotkeyId('n'),
  })

  add('research', 'decide.research', t('caseDetail.decide.tile.research.label'), {
    icon: Search,
    tip: t('caseDetail.decide.tile.research.tip'),
    state:
      context.researchCount === undefined || context.researchCount === null
        ? ''
        : context.researchCount === 0
          ? t('caseDetail.tileState.noResearch')
          : t('caseDetail.tileState.research', { n: context.researchCount }),
    hotkey: 'r',
    tileHotkey: hotkeyId('r'),
  })

  add('override', 'decide.suppress', t('caseDetail.decide.tile.override.label'), {
    visible: permissions.canSuppress,
    material: true,
    hotkey: 'o',
  })

  const overridesTile = context.actionableCount > 0 ? hotkeyId('a') : hotkeyId('o')

  add('overrides', 'decide.suppression', t('caseDetail.decide.tile.overrides.label'), {
    visible: permissions.canSuppress || context.actionableCount > 0,
    icon: ShieldCheck,
    tip: t('caseDetail.decide.tile.overrides.tip'),
    state:
      context.actionableCount > 0
        ? t('suppression.tile.hint', { n: context.actionableCount }, context.actionableCount)
        : context.suppressionCount === undefined
          ? ''
          : context.suppressionCount === 0
            ? t('caseDetail.tileState.noOverrides')
            : t('caseDetail.tileState.overrides', { n: context.suppressionCount }),
    badge: context.actionableCount,
    hotkey: context.actionableCount > 0 ? 'a' : undefined,
    tileHotkey: overridesTile,
    testid: 'case-decide-tab-overrides',
  })

  add('status', 'decide.status', t('caseDetail.decide.tile.status.label'), {
    icon: ArrowRightLeft,
    tip: materialTip(t('caseDetail.decide.tile.status.tip')),
    state: materialHint(context.statusName),
    material: true,
    hotkey: 's',
    tileHotkey: hotkeyId('s'),
  })

  const { checklist } = context

  add('checklist', 'decide.checklist', t('caseDetail.decide.tile.checklist.label'), {
    icon: ListChecks,
    tip: lockedOut ? heldTip : t('caseDetail.decide.tile.checklist.tip'),
    state: lockedOut
      ? heldHint
      : checklist.breached > 0
        ? t('caseDetail.checklist.progressBreached', {
            done: checklist.done,
            required: checklist.required,
            n: checklist.breached,
          })
        : t('caseDetail.checklist.progress', {
            done: checklist.done,
            required: checklist.required,
          }),
    tone: checklist.breached > 0 ? 'error' : 'neutral',
    material: true,
    ...unavailable(
      checklist.required === 0,
      t('caseDetail.decide.tile.noneAvailableTip.checklist'),
      'c',
    ),
  })

  add('diary', 'decide.diary', t('caseDetail.decide.tile.diary.label'), {
    visible: context.hasRow,
    icon: CalendarClock,
    tip: t('caseDetail.decide.tile.diary.tip'),
    state: context.diary ? context.diary.text : t('caseDetail.tileState.noDiary'),
    tone: context.diary?.overdue ? 'error' : 'neutral',
    hotkey: 'd',
    tileHotkey: hotkeyId('d'),
  })

  add('hold', 'decide.hold', t('caseDetail.decide.tile.hold.label'), {
    visible: context.heldCount > 0,
    icon: Banknote,
    tip: materialTip(t('caseDetail.decide.tile.hold.tip')),
    state: materialHint(t('caseDetail.hold.tileHint', { n: context.heldCount })),
    material: true,
    hotkey: 'h',
    tileHotkey: hotkeyId('h'),
  })

  const startable = permissions.mayStart && context.startable.length > 0

  add('process', 'decide.process', t('caseDetail.decide.tile.startProcess.label'), {
    visible: permissions.mayStart,
    icon: GitBranch,
    tip: blocked ? heldTip : t('caseDetail.decide.tile.startProcess.tip'),
    state: blocked
      ? heldHint
      : t(
          'caseDetail.decide.tile.startProcess.offered',
          { n: context.startable.length },
          context.startable.length,
        ),
    disabled: blocked,
    blocked,
    disabledReason: blocked ? heldTip : '',
    testid: 'case-decide-tab-process',
    ...unavailable(
      context.startable.length === 0,
      t('caseDetail.decide.tile.noneAvailableTip.process'),
      'p',
    ),
  })

  if (startable) {
    if (!blocked) {
      for (const offered of context.startable) {
        add(
          'process',
          `decide.process.${offered.definitionKey}`,
          t('palette.startProcess', { name: offered.definitionName ?? offered.definitionKey }),
          { args: { key: offered.definitionKey } },
        )
      }
    }
  }

  add('form', 'decide.form', t('caseDetail.decide.tile.openForm.label'), {
    icon: ClipboardList,
    tip: materialTip(t('caseDetail.decide.tile.openForm.tip')),
    state: materialHint(
      t(
        'caseDetail.decide.tile.openForm.offered',
        { n: context.forms.length },
        context.forms.length,
      ),
    ),
    material: true,
    ...unavailable(context.forms.length === 0, t('caseDetail.decide.tile.noneAvailableTip.form')),
  })

  add('macro', 'decide.macro', t('caseDetail.decide.tile.macro.label'), {
    icon: Zap,
    tip: materialTip(t('caseDetail.decide.tile.macro.tip')),
    state: materialHint(
      t(
        'caseDetail.decide.tile.macro.offered',
        { n: context.macros.length },
        context.macros.length,
      ),
    ),
    material: true,
    ...unavailable(context.macros.length === 0, t('caseDetail.decide.tile.noneAvailableTip.macro')),
  })

  for (const form of context.forms) {
    add('form', `decide.form.${form.id}`, t('palette.openForm', { name: form.name ?? '' }), {
      args: { id: form.id },
      material: true,
      disabled: false,
      blocked: false,
      disabledReason: '',
    })
  }

  for (const macro of context.macros) {
    add('macro', `decide.macro.${macro.id}`, t('palette.runMacro', { name: macro.name ?? '' }), {
      args: { id: macro.id },
      material: true,
      disabled: false,
      blocked: false,
      disabledReason: '',
    })
  }

  const { view } = context
  const ratingReason = !context.open
    ? t('entityRisk.caseClosed')
    : view.rating.pending
      ? t('entityRisk.waiting')
      : ''

  add('triage', 'decide.triage', t('caseDetail.decide.tile.triage.label'), {
    visible: view.triage.present,
    icon: Bot,
    tip: t('caseDetail.decide.tile.triage.tip'),
    state:
      view.triage.stateId === acceptedState
        ? t('caseDetail.decide.tile.triage.accepted')
        : view.triage.stateId === overriddenState
          ? t('caseDetail.decide.tile.triage.overridden')
          : t('caseDetail.decide.tile.triage.pending', {
              outcome: t(
                view.triage.outcomeId === 1
                  ? 'caseDetail.agent.confirmed'
                  : view.triage.outcomeId === 2
                    ? 'caseDetail.agent.notConfirmed'
                    : 'caseDetail.agent.inconclusive',
              ),
            }),
  })

  add('assessment', 'decide.assessment', t('caseDetail.decide.tile.assessment.label'), {
    visible: view.assessment.loaded,
    icon: UserCheck,
    tip: t('caseDetail.decide.tile.assessment.tip'),
    state:
      view.assessment.likelihoodId > 0
        ? t(analystLikelihoodKeys[view.assessment.likelihoodId] ?? 'caseDetail.assessment.medium')
        : t('caseDetail.decide.tile.assessment.none'),
  })

  add('tags', 'decide.tags', t('caseDetail.decide.tile.tags.label'), {
    icon: Tag,
    tip: t('caseDetail.decide.tile.tags.tip'),
    state: view.tags.loaded
      ? t('caseDetail.decide.tile.tags.count', { n: view.tags.count }, view.tags.count)
      : '',
  })

  add('findings', 'decide.findings', t('caseDetail.decide.tile.findings.label'), {
    icon: Flag,
    tip: t('caseDetail.decide.tile.findings.tip'),
    state: view.findings.loaded
      ? t('caseDetail.decide.tile.findings.count', { n: view.findings.count }, view.findings.count)
      : '',
  })

  add('rating', 'decide.rating', t('caseDetail.decide.tile.rating.label'), {
    visible: permissions.mayRate && view.rating.keyed,
    icon: ShieldAlert,
    tip: ratingReason || t('caseDetail.decide.tile.rating.tip'),
    state: !view.rating.loaded
      ? ''
      : view.rating.pending
        ? t('entityRisk.waiting')
        : view.rating.tierId > 0
          ? t(`entityRisk.tiers.${view.rating.tierId}`)
          : t('caseDetail.decide.tile.rating.notRated'),
    disabled: ratingReason !== '',
    disabledReason: ratingReason,
  })

  add('qa', 'decide.qa', t('caseDetail.decide.tile.qa.label'), {
    visible: view.qa.eligible || view.qa.reviews > 0,
    icon: ClipboardCheck,
    tip: t('caseDetail.decide.tile.qa.tip'),
    state: view.qa.eligible
      ? t('caseDetail.decide.tile.qa.awaiting')
      : t('caseDetail.decide.tile.qa.count', { n: view.qa.reviews }, view.qa.reviews),
  })

  add('legalHold', 'decide.legalHold', t('caseDetail.decide.tile.legalHold.label'), {
    visible: permissions.mayHold && view.legalHold.loaded,
    icon: Scale,
    tip: t('caseDetail.decide.tile.legalHold.tip'),
    state: view.legalHold.held ? t('caseDetail.legalHold.held') : t('caseDetail.legalHold.notHeld'),
  })

  add('links', 'decide.links', t('caseDetail.decide.tile.links.label'), {
    icon: Link2,
    tip: t('caseDetail.decide.tile.links.tip'),
    state: view.links.loaded
      ? t('caseDetail.decide.tile.links.count', { n: view.links.count }, view.links.count)
      : '',
  })

  add('reports', 'decide.reports', t('caseDetail.decide.tile.reports.label'), {
    visible: permissions.canViewReports,
    icon: FileText,
    tip: t('caseDetail.decide.tile.reports.tip'),
    badge: view.reports.awaiting,
    state: !view.reports.loaded
      ? ''
      : view.reports.awaiting > 0
        ? t('caseDetail.decide.tile.reports.awaiting', { n: view.reports.awaiting })
        : t('caseDetail.decide.tile.reports.count', { n: view.reports.count }, view.reports.count),
  })

  add('close', 'decide.close', t('caseDetail.decide.tile.close.label'), {
    visible: context.open,
    icon: CircleX,
    tip: materialTip(t('caseDetail.decide.tile.close.tip')),
    state: materialHint(
      context.openChecklistItems === undefined
        ? ''
        : context.openChecklistItems > 0
          ? t('caseDetail.tileState.closeBlocked', { n: context.openChecklistItems })
          : t('caseDetail.tileState.closeReady'),
    ),
    tone: 'error',
    material: true,
    disabled: context.busy || blocked,
    hotkey: 'x',
    tileHotkey: hotkeyId('x'),
    testid: 'case-close',
  })

  add('journalTags', 'decide.journalTags', t('caseDetail.decide.tile.journalTags.label'), {
    visible: context.journal.live && context.journal.selected > 0,
    icon: Tag,
    tip: t('caseDetail.decide.tile.journalTags.tip'),
    testid: 'case-journal-tags',
  })

  add('journalTagAll', 'decide.journalTagAll', t('caseDetail.decide.tile.journalTagAll.label'), {
    visible: context.journal.live,
    icon: Tags,
    tip: t('caseDetail.decide.tile.journalTagAll.tip'),
    disabled: !context.journal.taggable,
    disabledReason: context.journal.taggable ? '' : t('journal.tags.allUnavailable'),
    testid: 'case-journal-tag-all',
  })

  add('journalViews', 'decide.journalViews', t('caseDetail.decide.tile.journalViews.label'), {
    visible: context.journal.live,
    icon: FolderOpen,
    tip: t('caseDetail.decide.tile.journalViews.tip'),
    badge: context.journal.views,
    testid: 'case-journal-views',
  })

  add('reopen', 'decide.reopen', t('caseDetail.decide.tile.reopen.label'), {
    visible: !context.open,
    icon: RotateCcw,
    tip: t('caseDetail.decide.tile.reopen.tip'),
    state: context.closedBy ?? '',
    disabled: context.busy,
    hotkey: 'x',
    tileHotkey: hotkeyId('x'),
    testid: 'case-reopen',
  })

  return list
}
