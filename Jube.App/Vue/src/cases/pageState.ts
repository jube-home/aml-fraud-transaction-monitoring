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

import { pageTabs, tabKeys } from '../layout/pageTabs'

import { asFilterSort } from './labels'

export const defaultView = 6
export const defaultSort = 0
export const pageSize = 100

export const tabs = tabKeys(pageTabs.cases)

export type CasesTab = (typeof tabs)[number]

export const defaultTab: CasesTab = 'queue'

export type CaseSource =
  | { kind: 'view'; view: number }
  | { kind: 'workflow'; guid: string }
  | { kind: 'own'; guid: string }

export interface CasesPageState {
  workflow: string
  source: CaseSource
  sort: number
  caseId: number | null
  tab: CasesTab
}

export function defaultSortFor(source: CaseSource): number {
  return source.kind === 'view' ? defaultSort : asFilterSort
}

export function sortOnChoosing(current: number, source: CaseSource): number {
  if (source.kind !== 'view') return asFilterSort

  return current === asFilterSort ? defaultSort : current
}

export const defaultState: CasesPageState = {
  workflow: '',
  source: { kind: 'view', view: defaultView },
  sort: defaultSort,
  caseId: null,
  tab: defaultTab,
}

type Query = Record<string, unknown>

function first(value: unknown): string | undefined {
  const single = Array.isArray(value) ? value[0] : value

  return typeof single === 'string' ? single : undefined
}

function integer(value: string | undefined, min: number, max: number): number | null {
  if (value === undefined || !/^\d+$/.test(value)) return null

  const parsed = Number(value)

  return parsed >= min && parsed <= max ? parsed : null
}

const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

function guid(value: string | undefined): string | null {
  return value !== undefined && guidPattern.test(value) ? value.toLowerCase() : null
}

export function parseState(query: Query): CasesPageState {
  const workflow = guid(first(query.wf)) ?? ''
  const workflowFilter = guid(first(query.filter))
  const own = guid(first(query.mine))
  const view = integer(first(query.view), 1, 9)

  const source: CaseSource = workflowFilter
    ? { kind: 'workflow', guid: workflowFilter }
    : own
      ? { kind: 'own', guid: own }
      : { kind: 'view', view: view ?? defaultView }

  const tab = first(query.tab)

  return {
    workflow,
    source,
    sort: integer(first(query.sort), 0, 7) ?? defaultSortFor(source),
    caseId: integer(first(query.case), 1, 2_147_483_647),
    tab: (tabs as readonly string[]).includes(tab ?? '') ? (tab as CasesTab) : defaultTab,
  }
}

export function serialiseState(state: CasesPageState): Record<string, string> {
  const query: Record<string, string> = {}

  if (state.workflow !== '') query.wf = state.workflow

  if (state.source.kind === 'workflow') query.filter = state.source.guid
  else if (state.source.kind === 'own') query.mine = state.source.guid
  else if (state.source.view !== defaultView) query.view = String(state.source.view)

  if (state.sort !== defaultSortFor(state.source)) query.sort = String(state.sort)
  if (state.caseId !== null) query.case = String(state.caseId)
  if (state.tab !== defaultTab) query.tab = state.tab

  return query
}

export function sameSource(a: CaseSource, b: CaseSource): boolean {
  if (a.kind !== b.kind) return false

  return a.kind === 'view' ? a.view === (b as typeof a).view : a.guid === (b as typeof a).guid
}

export function sameState(a: CasesPageState, b: CasesPageState): boolean {
  return (
    a.workflow === b.workflow &&
    a.sort === b.sort &&
    a.caseId === b.caseId &&
    a.tab === b.tab &&
    sameSource(a.source, b.source)
  )
}

export function sourceKey(source: CaseSource): string {
  return source.kind === 'view' ? `view:${source.view}` : `${source.kind}:${source.guid}`
}

export function requestFor(
  state: CasesPageState,
  skip = 0,
  find = '',
): import('./types').CaseSearchRequest {
  const request: import('./types').CaseSearchRequest = {
    caseWorkflowGuid: state.workflow,
    sort: state.sort,
    take: pageSize,
    skip,
  }

  if (state.source.kind === 'view') request.view = state.source.view
  else if (state.source.kind === 'workflow') request.caseWorkflowFilterGuid = state.source.guid
  else request.caseSearchFilterGuid = state.source.guid

  if (find.trim() !== '') request.caseKeyValue = find.trim()

  return request
}

const stateKeys = ['wf', 'view', 'filter', 'mine', 'sort', 'case', 'tab']

export function mergeState(query: Query, state: CasesPageState): Record<string, string> {
  const kept = Object.fromEntries(
    Object.entries(query).flatMap(([key, value]) => {
      const single = first(value)

      return !stateKeys.includes(key) && single !== undefined ? [[key, single]] : []
    }),
  )

  return { ...kept, ...serialiseState(state) }
}

export function tabStep(key: string, rtl: boolean): number {
  if (key === 'ArrowRight') return rtl ? -1 : 1
  if (key === 'ArrowLeft') return rtl ? 1 : -1

  return 0
}
