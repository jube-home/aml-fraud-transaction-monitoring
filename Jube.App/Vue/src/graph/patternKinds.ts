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

import type { Component } from 'vue'
import {
  ArrowRightLeft,
  Boxes,
  CalendarClock,
  CircleDot,
  Coins,
  HandCoins,
  Merge,
  Repeat,
  Shuffle,
  Split,
  Workflow,
} from 'lucide-vue-next'

export interface GraphPatternKindEntry {
  id: number
  icon: Component
  nameKey: string
  meaningKey: string
}

const icons: Record<number, Component> = {
  1: Split,
  2: Merge,
  3: Workflow,
  4: Shuffle,
  5: Repeat,
  6: ArrowRightLeft,
  7: Coins,
  8: HandCoins,
  9: CalendarClock,
  10: Boxes,
}

export const patternKindIds: readonly number[] = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]

export const unknownPatternIcon: Component = CircleDot

export function patternKind(kindId: number): GraphPatternKindEntry | null {
  const icon = icons[kindId]

  if (!icon) return null

  return {
    id: kindId,
    icon,
    nameKey: `graph.pattern.kind.${kindId}.name`,
    meaningKey: `graph.pattern.kind.${kindId}.meaning`,
  }
}

export const patternKinds: readonly GraphPatternKindEntry[] = patternKindIds.map((id) =>
  patternKind(id)!,
)
