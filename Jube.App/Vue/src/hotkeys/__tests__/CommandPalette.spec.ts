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
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import { clearCommands, openPalette, registerCommand } from '../commands'
import { useToastStore } from '../../stores/toasts'
import PaletteHarness from './PaletteHarness.vue'
import { clearHotkeys, registerHotkey } from '../registry'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined
let stored: string | null = null
let puts: { key: string; json: string }[] = []

beforeEach(() => {
  installDialogStubs()
  clearHotkeys()
  clearCommands()
  localStorage.clear()
  stored = null
  puts = []
  api = stubApi([
    [
      'GET',
      /^\/api\/UserPreference\/hotkeySlots$/,
      () =>
        stored === null
          ? { status: 204 }
          : { status: 200, body: { key: 'hotkeySlots', json: stored } },
    ],
    ['GET', /^\/api\/UserPreference\/paletteRecents$/, () => ({ status: 204 })],
    [
      'PUT',
      /^\/api\/UserPreference\/(hotkeySlots|paletteRecents)$/,
      (call) => {
        const body = call.body as { json: string }
        const key = call.path.split('/').pop() as string

        puts.push({ key, json: body.json })
        if (key === 'hotkeySlots') stored = body.json

        return { status: 200, body: { key, json: body.json } }
      },
    ],
  ])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  clearHotkeys()
  clearCommands()
  api?.restore()
  api = undefined
})

function press(key: string, init: KeyboardEventInit = {}): void {
  window.dispatchEvent(
    new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...init }),
  )
}

async function typeInto(text: string): Promise<void> {
  const input = harness!.byTestId('palette-input') as HTMLInputElement

  input.value = text
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

function key(target: string, name: string): void {
  harness!
    .byTestId(target)!
    .dispatchEvent(new KeyboardEvent('keydown', { key: name, bubbles: true, cancelable: true }))
}

const options = (): string[] =>
  [...harness!.root.querySelectorAll('[role="option"]')].map((option) =>
    option.textContent!.replace(/\s+/g, ' ').trim(),
  )

describe('the command palette', () => {
  it('opens on control K even while typing in a field', async () => {
    registerCommand({ id: 'a', title: 'Add a note', group: 'Decide', run: vi.fn() })
    harness = await mountWith(PaletteHarness, {})

    const field = document.createElement('input')

    document.body.append(field)
    field.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: 'k',
        code: 'KeyK',
        ctrlKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )
    await harness.settle()
    field.remove()

    expect(harness.byTestId('palette')?.getAttribute('data-open')).toBe('true')
  })

  it('lists the commands and every page shortcut, but not the two that open the help or the palette', async () => {
    registerCommand({ id: 'decide.note', title: 'Add a note', group: 'Decide', run: vi.fn() })
    registerHotkey({
      id: 'case.next',
      spec: 'w',
      labelKey: 'hotkeys.title',
      handler: vi.fn(),
      groupKey: 'hotkeys.group.case',
    })
    harness = await mountWith(PaletteHarness, {})
    openPalette()
    await harness.settle()

    const shown = options().join(' | ')

    expect(shown).toContain('Add a note')
    expect(shown).toContain('Keyboard shortcuts')
    expect(shown).not.toContain('Show the keyboard shortcuts')
    expect(shown).not.toContain('Open the command palette')
  })

  it('narrows as you type, moves with the arrows and runs the highlighted one on Enter after closing', async () => {
    const note = vi.fn()
    const form = vi.fn()

    registerCommand({ id: 'decide.note', title: 'Add a note', group: 'Decide', run: note })
    registerCommand({
      id: 'decide.form',
      title: 'Open the form Alert intake',
      group: 'Decide',
      run: form,
    })
    harness = await mountWith(PaletteHarness, {})
    openPalette()
    await harness.settle()
    await typeInto('alert')

    expect(options()).toHaveLength(1)

    await typeInto('')
    key('palette-input', 'ArrowDown')
    await harness.settle()
    key('palette-input', 'Enter')
    await harness.settle()
    await new Promise((resolve) => setTimeout(resolve, 20))

    expect(form).toHaveBeenCalledOnce()
    expect(note).not.toHaveBeenCalled()
    expect(harness.byTestId('palette')?.getAttribute('data-open')).toBe('false')
  })

  it('puts what was run before at the top when the box is empty', async () => {
    registerCommand({ id: 'a', title: 'Add a note', group: 'Decide', run: vi.fn() })
    registerCommand({ id: 'b', title: 'Zebra', group: 'Decide', run: vi.fn() })
    localStorage.setItem('jube.palette.recent', JSON.stringify(['b']))
    harness = await mountWith(PaletteHarness, {})
    openPalette()
    await harness.settle()

    expect(options()[0]).toContain('Zebra')
  })

  it('says when nothing matches and runs nothing on Enter', async () => {
    const run = vi.fn()

    registerCommand({ id: 'a', title: 'Add a note', group: 'Decide', run })
    harness = await mountWith(PaletteHarness, {})
    openPalette()
    await harness.settle()
    await typeInto('qqqq')
    key('palette-input', 'Enter')
    await harness.settle()
    await new Promise((resolve) => setTimeout(resolve, 20))

    expect(harness.byTestId('palette-list')?.textContent).toContain('Nothing matches')
    expect(run).not.toHaveBeenCalled()
  })

  it('leaves out a command whose enabled check says no', async () => {
    registerCommand({
      id: 'a',
      title: 'Add a note',
      group: 'Decide',
      run: vi.fn(),
      enabled: () => false,
    })
    harness = await mountWith(PaletteHarness, {})
    openPalette()
    await harness.settle()

    expect(options().join(' ')).not.toContain('Add a note')
  })
})

