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

import { h, render } from 'vue'
import { iconComponent } from './icons'

const drawn = new Map<string, Element>()

export function iconElement(name: unknown): Element | null {
  if (typeof name !== 'string') return null

  const found = drawn.get(name)

  if (found) return found.cloneNode(true) as Element

  const component = iconComponent(name)

  if (component === null) return null

  const host = document.createElement('span')

  render(h(component, { class: 'size-4 shrink-0', 'aria-hidden': 'true' }), host)

  const svg = host.firstElementChild?.cloneNode(true) as Element | undefined

  render(null, host)

  if (!svg) return null

  drawn.set(name, svg)

  return svg.cloneNode(true) as Element
}
