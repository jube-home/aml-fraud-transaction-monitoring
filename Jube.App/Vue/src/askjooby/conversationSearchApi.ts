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

import { useApi } from '../api/useApi'
import {
  healthFlagIds,
  livePollMilliseconds,
  runStateIds,
  type HealthFlag,
  type RunRow,
} from './askJoobyRunMonitorApi'
import { effortRank, levelRank, type EffortGrade, type HealthLevel } from './turnHealth'
import type { TranscriptEntry } from './types'

export const readConversationsPermission = 91
export const readRunsPermission = 89
export const controlRunsPermission = 90
export const conversationsPermissions = [
  readRunsPermission,
  controlRunsPermission,
  readConversationsPermission,
]

export const conversationOrigins = [
  'User',
  'CaseNarrative',
  'CaseTriage',
  'ProcessStep',
  'Benchmark',
] as const

export type ConversationOrigin = (typeof conversationOrigins)[number]

export const conversationStates = ['Active', 'Deleted', 'Both'] as const

export type ConversationState = (typeof conversationStates)[number]

export interface ConversationRow {
  id: number
  guid: string | null
  title: string | null
  createdUser: string | null
  runAsUser: string | null
  origin: ConversationOrigin
  createdDate: string | null
  lastActivityDate: string | null
  deleted: boolean
  deletedDate: string | null
  deletedUser: string | null
  messages: number
  turns: number
  flagged: boolean
  guardRejected: boolean
  excerpt: string | null
  caseId: number | null
  processInstanceId: number | null
  liveTurns: number
  healthLevel: HealthLevel | null
  healthEffort: EffortGrade | null
  health: HealthFlag[]
  inputTokens: number
  outputTokens: number
  cachedInputTokens: number
}

export interface ConversationAccess {
  canReadTranscript: boolean
  canReadTurns: boolean
  canControl: boolean
}

export interface ConversationList extends ConversationAccess {
  landlord: boolean
  hasMore: boolean
  nextAfterId: number | null
  liveCount: number
  rows: ConversationRow[]
}

export interface ConversationDetail extends ConversationAccess {
  summary: ConversationRow
  entries: TranscriptEntry[]
  turns: RunRow[]
}

export interface ConversationTurn {
  rootRunId: number
  conversationId: number
}

export interface ConversationFilter {
  text: string
  user: string
  origin: string
  state: ConversationState
  from: string
  to: string
  flagged: boolean
  guardRejected: boolean
  turnState: number | ''
  stopReason: number | ''
  health: number | ''
  agent: string
  level: number | ''
  effort: number | ''
}

export const emptyFilter: ConversationFilter = {
  text: '',
  user: '',
  origin: '',
  state: 'Active',
  from: '',
  to: '',
  flagged: false,
  guardRejected: false,
  turnState: '',
  stopReason: '',
  health: '',
  agent: '',
  level: '',
  effort: '',
}

const base = '/api/AskJoobyConversationSearch'

export const conversationsKey = (filter: ConversationFilter, after: number | null) =>
  ['service', 'AskJoobyConversationSearch', 'list', filter, after] as const

export const conversationKey = (id: number) =>
  ['service', 'AskJoobyConversationSearch', 'conversation', id] as const

export function filterQuery(
  filter: ConversationFilter,
  afterId: number | null,
): Record<string, string | number | boolean> {
  const query: Record<string, string | number | boolean> = {}

  for (const key of ['text', 'user', 'origin', 'agent'] as const) {
    if (filter[key].trim() !== '') query[key] = filter[key].trim()
  }

  if (filter.state !== 'Active') query.state = filter.state

  if (filter.from !== '') query.from = new Date(filter.from).toISOString()

  if (filter.to !== '') query.to = new Date(filter.to).toISOString()

  if (filter.flagged) query.flagged = true

  if (filter.guardRejected) query.guardRejected = true

  if (filter.turnState !== '') query.turnStateId = filter.turnState

  if (filter.stopReason !== '') query.stopReasonId = filter.stopReason

  if (filter.health !== '') query.healthFlagId = filter.health

  if (filter.level !== '') query.healthLevelId = filter.level

  if (filter.effort !== '') query.healthEffortId = filter.effort

  if (afterId !== null) query.afterId = afterId

  return query
}

export const conversationSearchApi = {
  list: (filter: ConversationFilter, afterId: number | null) =>
    useApi<ConversationList>(base, { method: 'POST', body: filterQuery(filter, afterId) }),
  get: (id: number) => useApi<ConversationDetail>(`${base}/${id}`),
  turn: (rootRunId: number) => useApi<ConversationTurn>(`${base}/Turns/${rootRunId}`),
  transcriptUrl: (id: number) => `${base}/${id}/Transcript`,
  auditUrl: (id: number) => `${base}/${id}/Audit`,
  fileUrl: (id: number, fileId: number) => `${base}/${id}/Files/${fileId}`,
  fileText: (id: number, fileId: number) => useApi<string>(`${base}/${id}/Files/${fileId}`),
}

export function pollInterval(
  list: ConversationList | undefined,
  filter: ConversationFilter,
): number | false {
  const wantsLive =
    filter.turnState === runStateIds.Live || (list?.rows.some((row) => row.liveTurns > 0) ?? false)

  return wantsLive ? livePollMilliseconds : false
}

export function filtersTurns(filter: ConversationFilter): boolean {
  return (
    filter.turnState !== '' ||
    filter.stopReason !== '' ||
    filter.health !== '' ||
    filter.level !== '' ||
    filter.effort !== '' ||
    filter.agent.trim() !== ''
  )
}

export function turnMatches(row: RunRow, filter: ConversationFilter): boolean {
  if (filter.turnState !== '' && row.stateId !== filter.turnState) return false

  if (filter.stopReason !== '' && row.stopReasonId !== filter.stopReason) return false

  if (filter.health !== '' && !row.health.some((flag) => healthFlagIds[flag] === filter.health))
    return false

  if (filter.agent.trim() !== '' && row.agent !== filter.agent.trim()) return false

  if (filter.level !== '' && levelRank(row.peakHealthLevel) < filter.level) return false

  return filter.effort === '' || effortRank(row.peakHealthEffort) >= filter.effort
}

export function matchingTurns(rows: RunRow[], filter: ConversationFilter | undefined): number[] {
  return filter === undefined || !filtersTurns(filter)
    ? []
    : rows.filter((row) => turnMatches(row, filter)).map((row) => row.rootRunId)
}

export function originClass(origin: ConversationOrigin): string {
  return origin === 'User' ? 'badge-ghost' : 'badge-info'
}

export interface ExcerptPart {
  text: string
  match: boolean
}

export function excerptParts(excerpt: string | null): ExcerptPart[] {
  const parts: ExcerptPart[] = []
  let rest = excerpt ?? ''

  while (rest !== '') {
    const start = rest.indexOf('[[')
    const stop = start < 0 ? -1 : rest.indexOf(']]', start + 2)

    if (start < 0 || stop < 0) {
      parts.push({ text: rest, match: false })

      break
    }

    if (start > 0) parts.push({ text: rest.slice(0, start), match: false })

    parts.push({ text: rest.slice(start + 2, stop), match: true })
    rest = rest.slice(stop + 2)
  }

  return parts
}
