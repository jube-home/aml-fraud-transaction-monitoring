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
import type { TranscriptEntry } from './types'

export const readConversationsPermission = 91

export const conversationOrigins = ['User', 'CaseNarrative', 'CaseTriage', 'ProcessStep'] as const

export type ConversationOrigin = (typeof conversationOrigins)[number]

export const conversationStates = ['Active', 'Deleted', 'Both'] as const

export type ConversationState = (typeof conversationStates)[number]

export interface ConversationRow {
  id: number
  guid: string | null
  tenantRegistryId: number | null
  tenantName: string | null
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
}

export interface ConversationList {
  landlord: boolean
  hasMore: boolean
  nextAfterId: number | null
  rows: ConversationRow[]
}

export interface ConversationDetail {
  summary: ConversationRow
  entries: TranscriptEntry[]
}

export interface ConversationFilter {
  text: string
  user: string
  origin: string
  state: ConversationState
  tenant: string
  from: string
  to: string
  flagged: boolean
  guardRejected: boolean
}

export const emptyFilter: ConversationFilter = {
  text: '',
  user: '',
  origin: '',
  state: 'Active',
  tenant: '',
  from: '',
  to: '',
  flagged: false,
  guardRejected: false,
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

  for (const key of ['text', 'user', 'origin'] as const) {
    if (filter[key].trim() !== '') query[key] = filter[key].trim()
  }

  if (filter.state !== 'Active') query.state = filter.state

  const tenant = Number.parseInt(filter.tenant, 10)

  if (Number.isInteger(tenant) && tenant > 0) query.tenantRegistryId = tenant

  if (filter.from !== '') query.from = new Date(filter.from).toISOString()

  if (filter.to !== '') query.to = new Date(filter.to).toISOString()

  if (filter.flagged) query.flagged = true

  if (filter.guardRejected) query.guardRejected = true

  if (afterId !== null) query.afterId = afterId

  return query
}

export const conversationSearchApi = {
  list: (filter: ConversationFilter, afterId: number | null) =>
    useApi<ConversationList>(base, { method: 'POST', body: filterQuery(filter, afterId) }),
  get: (id: number) => useApi<ConversationDetail>(`${base}/${id}`),
  transcriptUrl: (id: number) => `${base}/${id}/Transcript`,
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
