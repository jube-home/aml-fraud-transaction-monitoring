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

import { describe, expect, it } from 'vitest'
import { describe as describeSpec, display, isTyping, matches, parseSpec } from '../keys'

function press(init: KeyboardEventInit): KeyboardEvent {
  return new KeyboardEvent('keydown', init)
}

describe('parseSpec', () => {
  it('reads one step, a chord and modifiers, with friendly names for keys', () => {
    expect(parseSpec('w')).toEqual([
      { key: 'w', mod: false, ctrl: false, alt: false, shift: false },
    ])
    expect(parseSpec('g c').map((step) => step.key)).toEqual(['g', 'c'])
    expect(parseSpec('mod+shift+1')[0]).toMatchObject({ key: '1', mod: true, shift: true })
    expect(parseSpec('Esc')[0]!.key).toBe('escape')
  })
})

describe('matches', () => {
  it('matches a plain letter whatever the capitals and does not match with a modifier held', () => {
    const [w] = parseSpec('w')

    expect(matches(w!, press({ key: 'w' }), false)).toBe(true)
    expect(matches(w!, press({ key: 'W', shiftKey: true }), false)).toBe(true)
    expect(matches(w!, press({ key: 'w', ctrlKey: true }), false)).toBe(false)
    expect(matches(w!, press({ key: 'w', altKey: true }), false)).toBe(false)
    expect(matches(w!, press({ key: 'x' }), false)).toBe(false)
  })

  it('matches a punctuation key that needs shift without asking for it', () => {
    expect(matches(parseSpec('?')[0]!, press({ key: '?', shiftKey: true }), false)).toBe(true)
    expect(matches(parseSpec('[')[0]!, press({ key: '[' }), false)).toBe(true)
  })

  it('treats mod as control off a Mac and as command on a Mac', () => {
    const [palette] = parseSpec('mod+k')

    expect(matches(palette!, press({ key: 'k', ctrlKey: true }), false)).toBe(true)
    expect(matches(palette!, press({ key: 'k', metaKey: true }), false)).toBe(false)
    expect(matches(palette!, press({ key: 'k', metaKey: true }), true)).toBe(true)
    expect(matches(palette!, press({ key: 'k', ctrlKey: true }), true)).toBe(false)
  })

  it('matches control shift digit by the physical key, whatever symbol shift makes', () => {
    const [slot] = parseSpec('ctrl+shift+1')

    expect(
      matches(slot!, press({ key: '!', code: 'Digit1', ctrlKey: true, shiftKey: true }), false),
    ).toBe(true)
    expect(matches(slot!, press({ key: '1', code: 'Digit1', ctrlKey: true }), false)).toBe(false)
    expect(
      matches(slot!, press({ key: '@', code: 'Digit2', ctrlKey: true, shiftKey: true }), false),
    ).toBe(false)
  })
})

describe('isTyping', () => {
  it('is true for fields and editable content and false for buttons and the page', () => {
    expect(isTyping(document.createElement('input'))).toBe(true)
    expect(isTyping(document.createElement('textarea'))).toBe(true)
    expect(isTyping(document.createElement('select'))).toBe(true)
    expect(isTyping(document.createElement('button'))).toBe(false)
    expect(isTyping(null)).toBe(false)

    const editable = document.createElement('div')

    Object.defineProperty(editable, 'isContentEditable', { value: true })
    expect(isTyping(editable)).toBe(true)
  })
})

describe('display', () => {
  it('shows each step as key caps and joins a chord with the word then', () => {
    expect(display('g c', false)).toEqual([['G'], ['C']])
    expect(display('mod+shift+1', false)).toEqual([['Ctrl', 'Shift', '1']])
    expect(display('mod+k', true)).toEqual([['⌘', 'K']])
    expect(describeSpec('g c', 'then', false)).toBe('G then C')
    expect(describeSpec('ctrl+shift+1', 'then', false)).toBe('Ctrl+Shift+1')
    expect(display('esc', false)).toEqual([['Esc']])
  })
})
