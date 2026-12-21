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
import { createI18nInstance } from '../../i18n'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { clearCommands, registerCommand } from '../commands'
import { clearHotkeys, registerHotkey, type HotkeyOptions } from '../registry'
import { useEverything } from '../useEverything'

let hosted:
  | HostedSetup<
      () => { id: string; title: string; group: string; hotkey?: string; run: () => void }[]
    >
  | undefined

beforeEach(() => {
  clearHotkeys()
  clearCommands()
})

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
})

const hotkey = (id: string, patch: Partial<HotkeyOptions> = {}): HotkeyOptions => ({
  id,
  spec: 'g x',
  labelKey: 'hotkeys.then',
  groupKey: 'hotkeys.then',
  handler: () => {},
  ...patch,
})

const command = (id: string) => ({
  id,
  title: id,
  group: 'Test',
  run: () => {},
})

function everything() {
  hosted = runInApp(() => useEverything(), [createI18nInstance()])

  return hosted.result()
}

describe('useEverything', () => {
  it('lists plain commands, then hotkeys as commands, then page commands last', () => {
    registerCommand(command('go.cases'))
    registerCommand(command('do.thing'))
    registerHotkey(hotkey('key.one'))

    expect(everything().map((entry) => entry.id)).toEqual([
      'do.thing',
      'hotkey:key.one',
      'go.cases',
    ])
  })

  it('leaves out the help and palette hotkeys, slot hotkeys and any marked out of the palette', () => {
    registerHotkey(hotkey('hotkeys.help'))
    registerHotkey(hotkey('palette.open'))
    registerHotkey(hotkey('slot.1'))
    registerHotkey(hotkey('hidden', { inPalette: false }))
    registerHotkey(hotkey('shown'))

    expect(everything().map((entry) => entry.id)).toEqual(['hotkey:shown'])
  })

  it('titles a hotkey command by its label, groups it, shows its spec and runs its handler', () => {
    const handler = vi.fn()

    registerHotkey(hotkey('key.one', { spec: 'g o', label: () => 'Open one', handler }))

    const [entry] = everything()

    expect(entry!.title).toBe('Open one')
    expect(entry!.group).toBe('then')
    expect(entry!.hotkey).toBe('g o')

    entry!.run()

    expect(handler).toHaveBeenCalledTimes(1)
  })
})
