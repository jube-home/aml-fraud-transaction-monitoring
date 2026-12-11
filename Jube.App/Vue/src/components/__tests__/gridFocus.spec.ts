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

import { afterEach, describe, expect, it } from 'vitest'
import { holdFocus } from '../gridFocus'

function grid(rows: string[]): HTMLElement {
  const element = document.createElement('div')

  element.innerHTML = rows
    .map(
      (name) =>
        `<div class="tabulator-row"><div class="tabulator-cell" tabulator-field="on"><input type="checkbox" aria-label="Override: ${name}"></div><div class="tabulator-cell" tabulator-field="note"><input></div></div>`,
    )
    .join('')

  return element
}

function mount(rows: string[]): HTMLElement {
  const root = document.createElement('div')

  root.append(grid(rows))
  document.body.append(root)

  return root
}

function rerender(root: HTMLElement, rows: string[]): void {
  root.replaceChildren(grid(rows))
}

afterEach(() => document.body.replaceChildren())

describe('holdFocus', () => {
  it('puts the focus back on the control with the same label after the rows are drawn again', () => {
    const root = mount(['Payments', 'Cards'])

    root.querySelector<HTMLInputElement>('[aria-label="Override: Cards"]')!.focus()

    const restore = holdFocus(root)

    rerender(root, ['Cards', 'Payments'])
    expect(document.activeElement).toBe(document.body)
    restore()
    expect(document.activeElement?.getAttribute('aria-label')).toBe('Override: Cards')
  })

  it('falls back to the same row and column for a control without a label', () => {
    const root = mount(['Payments', 'Cards'])

    root.querySelectorAll<HTMLInputElement>('[tabulator-field="note"] input')[1]!.focus()

    const restore = holdFocus(root)

    rerender(root, ['Payments', 'Cards'])
    restore()
    expect(document.activeElement).toBe(root.querySelectorAll('[tabulator-field="note"] input')[1])
  })

  it('leaves the focus alone when it was outside the grid or has moved on since', () => {
    const root = mount(['Payments'])
    const away = document.createElement('button')

    document.body.append(away)
    away.focus()
    holdFocus(root)()
    expect(document.activeElement).toBe(away)

    root.querySelector<HTMLInputElement>('input')!.focus()

    const restore = holdFocus(root)

    rerender(root, ['Payments'])
    away.focus()
    restore()
    expect(document.activeElement).toBe(away)
  })
})
