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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { handleKeydown, layerCount, pending, pushLayer } from '../dispatcher'
import { clearHotkeys, findHotkey, registerHotkey, type HotkeyOptions } from '../registry'

function register(
  spec: string,
  handler: () => void,
  extra: Partial<HotkeyOptions> = {},
): () => void {
  return registerHotkey({
    id: `test.${spec}.${Math.random()}`,
    spec,
    labelKey: 'hotkeys.help',
    groupKey: 'hotkeys.group.global',
    handler,
    ...extra,
  })
}

function press(
  key: string,
  init: KeyboardEventInit = {},
  target: HTMLElement = document.body,
): KeyboardEvent {
  const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...init })

  Object.defineProperty(event, 'target', { value: target })
  handleKeydown(event)

  return event
}

beforeEach(() => {
  clearHotkeys()
  vi.useFakeTimers()
})

afterEach(() => {
  vi.useRealTimers()
  document.querySelectorAll('dialog').forEach((dialog) => dialog.remove())
  pending.value = null
})

describe('a single key', () => {
  it('runs its handler and stops the browser acting on it', () => {
    const run = vi.fn()

    register('w', run)

    const event = press('w')

    expect(run).toHaveBeenCalledOnce()
    expect(event.defaultPrevented).toBe(true)
  })

  it('does nothing while typing in a field unless the key is marked for typing', () => {
    const plain = vi.fn()
    const typed = vi.fn()

    register('w', plain)
    register('mod+k', typed, { whileTyping: true })

    const field = document.createElement('input')

    press('w', {}, field)
    press('k', { ctrlKey: true, code: 'KeyK' }, field)

    expect(plain).not.toHaveBeenCalled()
    expect(typed).toHaveBeenCalledOnce()
  })

  it('does nothing behind an open dialog unless the key is marked for dialogs', () => {
    const plain = vi.fn()
    const modal = vi.fn()

    register('w', plain)
    register('x', modal, { whileModal: true })

    const dialog = document.createElement('dialog')

    dialog.setAttribute('open', '')
    document.body.append(dialog)

    press('w')
    press('x')

    expect(plain).not.toHaveBeenCalled()
    expect(modal).toHaveBeenCalledOnce()
  })

  it('is skipped while its enabled check says no', () => {
    const run = vi.fn()
    let on = false

    register('w', run, { enabled: () => on })
    press('w')
    on = true
    press('w')

    expect(run).toHaveBeenCalledOnce()
  })

  it('lets the last registration win and releases only its own', () => {
    const first = vi.fn()
    const second = vi.fn()
    const options = { labelKey: 'hotkeys.help', groupKey: 'hotkeys.group.global' }
    const releaseFirst = registerHotkey({ id: 'same', spec: 'w', handler: first, ...options })
    const releaseSecond = registerHotkey({ id: 'same', spec: 'w', handler: second, ...options })

    press('w')
    releaseFirst()

    expect(findHotkey('same')).toBeDefined()

    releaseSecond()

    expect(first).not.toHaveBeenCalled()
    expect(second).toHaveBeenCalledOnce()
    expect(findHotkey('same')).toBeUndefined()
  })
})

describe('a chord', () => {
  it('waits for the second key, shows what it can be, and runs the one that matches', () => {
    const back = vi.fn()
    const decide = vi.fn()

    register('g c', back)
    register('g d', decide)

    press('g')

    expect(pending.value?.options).toHaveLength(2)
    expect(back).not.toHaveBeenCalled()

    press('d')

    expect(decide).toHaveBeenCalledOnce()
    expect(back).not.toHaveBeenCalled()
    expect(pending.value).toBeNull()
  })

  it('gives up after a moment and when a key that is not a second step is pressed', () => {
    const back = vi.fn()

    register('g c', back)

    press('g')
    vi.advanceTimersByTime(2000)

    expect(pending.value).toBeNull()

    press('c')
    expect(back).not.toHaveBeenCalled()

    press('g')
    press('z')

    expect(pending.value).toBeNull()
    expect(back).not.toHaveBeenCalled()
  })

  it('is not started while typing', () => {
    register('g c', vi.fn())
    press('g', {}, document.createElement('textarea'))

    expect(pending.value).toBeNull()
  })
})

describe('escape layers', () => {
  it('closes only the top layer on each press and lets the page have it when there is none', () => {
    const lower = vi.fn()
    const upper = vi.fn()
    const releaseLower = pushLayer(lower)
    const releaseUpper = pushLayer(upper)

    expect(press('Escape').defaultPrevented).toBe(true)
    expect(upper).toHaveBeenCalledOnce()
    expect(lower).not.toHaveBeenCalled()

    releaseUpper()
    press('Escape')

    expect(lower).toHaveBeenCalledOnce()

    releaseLower()

    expect(layerCount()).toBe(0)
    expect(press('Escape').defaultPrevented).toBe(false)
  })

  it('works while typing in a field', () => {
    const close = vi.fn()
    const release = pushLayer(close)

    press('Escape', {}, document.createElement('input'))

    expect(close).toHaveBeenCalledOnce()

    release()
  })
})
