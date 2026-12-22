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

const stops =
  'a[href], button:not([disabled]), input:not([disabled]):not([type=hidden]), select:not([disabled]), textarea:not([disabled]), summary, [tabindex]:not([tabindex="-1"])'

function shown(element: HTMLElement): boolean {
  return element.checkVisibility?.({ visibilityProperty: true }) ?? true
}

function oneStopPerRadioGroup(element: HTMLElement, index: number, all: HTMLElement[]): boolean {
  if (!(element instanceof HTMLInputElement) || element.type !== 'radio' || element.name === '')
    return true

  const group = all.filter(
    (other): other is HTMLInputElement =>
      other instanceof HTMLInputElement && other.type === 'radio' && other.name === element.name,
  )
  const stop = group.find((radio) => radio.checked) ?? group[0]

  return stop === element || all.indexOf(stop!) === index
}

export function tabStops(root: ParentNode): HTMLElement[] {
  return [...root.querySelectorAll<HTMLElement>(stops)]
    .filter((element) => element.tabIndex >= 0 && shown(element))
    .filter(oneStopPerRadioGroup)
}

export function wrapTab(event: KeyboardEvent, root: HTMLElement | null | undefined): boolean {
  if (!root || event.key !== 'Tab' || event.altKey || event.ctrlKey || event.metaKey) return false

  const all = tabStops(root)

  if (all.length === 0) return false

  const active = document.activeElement
  const outside = !(active instanceof Node) || !root.contains(active)
  const target = event.shiftKey
    ? outside || active === all[0]
      ? all.at(-1)
      : null
    : outside || active === all.at(-1)
      ? all[0]
      : null

  if (!target) return false

  event.preventDefault()
  target.focus()

  return true
}
