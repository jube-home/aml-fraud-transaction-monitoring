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

export const promptAdditionAction = { set: 1, delete: 2, revert: 3 } as const

export interface PromptAddition {
  guid: string
  scope: string
  body: string
  description: string | null
  active: boolean
  version: number
  createdUser: string | null
  createdDate: string | null
  updatedUser: string | null
  updatedDate: string | null
}

export interface PromptAdditionList {
  tenantRegistryId: number
  canWrite: boolean
  landlord: boolean
  hash: string | null
  maximumBodyCharacters: number
  maximumDescriptionCharacters: number
  maximumActive: number
  maximumTotalCharacters: number
  activeCharacters: number
  scopes: string[]
  additions: PromptAddition[]
}

export interface PromptAdditionVersion {
  version: number
  actionId: number
  scope: string
  body: string | null
  description: string | null
  active: boolean
  revertedFromVersion: number | null
  changeNote: string | null
  createdUser: string | null
  createdDate: string | null
}

export interface PromptAdditionDraft {
  scope: string
  body: string
  description: string
  active: boolean
  changeNote: string
}

const base = '/api/AskJoobyPromptAddition'

export const promptAdditionsKey = () => ['service', 'AskJoobyPromptAddition'] as const

export const promptAdditionVersionsKey = (guid: string) =>
  ['service', 'AskJoobyPromptAddition', guid, 'versions'] as const

export const promptAdditionsApi = {
  list: () => useApi<PromptAdditionList>(`${base}`),
  versions: (guid: string) => useApi<PromptAdditionVersion[]>(`${base}/${guid}/Versions`),
  create: (draft: PromptAdditionDraft) =>
    useApi<PromptAddition>(base, { method: 'POST', body: { ...draft } }),
  update: (guid: string, draft: PromptAdditionDraft, expectedVersion: number) =>
    useApi<PromptAddition>(`${base}/${guid}`, {
      method: 'PUT',
      body: { ...draft, expectedVersion },
    }),
  remove: (guid: string, changeNote: string, expectedVersion: number) =>
    useApi<undefined>(`${base}/${guid}/Delete`, {
      method: 'POST',
      body: { changeNote, expectedVersion },
    }),
  revert: (guid: string, version: number, changeNote: string, expectedVersion: number) =>
    useApi<PromptAddition>(`${base}/${guid}/Revert`, {
      method: 'POST',
      body: { version, changeNote, expectedVersion },
    }),
}

export function emptyDraft(): PromptAdditionDraft {
  return { scope: 'All', body: '', description: '', active: true, changeNote: '' }
}

export function draftOf(addition: PromptAddition): PromptAdditionDraft {
  return {
    scope: addition.scope,
    body: addition.body,
    description: addition.description ?? '',
    active: addition.active,
    changeNote: '',
  }
}

export function draftIssue(
  draft: PromptAdditionDraft,
  limits: { maximumBodyCharacters: number; maximumDescriptionCharacters: number },
): 'noBody' | 'longBody' | 'longDescription' | null {
  const body = draft.body.trim()

  if (body === '') return 'noBody'

  if (body.length > limits.maximumBodyCharacters) return 'longBody'

  if (draft.description.trim().length > limits.maximumDescriptionCharacters)
    return 'longDescription'

  return null
}

export type PromptAdditionAddress =
  { kind: 'list' } | { kind: 'new' } | { kind: 'addition'; guid: string }

export function encodePromptAdditionAddress(address: PromptAdditionAddress): string {
  if (address.kind === 'new') return 'new'

  return address.kind === 'addition' ? `addition:${encodeURIComponent(address.guid)}` : ''
}

export function decodePromptAdditionAddress(text: string | undefined): PromptAdditionAddress {
  const [kind, guid] = (text ?? '').split(':')

  if (kind === 'new' && guid === undefined) return { kind: 'new' }

  if (kind !== 'addition' || !guid) return { kind: 'list' }

  try {
    return { kind: 'addition', guid: decodeURIComponent(guid) }
  } catch {
    return { kind: 'list' }
  }
}
