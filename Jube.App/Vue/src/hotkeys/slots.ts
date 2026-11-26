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

import { useJsonPreference } from '../preferences/useJsonPreference'

export const slotNumbers = [1, 2, 3, 4, 5, 6, 7, 8, 9] as const

export interface Slot {
  id: string
  title: string
}

export type Slots = Partial<Record<number, Slot>>

export function parseSlots(json: string | null | undefined): Slots {
  if (!json) return {}

  let parsed: unknown

  try {
    parsed = JSON.parse(json)
  } catch {
    return {}
  }

  const raw =
    typeof parsed === 'object' && parsed !== null ? (parsed as Record<string, unknown>).slots : null

  if (typeof raw !== 'object' || raw === null) return {}

  const slots: Slots = {}

  for (const number of slotNumbers) {
    const entry = (raw as Record<string, unknown>)[String(number)]

    if (typeof entry !== 'object' || entry === null) continue

    const { id, title } = entry as Record<string, unknown>

    if (typeof id === 'string' && id !== '' && typeof title === 'string')
      slots[number] = { id, title }
  }

  return slots
}

export function serialiseSlots(slots: Slots): string {
  const out: Record<string, Slot> = {}

  for (const number of slotNumbers) {
    const slot = slots[number]

    if (slot) out[String(number)] = slot
  }

  return JSON.stringify({ version: 1, slots: out })
}

export function slotOf(slots: Slots, id: string): number | null {
  return slotNumbers.find((number) => slots[number]?.id === id) ?? null
}

export function pinSlot(slots: Slots, number: number, slot: Slot): Slots {
  const next: Slots = {}

  for (const other of slotNumbers) {
    const current = slots[other]

    if (current && current.id !== slot.id) next[other] = current
  }

  next[number] = slot

  return next
}

export function unpinCommand(slots: Slots, id: string): Slots {
  const next: Slots = {}

  for (const number of slotNumbers) {
    const current = slots[number]

    if (current && current.id !== id) next[number] = current
  }

  return next
}

export function useSlots() {
  const preference = useJsonPreference<Slots>('hotkeySlots', parseSlots, serialiseSlots)

  return {
    slots: preference.value,
    loaded: preference.loaded,
    pin: (number: number, slot: Slot) =>
      preference.set(pinSlot(preference.value.value, number, slot)),
    unpin: (id: string) => preference.set(unpinCommand(preference.value.value, id)),
  }
}
