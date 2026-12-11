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

export const previewRows = 50

export interface SourceField {
  guid: string
  memberId: number
  group: string
  entity: string
  memberName: string
  id: string
  path: string
  dataTypeId: number
  archiveKey: boolean
}

export interface SourcePreviewMember {
  guid: string
  memberId: number
  memberName: string
  path: string
  dataTypeId: number
  coverage: number
  samples: string[]
  masked: boolean
}

export interface SourcePreview {
  rowCount: number
  members: SourcePreviewMember[]
  result?: SourcePreviewMember | null
}

export interface SourceEntity {
  name: string
  kindKey: string
  fields: SourceField[]
}

export interface SourceGroup {
  name: string
  entities: SourceEntity[]
}

const base = '/api/CaseWorkflowXPath'

export const extractionSourceApi = {
  fields: (caseWorkflowId: number) => useApi<SourceField[]>(`${base}/Fields/${caseWorkflowId}`),
  preview: (caseWorkflowId: number, sourceGuid: string, sourceMemberId: number) =>
    useApi<SourcePreview | undefined>(`${base}/Preview`, {
      method: 'POST',
      body: { caseWorkflowId, sourceGuid, sourceMemberId, limit: previewRows },
    }),
  previewComposition: (caseWorkflowId: number, compositionKindId: number, composition: string) =>
    useApi<SourcePreview | undefined>(`${base}/Preview`, {
      method: 'POST',
      body: { caseWorkflowId, compositionKindId, composition, limit: previewRows },
    }),
}

export function isChosen(field: SourceField, guid: unknown, memberId: unknown): boolean {
  return (
    typeof guid === 'string' &&
    !/^[0-]+$/.test(guid) &&
    field.guid.toLowerCase() === guid.toLowerCase() &&
    field.memberId === Number(memberId ?? 0)
  )
}

export function sourceGroups(fields: readonly SourceField[], search: string): SourceGroup[] {
  const wanted = search.trim().toLowerCase()
  const groups = new Map<string, Map<string, SourceEntity>>()

  for (const field of [...fields].sort(
    (a, b) =>
      a.group.localeCompare(b.group) || a.entity.localeCompare(b.entity) || a.memberId - b.memberId,
  )) {
    const text = `${field.group} ${field.entity} ${field.memberName} ${field.id} ${field.path}`

    if (wanted && !text.toLowerCase().includes(wanted)) continue

    const entities = groups.get(field.group) ?? new Map<string, SourceEntity>()
    const kindKey = `${field.id.split('.')[0]}.${field.entity}`.replace(
      /^ShadowActivation\./,
      'Activation.',
    )
    const entity = entities.get(kindKey) ?? { name: field.entity, kindKey, fields: [] }

    entity.fields.push(field)
    entities.set(kindKey, entity)
    groups.set(field.group, entities)
  }

  return [...groups].map(([name, entities]) => ({ name, entities: [...entities.values()] }))
}
