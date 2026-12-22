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

import { iconComponent, iconNameForNodeKey } from './icons'

export interface EdgeEndValues {
  fromKey?: unknown
  toKey?: unknown
  fromNodeKey?: unknown
  toNodeKey?: unknown
  toSameAsFrom?: unknown
  joinNodes?: unknown
  fromNodeIcon?: unknown
  toNodeIcon?: unknown
}

function text(value: unknown): string | null {
  return typeof value === 'string' && value !== '' ? value : null
}

export function fromNodeName(edge: EdgeEndValues): string | null {
  const joined = edge.joinNodes === false ? null : text(edge.fromNodeKey)

  return joined ?? text(edge.fromKey)
}

export function toNodeName(edge: EdgeEndValues): string | null {
  if (edge.toSameAsFrom === true) return fromNodeName(edge)

  const joined = edge.joinNodes === false ? null : text(edge.toNodeKey)

  return joined ?? text(edge.toKey)
}

export function endIconName(configured: unknown, node: string | null): string {
  const chosen = text(configured)

  return chosen !== null && iconComponent(chosen) !== null ? chosen : iconNameForNodeKey(node)
}

export function fromEndIconName(edge: EdgeEndValues): string {
  return endIconName(edge.fromNodeIcon, fromNodeName(edge))
}

export function toEndIconName(edge: EdgeEndValues): string {
  const shared = edge.toSameAsFrom === true && !text(edge.toNodeIcon)

  return endIconName(shared ? edge.fromNodeIcon : edge.toNodeIcon, toNodeName(edge))
}
