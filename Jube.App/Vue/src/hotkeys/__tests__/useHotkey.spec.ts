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
import { nextTick, ref } from 'vue'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import { activeCommands, clearCommands, type Command } from '../commands'
import { layerCount } from '../dispatcher'
import { activeHotkeys, clearHotkeys } from '../registry'
import { useCommands, useEscapeLayer, useHotkey } from '../useHotkey'

let hosted: HostedSetup<unknown> | undefined

beforeEach(() => {
  clearHotkeys()
  clearCommands()
})

afterEach(() => {
  hosted?.unmount()
  hosted = undefined
})

const command = (id: string): Command => ({
  id,
  title: id,
  group: 'Test',
  run: () => {},
})

describe('useHotkey', () => {
  it('registers the hotkey when the component mounts and removes it when it unmounts', () => {
    const handler = vi.fn()

    hosted = runInApp(() =>
      useHotkey({
        id: 'test.save',
        spec: 'mod+s',
        labelKey: 'hotkeys.then',
        groupKey: 'hotkeys.then',
        handler,
      }),
    )

    expect(activeHotkeys().map((hotkey) => hotkey.id)).toEqual(['test.save'])

    hosted.unmount()
    hosted = undefined

    expect(activeHotkeys()).toEqual([])
  })
})

describe('useEscapeLayer', () => {
  it('holds an escape layer while active and drops it on unmount', () => {
    hosted = runInApp(() => useEscapeLayer(() => {}))

    expect(layerCount()).toBe(1)

    hosted.unmount()
    hosted = undefined

    expect(layerCount()).toBe(0)
  })

  it('follows the active flag, pushing and releasing the layer as it changes', async () => {
    const active = ref(false)

    hosted = runInApp(() => useEscapeLayer(() => {}, active))

    expect(layerCount()).toBe(0)

    active.value = true
    await nextTick()
    expect(layerCount()).toBe(1)

    active.value = true
    await nextTick()
    expect(layerCount()).toBe(1)

    active.value = false
    await nextTick()
    expect(layerCount()).toBe(0)
  })
})

describe('useCommands', () => {
  it('registers the commands on mount and removes them on unmount', () => {
    hosted = runInApp(() => useCommands(() => [command('a'), command('b')]))

    expect(activeCommands().map((entry) => entry.id)).toEqual(['a', 'b'])

    hosted.unmount()
    hosted = undefined

    expect(activeCommands()).toEqual([])
  })

  it('swaps the registered commands when the source changes', async () => {
    const ids = ref(['a'])

    hosted = runInApp(() => useCommands(() => ids.value.map(command)))
    ids.value = ['b', 'c']
    await nextTick()

    expect(activeCommands().map((entry) => entry.id)).toEqual(['b', 'c'])
  })
})
