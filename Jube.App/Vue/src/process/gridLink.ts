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

export interface GridLink {
  text: string
  href: string
  className: string
  testId?: string
  open: () => void
}

export function gridLink(link: GridLink): HTMLAnchorElement {
  const anchor = document.createElement('a')

  anchor.className = link.className
  anchor.textContent = link.text
  anchor.setAttribute('href', link.href)

  if (link.testId) anchor.dataset.testid = link.testId

  anchor.addEventListener('click', (event) => {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return

    event.preventDefault()
    link.open()
  })

  return anchor
}

export function gridText(text: string, title?: string): HTMLSpanElement {
  const span = document.createElement('span')

  span.textContent = text

  if (title !== undefined) span.title = title

  return span
}
