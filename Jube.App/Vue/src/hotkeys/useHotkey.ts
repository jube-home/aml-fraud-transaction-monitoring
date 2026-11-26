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

import { onBeforeUnmount, onMounted, toValue, watch, type MaybeRefOrGetter } from 'vue'
import { registerCommand, type Command } from './commands'
import { pushLayer } from './dispatcher'
import { registerHotkey, type HotkeyOptions } from './registry'

export function useHotkey(options: HotkeyOptions): void {
  let release: (() => void) | undefined

  onMounted(() => {
    release = registerHotkey(options)
  })

  onBeforeUnmount(() => release?.())
}

export function useEscapeLayer(close: () => void, active: MaybeRefOrGetter<boolean> = true): void {
  let release: (() => void) | undefined

  function sync(): void {
    const wanted = toValue(active)

    if (wanted && release === undefined) {
      release = pushLayer(close)
    } else if (!wanted && release !== undefined) {
      release()
      release = undefined
    }
  }

  onMounted(sync)
  onBeforeUnmount(() => release?.())
  watch(() => toValue(active), sync)
}

export function useCommands(source: () => Command[]): void {
  let releases: (() => void)[] = []
  let mounted = false

  function sync(): void {
    releases.forEach((release) => release())
    releases = mounted ? source().map(registerCommand) : []
  }

  onMounted(() => {
    mounted = true
    sync()
  })

  onBeforeUnmount(() => {
    mounted = false
    sync()
  })

  watch(source, sync)
}
