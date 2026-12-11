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

import type { TileDefinition } from './types'

export const starterColumns = 4
export const starterRows = 2

export function uniqueName(wanted: string, tiles: TileDefinition[]): string {
  const taken = new Set(tiles.map((tile) => (tile.name ?? '').toLowerCase()))

  if (!taken.has(wanted.toLowerCase())) return wanted

  for (let next = 2; ; next += 1) {
    const candidate = `${wanted} ${next}`

    if (!taken.has(candidate.toLowerCase())) return candidate
  }
}

export function starterTile(
  registryId: number,
  name: string,
  message: string,
  priority: number,
): Record<string, unknown> {
  return {
    id: 0,
    visualisationRegistryId: registryId,
    name,
    active: true,
    locked: false,
    command: `SELECT '${message.replaceAll("'", "''")}' AS "Message"`,
    priority,
    includeGrid: true,
    displayKindId: 0,
    columnSpan: starterColumns,
    rowSpan: starterRows,
    columnStart: 0,
    rowStart: 0,
    templateText: null,
    description: null,
    mapping: [],
  }
}

const serverOwned = [
  'id',
  'guid',
  'version',
  'createdUser',
  'createdDate',
  'updatedUser',
  'updatedDate',
  'deletedUser',
  'deletedDate',
  'locked',
]

export function copyOfTile(
  source: Record<string, unknown>,
  name: string,
  priority: number,
): Record<string, unknown> {
  const copy: Record<string, unknown> = { ...source }

  for (const key of serverOwned) delete copy[key]

  return { ...copy, id: 0, locked: false, name, priority, columnStart: 0, rowStart: 0 }
}

export function nextPriority(tiles: TileDefinition[]): number {
  return tiles.reduce((most, tile) => Math.max(most, tile.priority), 0) + 10
}
