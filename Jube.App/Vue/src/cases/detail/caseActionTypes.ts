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

import type { Component } from 'vue'

export type CaseActionId =
  | 'take'
  | 'release'
  | 'reopen'
  | 'takeOver'
  | 'step'
  | 'note'
  | 'research'
  | 'diary'
  | 'status'
  | 'checklist'
  | 'override'
  | 'overrides'
  | 'hold'
  | 'close'
  | 'process'
  | 'form'
  | 'macro'
  | 'assessment'
  | 'tags'
  | 'legalHold'
  | 'rating'
  | 'triage'
  | 'qa'
  | 'findings'
  | 'links'
  | 'reports'
  | 'journalTags'
  | 'journalTagAll'
  | 'journalViews'

export type CasePanel =
  | 'note'
  | 'research'
  | 'status'
  | 'diary'
  | 'forms'
  | 'hold'
  | 'suppress'
  | 'suppression'
  | 'checklist'
  | 'override'
  | 'processTask'
  | 'processStart'
  | 'macro'
  | 'takeOver'
  | 'close'
  | 'assessment'
  | 'tags'
  | 'legalHold'
  | 'rating'
  | 'triage'
  | 'qa'
  | 'links'
  | 'reports'
  | 'journalTags'
  | 'journalTagAll'
  | 'journalViews'

export interface CaseActionArgs {
  taskId?: string
  key?: string
  id?: number
  guid?: string
}

export interface CasePermissions {
  canSuppress: boolean
  canForce: boolean
  canOverrideChecklist: boolean
  mayTakeOver: boolean
  mayComplete: boolean
  mayStart: boolean
  mayHold: boolean
  mayRate: boolean
  canViewReports: boolean
  canFileReports: boolean
  canApproveReports: boolean
}

export type Translate = (key: string, named?: Record<string, unknown>, plural?: number) => string

export interface CaseViewState {
  assessment: { loaded: boolean; likelihoodId: number }
  tags: { loaded: boolean; count: number }
  legalHold: { loaded: boolean; held: boolean }
  rating: { keyed: boolean; loaded: boolean; tierId: number; pending: boolean }
  triage: { present: boolean; outcomeId: number; stateId: number }
  qa: { loaded: boolean; eligible: boolean; reviews: number }
  findings: { loaded: boolean; count: number }
  links: { loaded: boolean; count: number }
  reports: { loaded: boolean; count: number; awaiting: number }
}

export interface CaseActionContext {
  permissions: CasePermissions
  open: boolean
  locked: boolean
  mine: boolean
  holder: string
  busy: boolean
  hasRow: boolean
  statusName: string
  checklist: { required: number; done: number; breached: number }
  heldCount: number
  suppressionCount?: number
  noteSummary?: { count: number; last: string } | null
  researchCount?: number | null
  diary?: { text: string; overdue: boolean } | null
  openChecklistItems?: number
  closedBy?: string
  actionableCount: number
  tasks: { taskId: string; name: string }[]
  startable: { definitionKey: string; definitionName?: string | null }[]
  forms: { id: number; name: string | null }[]
  macros: { id: number; name: string | null }[]
  view: CaseViewState
  journal: { live: boolean; selected: number; views: number; taggable: boolean }
}

export interface CaseAction {
  id: CaseActionId
  args?: CaseActionArgs
  commandId: string
  title: string
  icon?: Component
  label: string
  tip: string
  state: string
  badge?: number
  hotkey?: string
  tileHotkey?: string
  tone: 'neutral' | 'error' | 'primary'
  visible: boolean
  disabled: boolean
  blocked: boolean
  disabledReason: string
  material: boolean
  testid: string
}
