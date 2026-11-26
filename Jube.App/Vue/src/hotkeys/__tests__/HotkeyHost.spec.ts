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
import PaneToggles from '../../components/PaneToggles.vue'
import HotkeyHint from '../HotkeyHint.vue'
import HotkeyHost from '../HotkeyHost.vue'
import { clearHotkeys, registerHotkey } from '../registry'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  clearHotkeys()
  api = stubApi([['GET', /^\/api\/UserPreference\//, () => ({ status: 204 })]])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  clearHotkeys()
  api?.restore()
  api = undefined
})

function press(key: string, init: KeyboardEventInit = {}): void {
  window.dispatchEvent(
    new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...init }),
  )
}

const base = { groupKey: 'hotkeys.group.cases' }

describe('HotkeyHost', () => {
  it('opens the shortcut sheet on a question mark and lists what is registered, grouped', async () => {
    registerHotkey({
      id: 'cases.skim',
      spec: 'w',
      labelKey: 'hotkeys.title',
      handler: vi.fn(),
      ...base,
    })
    harness = await mountWith(HotkeyHost, {})

    expect(harness.byTestId('hotkey-help')?.hasAttribute('open')).toBe(false)

    press('?', { shiftKey: true })
    await harness.settle()

    expect(harness.byTestId('hotkey-help')?.hasAttribute('open')).toBe(true)
    expect(harness.byTestId('hotkey-row-cases.skim')?.textContent).toContain('W')
    expect(harness.byTestId('hotkey-group-hotkeys.group.cases')).not.toBeNull()
    expect(harness.byTestId('hotkey-row-hotkeys.help')).not.toBeNull()
  })

  it('narrows the sheet as you type in its filter', async () => {
    registerHotkey({ id: 'a', spec: 'w', labelKey: 'hotkeys.title', handler: vi.fn(), ...base })
    registerHotkey({ id: 'b', spec: 'x', labelKey: 'hotkeys.close', handler: vi.fn(), ...base })
    harness = await mountWith(HotkeyHost, {})
    press('?', { shiftKey: true })
    await harness.settle()

    const filter = harness.byTestId('hotkey-help-filter') as HTMLInputElement

    filter.value = 'Keyboard'
    filter.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()

    expect(harness.byTestId('hotkey-row-a')).not.toBeNull()
    expect(harness.byTestId('hotkey-row-b')).toBeNull()
  })

  it('shows what can follow the first key of a chord', async () => {
    registerHotkey({
      id: 'back',
      spec: 'g c',
      labelKey: 'hotkeys.close',
      handler: vi.fn(),
      ...base,
    })
    harness = await mountWith(HotkeyHost, {})

    press('g')
    await harness.settle()

    expect(harness.byTestId('hotkey-chord')?.textContent).toContain('Close')
  })

  it('stops listening when it is removed', async () => {
    const run = vi.fn()

    registerHotkey({ id: 'w', spec: 'w', labelKey: 'hotkeys.title', handler: run, ...base })
    harness = await mountWith(HotkeyHost, {})
    harness.unmount()
    harness = undefined

    press('w')

    expect(run).not.toHaveBeenCalled()
  })
})

describe('HotkeyHint', () => {
  it('draws the key caps of a registered shortcut and nothing for an unknown one', async () => {
    registerHotkey({
      id: 'back',
      spec: 'g c',
      labelKey: 'hotkeys.close',
      handler: vi.fn(),
      ...base,
    })
    harness = await mountWith(HotkeyHint, { id: 'back' })

    expect(harness.byTestId('hotkey-hint')?.querySelectorAll('kbd')).toHaveLength(2)
    expect(harness.byTestId('hotkey-hint')?.textContent).toContain('then')
    harness.unmount()

    harness = await mountWith(HotkeyHint, { id: 'missing' })

    expect(harness.byTestId('hotkey-hint')).toBeNull()
  })
})

describe('a shortcut with its own label', () => {
  it('shows the label the page computes, so a section can be named after its title', async () => {
    registerHotkey({
      id: 'case.section.1',
      spec: 'g 1',
      labelKey: 'hotkeys.case.section',
      label: () => 'Go to Dashboard',
      handler: vi.fn(),
      ...base,
    })
    harness = await mountWith(HotkeyHost, {})
    press('?', { shiftKey: true })
    await harness.settle()

    expect(harness.byTestId('hotkey-row-case.section.1')?.textContent).toContain('Go to Dashboard')
    expect(harness.byTestId('hotkey-row-case.section.1')?.textContent).toContain('then')
  })

  it('is left out of the sheet while its enabled check says no', async () => {
    registerHotkey({
      id: 'case.section.9',
      spec: 'g 9',
      labelKey: 'hotkeys.title',
      handler: vi.fn(),
      enabled: () => false,
      ...base,
    })
    harness = await mountWith(HotkeyHost, {})
    press('?', { shiftKey: true })
    await harness.settle()

    expect(harness.byTestId('hotkey-row-case.section.9')).toBeNull()
  })
})

describe('PaneToggles', () => {
  it('shows the key cap of a pane toggle that has a shortcut and nothing when there is none', async () => {
    registerHotkey({
      id: 'case.toggleLeft',
      spec: '[',
      labelKey: 'hotkeys.title',
      handler: vi.fn(),
      ...base,
    })
    harness = await mountWith(PaneToggles, {
      left: true,
      leftName: 'Sections',
      leftHotkey: 'case.toggleLeft',
    })

    expect(harness.byTestId('pane-toggle-left')?.querySelector('kbd')?.textContent).toBe('[')
    harness.unmount()

    harness = await mountWith(PaneToggles, { left: true, leftName: 'Sections' })

    expect(harness.byTestId('pane-toggle-left')?.querySelector('kbd')).toBeNull()
  })
})
