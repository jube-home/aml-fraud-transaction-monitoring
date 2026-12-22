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

import { describe, expect, it } from 'vitest'
import { parseSlots, pinSlot, serialiseSlots, slotOf, unpinCommand } from '../slots'
import { parseRecents, pushRecent, serialiseRecents } from '../recents'

describe('slots', () => {
  it('round trips and keeps only slots 1 to 9 with a command id and a title', () => {
    const slots = {
      1: { id: 'decide.note', title: 'Add a note' },
      9: { id: 'go.cases', title: 'Go to Cases' },
    }

    expect(parseSlots(serialiseSlots(slots))).toEqual(slots)
    expect(
      parseSlots(
        JSON.stringify({
          slots: {
            '0': { id: 'a', title: 'x' },
            '10': { id: 'b', title: 'x' },
            '2': { id: '', title: 'x' },
            '3': { id: 'c' },
            '4': 'junk',
            '5': { id: 'd', title: 'Fine' },
          },
        }),
      ),
    ).toEqual({ 5: { id: 'd', title: 'Fine' } })
  })

  it('reads nothing from empty, damaged or foreign data', () => {
    expect(parseSlots(null)).toEqual({})
    expect(parseSlots('')).toEqual({})
    expect(parseSlots('not json')).toEqual({})
    expect(parseSlots('[1,2]')).toEqual({})
    expect(parseSlots('{"slots":5}')).toEqual({})
  })

  it('puts a command in one slot at a time and replaces what was in the slot', () => {
    const start = { 1: { id: 'a', title: 'A' }, 2: { id: 'b', title: 'B' } }
    const moved = pinSlot(start, 3, { id: 'a', title: 'A' })

    expect(moved).toEqual({ 2: { id: 'b', title: 'B' }, 3: { id: 'a', title: 'A' } })
    expect(pinSlot(start, 2, { id: 'c', title: 'C' })).toEqual({
      1: { id: 'a', title: 'A' },
      2: { id: 'c', title: 'C' },
    })
  })

  it('finds the slot of a command and clears it', () => {
    const slots = { 4: { id: 'a', title: 'A' } }

    expect(slotOf(slots, 'a')).toBe(4)
    expect(slotOf(slots, 'z')).toBeNull()
    expect(unpinCommand(slots, 'a')).toEqual({})
    expect(unpinCommand(slots, 'z')).toEqual(slots)
  })
})

describe('recents', () => {
  it('keeps the latest first without repeats and only a few', () => {
    let ids: string[] = []

    for (let i = 0; i < 12; i++) ids = pushRecent(ids, `c${i}`)

    ids = pushRecent(ids, 'c5')

    expect(ids[0]).toBe('c5')
    expect(ids).toHaveLength(8)
    expect(new Set(ids).size).toBe(8)
    expect(parseRecents(serialiseRecents(ids))).toEqual(ids)
  })

  it('reads nothing from damaged data', () => {
    expect(parseRecents('nope')).toEqual([])
    expect(parseRecents('{"ids":"x"}')).toEqual([])
    expect(parseRecents('{"ids":["a",5,"b"]}')).toEqual(['a', 'b'])
  })
})
