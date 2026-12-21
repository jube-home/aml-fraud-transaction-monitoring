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

export type ProcessBranch = 'versions' | 'instances'

export type ProcessSection = 'definitions' | 'search' | 'hours' | 'status' | 'map'

export const processSections: ProcessSection[] = ['definitions', 'search', 'hours', 'status', 'map']

export interface ProcessAddress {
  definitionId: number | undefined
  branch: ProcessBranch | undefined
  versionId: number | undefined
  instanceId: number | undefined
  section?: ProcessSection | undefined
}

const branches: ProcessBranch[] = ['versions', 'instances']
const identifier = /^[1-9]\d{0,9}$/

function identifierOf(text: string | undefined): number | undefined {
  return text !== undefined && identifier.test(text) ? Number(text) : undefined
}

export function encodeProcessAddress(address: ProcessAddress): string {
  if (address.definitionId === undefined)
    return address.section === undefined ? '' : `section:${address.section}`

  const parts = [`definition:${address.definitionId}`]

  if (address.branch) parts.push(address.branch)

  if (address.branch === 'versions' && address.versionId !== undefined)
    parts.push(`version:${address.versionId}`)

  if (address.branch === 'instances' && address.instanceId !== undefined) {
    parts.push(`instance:${address.instanceId}`)
  }

  return parts.join(',')
}

export function decodeProcessAddress(text: string | undefined): ProcessAddress {
  const empty: ProcessAddress = {
    definitionId: undefined,
    branch: undefined,
    versionId: undefined,
    instanceId: undefined,
  }

  if (!text) return empty

  const parts = text.split(',')
  const [head, id] = (parts[0] ?? '').split(':')
  const definitionId = identifierOf(id)

  if (head === 'section') {
    const section = processSections.find((candidate) => candidate === id)

    return section === undefined ? empty : { ...empty, section }
  }

  if (head !== 'definition' || definitionId === undefined) return empty

  const branch = branches.find((candidate) => candidate === parts[1])
  const [leafHead, leafText] = (parts[2] ?? '').split(':')
  const versionId =
    branch === 'versions' && leafHead === 'version' ? identifierOf(leafText) : undefined
  const instanceId =
    branch === 'instances' && leafHead === 'instance' ? identifierOf(leafText) : undefined

  return { definitionId, branch, versionId, instanceId }
}
