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

import {
  endIconName,
  fromEndIconName,
  fromNodeName,
  toEndIconName,
  toNodeName,
} from '../graph/edgeEnds'
import { iconElement } from '../graph/iconElement'
import type { RecordValues } from './types'

export interface ListShape {
  groupBy: string
  emptyGroupKey: string
  draw: Record<string, (row: RecordValues) => Element>
}

function iconCell(icon: string | null, label: unknown): Element {
  const cell = document.createElement('span')
  const text = document.createElement('span')
  const drawn = icon === null ? null : iconElement(icon)

  cell.className = 'flex items-center gap-2'
  text.textContent = typeof label === 'string' ? label : ''

  if (drawn) cell.append(drawn)

  cell.append(text)

  return cell
}

const shapes: Record<string, ListShape> = {
  GraphRegistryEdge: {
    groupBy: 'entityAnalysisModelName',
    emptyGroupKey: 'adminGraphs.anyModel',
    draw: {
      name: (row) =>
        iconCell(
          typeof row.iconName === 'string' && row.iconName !== ''
            ? endIconName(row.iconName, null)
            : null,
          row.name,
        ),
      fromKey: (row) => iconCell(fromEndIconName(row), fromNodeName(row)),
      toKey: (row) => iconCell(toEndIconName(row), toNodeName(row)),
    },
  },
}

export function areaListShapes(area: string): ListShape | undefined {
  return shapes[area]
}
