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

function sameLabel(root: HTMLElement, tag: string, label: string): HTMLElement | undefined {
  return [...root.querySelectorAll<HTMLElement>(`${tag}[aria-label]`)].find(
    (element) => element.getAttribute('aria-label') === label,
  )
}

function samePlace(
  root: HTMLElement,
  tag: string,
  position: number,
  field: string,
): HTMLElement | undefined {
  const row = root.querySelectorAll<HTMLElement>('.tabulator-row')[position]

  return (
    row?.querySelector<HTMLElement>(
      `.tabulator-cell[tabulator-field="${CSS.escape(field)}"] ${tag}`,
    ) ?? undefined
  )
}

export function holdFocus(root: HTMLElement | null | undefined): () => void {
  const active = document.activeElement

  if (!root || !(active instanceof HTMLElement) || active === root || !root.contains(active))
    return () => {
    }

  const tag = active.localName
  const label = active.getAttribute('aria-label')
  const row = active.closest<HTMLElement>('.tabulator-row')
  const field = active.closest<HTMLElement>('.tabulator-cell')?.getAttribute('tabulator-field')
  const position = row ? [...root.querySelectorAll('.tabulator-row')].indexOf(row) : -1

  return () => {
    const now = document.activeElement

    if (now !== null && now !== document.body) return

    const target =
      (label ? sameLabel(root, tag, label) : undefined) ??
      (field && position >= 0 ? samePlace(root, tag, position, field) : undefined)

    target?.focus({preventScroll: true})
  }
}
