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

import { ref } from 'vue'
import { activeHotkeys, type Hotkey } from './registry'
import { isTyping, matches } from './keys'

export interface Pending {
  prefix: string[]
  options: Hotkey[]
}

export const pending = ref<Pending | null>(null)
export const helpRequests = ref(0)

export function openHotkeyHelp(): void {
  helpRequests.value++
}

const chordWindowMilliseconds = 1500
const layers: { id: number; close: () => void }[] = []
let layerSequence = 0
let timer: ReturnType<typeof setTimeout> | undefined

export function pushLayer(close: () => void): () => void {
  const layer = { id: layerSequence++, close }

  layers.push(layer)

  return () => {
    const at = layers.indexOf(layer)

    if (at >= 0) layers.splice(at, 1)
  }
}

export function layerCount(): number {
  return layers.length
}

function clearPending(): void {
  clearTimeout(timer)
  pending.value = null
}

function modalOpen(): boolean {
  return typeof document !== 'undefined' && document.querySelector('dialog[open]') !== null
}

function run(hotkey: Hotkey): void {
  hotkey.handler()
}

export function handleKeydown(event: KeyboardEvent): void {
  if (event.defaultPrevented || event.isComposing) return

  if (event.key === 'Escape') {
    const top = layers.at(-1)

    clearPending()

    if (top !== undefined) {
      event.preventDefault()
      top.close()
    }

    return
  }

  const typing = isTyping(event.target)
  const modal = modalOpen()
  const usable = (hotkey: Hotkey): boolean =>
    (!typing || hotkey.whileTyping === true) && (!modal || hotkey.whileModal === true)

  if (pending.value !== null) {
    const waiting = pending.value

    clearPending()

    const second = waiting.options.find(
      (hotkey) => usable(hotkey) && matches(hotkey.steps[1]!, event),
    )

    if (second !== undefined) {
      event.preventDefault()
      run(second)

      return
    }
  }

  const candidates: Hotkey[] = []

  for (const hotkey of activeHotkeys()) {
    if (!usable(hotkey) || !matches(hotkey.steps[0]!, event)) continue

    if (hotkey.steps.length === 1) {
      event.preventDefault()
      run(hotkey)

      return
    }

    candidates.push(hotkey)
  }

  if (candidates.length > 0) {
    event.preventDefault()
    pending.value = { prefix: [event.key], options: candidates }
    timer = setTimeout(clearPending, chordWindowMilliseconds)
  }
}

export function installHotkeys(): () => void {
  window.addEventListener('keydown', handleKeydown)

  return () => {
    window.removeEventListener('keydown', handleKeydown)
    clearPending()
  }
}
