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

import type { Me } from '../auth/me'
import { adminHubs } from './adminHubs'
import { visibleCards } from './menu'
import type { MenuNode } from './menuTree'

export interface NavigationTarget {
  routeName: string
  labelKey?: string
  label?: string
}

export function navigationTargets(items: MenuNode[], me: Me | undefined): NavigationTarget[] {
  const found = new Map<string, NavigationTarget>()

  function walk(node: MenuNode): void {
    if (node.routeName && !found.has(node.routeName)) {
      found.set(node.routeName, {
        routeName: node.routeName,
        labelKey: node.labelKey,
        label: node.label,
      })
    }

    if (node.hub) {
      const hub = adminHubs.find((candidate) => candidate.key === node.hub)

      for (const card of hub ? visibleCards(hub, me) : []) {
        if (!found.has(card.routeName))
          found.set(card.routeName, { routeName: card.routeName, labelKey: card.labelKey })
      }
    }

    node.children?.forEach(walk)
  }

  items.forEach(walk)

  return [...found.values()]
}