describe('quick slots', () => {
  it('pins the highlighted command to a slot with control shift and a digit and saves it to the account', async () => {
    registerCommand({ id: 'decide.note', title: 'Add a note', group: 'Decide', run: vi.fn() })
    harness = await mountWith(PaletteHarness, {})
    openPalette()
    await harness.settle()
    harness.byTestId('palette-input')!.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: '!',
        code: 'Digit3',
        ctrlKey: true,
        shiftKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )
    await harness.settle()

    expect(JSON.parse(puts.at(-1)!.json)).toEqual({
      version: 1,
      slots: { '3': { id: 'decide.note', title: 'Add a note' } },
    })
    expect(harness.byTestId('palette-option-decide.note')?.textContent).toContain('3')
  })

  it('runs the pinned command with the same chord outside the palette, even while typing', async () => {
    const run = vi.fn()

    stored = JSON.stringify({
      version: 1,
      slots: { '2': { id: 'decide.macro.1', title: 'Run the macro X' } },
    })
    registerCommand({ id: 'decide.macro.1', title: 'Run the macro X', group: 'Decide', run })
    harness = await mountWith(PaletteHarness, {})

    const field = document.createElement('input')

    document.body.append(field)
    field.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: '@',
        code: 'Digit2',
        ctrlKey: true,
        shiftKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )
    field.remove()

    expect(run).toHaveBeenCalledOnce()
  })

  it('does not take the chord for a slot that holds nothing', async () => {
    harness = await mountWith(PaletteHarness, {})

    const event = new KeyboardEvent('keydown', {
      key: '!',
      code: 'Digit1',
      ctrlKey: true,
      shiftKey: true,
      bubbles: true,
      cancelable: true,
    })

    window.dispatchEvent(event)

    expect(event.defaultPrevented).toBe(false)
  })

  it('says so when the pinned command is not available on this page', async () => {
    stored = JSON.stringify({
      version: 1,
      slots: { '4': { id: 'decide.gone', title: 'Add a note' } },
    })
    harness = await mountWith(PaletteHarness, {})

    window.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: '$',
        code: 'Digit4',
        ctrlKey: true,
        shiftKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )
    await harness.settle()

    expect(
      useToastStore(harness.pinia)
        .items.map((toast) => toast.text)
        .join(' '),
    ).toContain('is not available here')
  })

  it('clears a pin with control shift zero', async () => {
    stored = JSON.stringify({
      version: 1,
      slots: { '1': { id: 'decide.note', title: 'Add a note' } },
    })
    registerCommand({ id: 'decide.note', title: 'Add a note', group: 'Decide', run: vi.fn() })
    harness = await mountWith(PaletteHarness, {})
    openPalette()
    await harness.settle()
    harness.byTestId('palette-input')!.dispatchEvent(
      new KeyboardEvent('keydown', {
        key: ')',
        code: 'Digit0',
        ctrlKey: true,
        shiftKey: true,
        bubbles: true,
        cancelable: true,
      }),
    )
    await harness.settle()

    expect(JSON.parse(puts.at(-1)!.json).slots).toEqual({})
  })

  it('lists the pinned commands in the shortcut sheet under their own heading', async () => {
    stored = JSON.stringify({
      version: 1,
      slots: { '1': { id: 'decide.note', title: 'Add a note' } },
    })
    harness = await mountWith(PaletteHarness, {})
    window.dispatchEvent(
      new KeyboardEvent('keydown', { key: '?', shiftKey: true, bubbles: true, cancelable: true }),
    )
    await harness.settle()

    expect(harness.byTestId('hotkey-row-slot.1')?.textContent).toContain('Run Add a note')
    expect(harness.byTestId('hotkey-group-hotkeys.group.slots')).not.toBeNull()
  })
})
