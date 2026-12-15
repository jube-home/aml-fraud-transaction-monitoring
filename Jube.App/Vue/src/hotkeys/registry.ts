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

import { computed, shallowReactive } from 'vue'
import { parseSpec, type Step } from './keys'

export interface HotkeyOptions {
  id: string
  spec: string
  labelKey: string
  label?: () => string
  groupKey: string
  handler: () => void
  enabled?: () => boolean
  whileTyping?: boolean
  whileModal?: boolean
  inPalette?: boolean
}

export interface Hotkey extends HotkeyOptions {
  steps: Step[]
  order: number
}

const entries = shallowReactive(new Map<string, Hotkey>())
let sequence = 0

export function registerHotkey(options: HotkeyOptions): () => void {
  const hotkey: Hotkey = { ...options, steps: parseSpec(options.spec), order: sequence++ }

  entries.set(options.id, hotkey)

  return () => {
    if (entries.get(options.id) === hotkey) entries.delete(options.id)
  }
}

export function activeHotkeys(): Hotkey[] {
  return [...entries.values()].filter((hotkey) => hotkey.enabled?.() !== false)
}

export const hotkeys = computed(() => activeHotkeys())

export function findHotkey(id: string): Hotkey | undefined {
  const found = entries.get(id)

  return found !== undefined && found.enabled?.() !== false ? found : undefined
}

export function labelOf(hotkey: Hotkey, translate: (key: string) => string): string {
  return hotkey.label?.() ?? translate(hotkey.labelKey)
}

export function clearHotkeys(): void {
  entries.clear()
}
