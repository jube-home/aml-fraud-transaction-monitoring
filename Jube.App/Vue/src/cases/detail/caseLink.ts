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
import type { LocationQueryRaw, LocationQueryValue } from 'vue-router'
import type { CaseActionArgs, CaseActionId } from './caseActionTypes'

export const deepLinkIds: CaseActionId[] = [
  'step',
  'note',
  'research',
  'diary',
  'status',
  'checklist',
  'override',
  'overrides',
  'hold',
  'close',
  'process',
  'form',
  'macro',
  'assessment',
  'tags',
  'legalHold',
  'rating',
  'triage',
  'qa',
  'findings',
  'links',
  'reports',
  'journalTags',
  'journalTagAll',
  'journalViews',
]

export interface CaseLink {
  id: CaseActionId | string
  ref: string
}

type QueryValue = LocationQueryValue | LocationQueryValue[] | undefined

function first(value: QueryValue): string {
  const single = Array.isArray(value) ? value[0] : value

  return typeof single === 'string' ? single : ''
}

export function caseActionQuery(id: string, ref?: string | number): LocationQueryRaw {
  return ref === undefined || ref === '' ? { action: id } : { action: id, ref: String(ref) }
}

export function caseActionLocation(caseId: number, id?: string, ref?: string | number) {
  return id === undefined
    ? { name: 'caseDetail', params: { caseId } }
    : { name: 'caseDetail', params: { caseId }, query: caseActionQuery(id, ref) }
}

export function parseCaseLink(query: Record<string, QueryValue>): CaseLink | null {
  const action = first(query.action)

  if (action !== '') return { id: action, ref: first(query.ref) }

  const legacy = first(query.suppression)

  return legacy === '' ? null : { id: 'overrides', ref: legacy }
}

export function caseLinkArgs(link: CaseLink): CaseActionArgs | undefined | null {
  const number = Number(link.ref)
  const numeric = Number.isInteger(number) && number > 0

  switch (link.id) {
    case 'step':
      return link.ref === '' ? null : { taskId: link.ref }
    case 'process':
      return link.ref === '' ? undefined : { key: link.ref }
    case 'form':
    case 'macro':
      if (link.ref === '') return undefined

      return numeric ? { id: number } : null
    case 'hold':
    case 'reports':
      return link.ref === '' ? undefined : { guid: link.ref }
    case 'overrides':
      if (link.ref === '') return undefined

      return numeric ? { id: number } : null
    default:
      return undefined
  }
}

export function strippedQuery(query: Record<string, QueryValue>): LocationQueryRaw {
  return { ...query, action: undefined, ref: undefined, suppression: undefined }
}

export function carriesCaseLink(query: Record<string, QueryValue>): boolean {
  return query.action !== undefined || query.ref !== undefined || query.suppression !== undefined
}
