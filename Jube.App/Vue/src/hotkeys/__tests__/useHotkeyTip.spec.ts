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
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { ref } from 'vue'
import { createI18nInstance } from '../../i18n'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { clearHotkeys, registerHotkey } from '../registry'
import { useHotkeyTip } from '../useHotkeyTip'

let hosted: HostedSetup<unknown> | undefined

beforeEach(() => {
  clearHotkeys()
})

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
})

function tip(id: string, text: string | (() => string)) {
  hosted = runInApp(() => useHotkeyTip(id, text), [createI18nInstance()])

  return hosted.result as { value: string }
}

describe('useHotkeyTip', () => {
  it('is the plain text when no hotkey is registered under the id', () => {
    expect(tip('missing', 'Save').value).toBe('Save')
  })

  it('appends the key combination in brackets when the hotkey exists', () => {
    registerHotkey({
      id: 'x.save',
      spec: 'g s',
      labelKey: 'a',
      groupKey: 'b',
      handler: () => {},
    })

    expect(tip('x.save', 'Save').value).toMatch(/^Save \(.+ then .+\)$/)
  })

  it('leaves the text plain when the hotkey is disabled', () => {
    const enabled = ref(false)

    registerHotkey({
      id: 'x.off',
      spec: 'g s',
      labelKey: 'a',
      groupKey: 'b',
      handler: () => {},
      enabled: () => enabled.value,
    })

    expect(tip('x.off', 'Save').value).toBe('Save')
  })

  it('follows a text that is given as a getter', () => {
    const text = ref('One')

    expect(tip('missing', () => text.value).value).toBe('One')

    text.value = 'Two'

    expect(hosted!.result).toHaveProperty('value', 'Two')
  })
})
