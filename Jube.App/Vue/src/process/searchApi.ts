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

import {useApi} from '../api/useApi'

export const searchPermission = 82

export type SearchState = 'running' | 'completed' | 'all'
export type SearchSort = 'started' | 'age' | 'due' | 'lastChange'

export const waitKinds = {role: 1, person: 2, timer: 3, message: 4, nothing: 5} as const

const waitKindNames: Record<string, number> = {ROLE: 1, PERSON: 2, TIMER: 3, MESSAGE: 4, NONE: 5}

export function waitKindOf(value: unknown): number | null {
  if (typeof value === 'number') return value
  if (typeof value === 'string') return waitKindNames[value.toUpperCase()] ?? null

  return null
}

export interface SearchFilters {
  state: SearchState
  definitionKey: string
  businessKey: string
  caseKeyValue: string
  startedUser: string
  waitingOn: string
  stepKey: string
  overdue: boolean
  hasIncident: boolean
  startedFrom: string
  startedTo: string
  endedFrom: string
  endedTo: string
  sort: SearchSort
  desc: boolean
}

export interface SearchRow {
  instanceId: number
  definitionKey: string
  definitionName: string | null
  businessKey: string
  caseId: number | null
  caseKeyValue: string | null
  state: 'RUNNING' | 'COMPLETED' | 'CANCELLED'
  stepName: string | null
  waitingOnKind: number | null
  waitingOnName: string | null
  waitingSince: string | null
  dueDate: string | null
  overdue: boolean
  hasIncident: boolean
  startedUser: string
  createdDate: string
  endedDate: string | null
  outcome: string | null
  mirroredDate: string | null
}

export interface Facet {
  name: string
  count: number
}

export interface SearchResult {
  rows: SearchRow[]
  total: number
  nextCursor: string | null
  byState: Facet[]
  byDefinition: Facet[]
  byStep: Facet[]
}

export interface StepStatistic {
  definitionKey: string
  definitionName: string | null
  stepName: string
  running: number
  completedLast24Hours: number
  overdue: number
  incidents: number
  averageMinutesInStep: number | null
}

export const searchPageSize = 50

export const searchKey = ['service', 'ProcessSearch'] as const
export const statisticsKey = [...searchKey, 'statistics'] as const

export const defaultFilters: SearchFilters = {
  state: 'running',
  definitionKey: '',
  businessKey: '',
  caseKeyValue: '',
  startedUser: '',
  waitingOn: '',
  stepKey: '',
  overdue: false,
  hasIncident: false,
  startedFrom: '',
  startedTo: '',
  endedFrom: '',
  endedTo: '',
  sort: 'started',
  desc: true,
}

const base = '/api/ProcessSearch'
const states: SearchState[] = ['running', 'completed', 'all']
const sorts: SearchSort[] = ['started', 'age', 'due', 'lastChange']
const textFields = [
  'definitionKey',
  'businessKey',
  'caseKeyValue',
  'startedUser',
  'waitingOn',
  'stepKey',
  'startedFrom',
  'startedTo',
  'endedFrom',
  'endedTo',
] as const

type Query = Record<string, string | null | (string | null)[] | undefined>

function single(value: string | null | (string | null)[] | undefined): string {
  const first = Array.isArray(value) ? value[0] : value

  return first ?? ''
}

export function filtersFromQuery(query: Query): SearchFilters {
  const filters: SearchFilters = {...defaultFilters}
  const state = single(query.state) as SearchState
  const sort = single(query.sort) as SearchSort

  if (states.includes(state)) filters.state = state
  if (sorts.includes(sort)) filters.sort = sort

  for (const field of textFields) filters[field] = single(query[field]).trim()

  filters.overdue = single(query.overdue) === 'true'
  filters.hasIncident = single(query.hasIncident) === 'true'
  filters.desc = single(query.desc) !== 'false'

  return filters
}

export function queryFromFilters(filters: SearchFilters): Record<string, string> {
  const query: Record<string, string> = {}

  if (filters.state !== defaultFilters.state) query.state = filters.state
  if (filters.sort !== defaultFilters.sort) query.sort = filters.sort
  if (!filters.desc) query.desc = 'false'
  if (filters.overdue) query.overdue = 'true'
  if (filters.hasIncident) query.hasIncident = 'true'

  for (const field of textFields) if (filters[field] !== '') query[field] = filters[field]

  return query
}

export function requestOf(
  filters: SearchFilters,
  cursor: string | undefined,
): Record<string, string | number | boolean> {
  const request: Record<string, string | number | boolean> = {
    ...queryFromFilters(filters),
    state: filters.state,
    sort: filters.sort,
    desc: filters.desc,
    limit: searchPageSize,
  }

  if (cursor) request.cursor = cursor

  return request
}

export function searchLink(patch: Partial<SearchFilters>): {name: string; query: Record<string, string>} {
  return {name: 'adminProcessInstances', query: queryFromFilters({...defaultFilters, ...patch})}
}

export function waitingMode(waitingOn: string): string {
  if (waitingOn.startsWith('role:')) return 'role'
  if (waitingOn.startsWith('user:')) return 'user'

  return waitingOn
}

export function waitingName(waitingOn: string): string {
  const at = waitingOn.indexOf(':')

  return at < 0 ? '' : waitingOn.slice(at + 1)
}

export const searchApi = {
  search: async (request: Record<string, string | number | boolean>) => {
    const result = await useApi<SearchResult>(base, {query: request})

    return {...result, rows: result.rows.map((row) => ({...row, waitingOnKind: waitKindOf(row.waitingOnKind)}))}
  },
  statistics: async () => {
    const rows = await useApi<StepStatistic[]>(`${base}/Statistics`)

    return rows.map((row) => ({...row, stepName: row.stepName ?? ''}))
  },
}
