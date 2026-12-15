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
import { tabStops, wrapTab } from '../focusWrap'

function root(html: string): HTMLElement {
  const element = document.createElement('div')

  element.innerHTML = html
  document.body.append(element)

  return element
}

function tab(shiftKey = false): KeyboardEvent {
  return new KeyboardEvent('keydown', { key: 'Tab', shiftKey, cancelable: true })
}

afterEach(() => document.body.replaceChildren())

describe('focusWrap', () => {
  it('lists the controls that Tab stops on, one per radio group and none disabled', () => {
    const box = root(
      '<button id="a">A</button><button disabled>B</button><input type="radio" name="r" value="1"><input type="radio" name="r" value="2" checked><span tabindex="-1">x</span><textarea id="t"></textarea>',
    )

    expect(
      tabStops(box).map((element) => element.id || (element as HTMLInputElement).value),
    ).toEqual(['a', '2', 't'])
  })

  it('wraps Tab from the last stop to the first and Shift and Tab from the first to the last', () => {
    const box = root('<button id="first">1</button><input id="middle"><button id="last">2</button>')
    const forward = tab()

    document.getElementById('last')!.focus()
    expect(wrapTab(forward, box)).toBe(true)
    expect(forward.defaultPrevented).toBe(true)
    expect(document.activeElement?.id).toBe('first')

    expect(wrapTab(tab(true), box)).toBe(true)
    expect(document.activeElement?.id).toBe('last')
  })

  it('leaves Tab to the browser between the ends, and ignores other keys and a modified Tab', () => {
    const box = root('<button id="first">1</button><input id="middle"><button id="last">2</button>')
    const event = tab()

    document.getElementById('middle')!.focus()
    expect(wrapTab(event, box)).toBe(false)
    expect(event.defaultPrevented).toBe(false)
    expect(wrapTab(new KeyboardEvent('keydown', { key: 'Enter' }), box)).toBe(false)
    expect(wrapTab(new KeyboardEvent('keydown', { key: 'Tab', ctrlKey: true }), box)).toBe(false)
  })

  it('brings the focus back inside when it has left the root', () => {
    const box = root('<button id="first">1</button><button id="last">2</button>')
    const outside = root('<button id="away">x</button>')

    outside.querySelector('button')!.focus()
    expect(wrapTab(tab(), box)).toBe(true)
    expect(document.activeElement?.id).toBe('first')
  })
})
