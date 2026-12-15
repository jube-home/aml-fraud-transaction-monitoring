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

import { escapeToken, tokenGrammar } from '../naming/tokenName'
import { parameterType } from './types'
import type { ParameterDefinition, TileDefinition } from './types'

export interface ParameterUse {
  name: string
  tiles: number[]
}

export interface ParameterAudit {
  usage: Record<number, number>
  unused: number[]
  undeclared: ParameterUse[]
}

const quoted = /'(?:[^']|'')*'/g
const reference = new RegExp(`(?<![@\\p{L}\\p{Nd}_])@(${tokenGrammar})`, 'gu')

export function referencedNames(command: string | null | undefined): string[] {
  if (!command) return []

  const names = new Set<string>()

  for (const match of command.replace(quoted, "''").matchAll(reference)) names.add(match[1]!)

  return [...names]
}

export function auditParameters(
  definitions: ParameterDefinition[],
  tiles: TileDefinition[],
): ParameterAudit {
  const declared = new Map(
    definitions.map((definition) => [escapeToken(definition.name).toLowerCase(), definition.id]),
  )
  const usage: Record<number, number> = Object.fromEntries(definitions.map((d) => [d.id, 0]))
  const missing = new Map<string, ParameterUse>()

  for (const tile of tiles) {
    for (const name of referencedNames(tile.command)) {
      const id = declared.get(name.toLowerCase())

      if (id !== undefined) {
        usage[id] = (usage[id] ?? 0) + 1
        continue
      }

      const use = missing.get(name.toLowerCase()) ?? { name, tiles: [] }

      use.tiles.push(tile.id)
      missing.set(name.toLowerCase(), use)
    }
  }

  return {
    usage,
    unused: definitions.filter((definition) => (usage[definition.id] ?? 0) === 0).map((d) => d.id),
    undeclared: [...missing.values()],
  }
}

export function guessType(name: string): number {
  if (/^(is|has)([A-Z_]|$)|flag$/.test(name) || /^(is|has)_/i.test(name)) return parameterType.flag

  if (/(date|time)$/i.test(name) || /^(from|to|start|end|since|until)([A-Z_]|$)/.test(name))
    return parameterType.dateTime

  if (/(count|number|limit|days|hours|qty)$/i.test(name) || /^(top|limit)([A-Z_]|$)/.test(name))
    return parameterType.integer

  if (/(amount|rate|score|price|total|threshold|percent)/i.test(name)) return parameterType.decimal

  return parameterType.text
}
