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
import { copyOfTile, nextPriority, starterTile, uniqueName } from '../newTile'
import type { TileDefinition } from '../types'

const tile = (id: number, name: string, priority = id): TileDefinition => ({
  id,
  name,
  columnSpan: 1,
  rowSpan: 1,
  priority,
})

describe('uniqueName', () => {
  it('keeps a name that is free, whatever its case', () => {
    expect(uniqueName('New tile', [tile(1, 'Totals')])).toBe('New tile')
  })

  it('counts upwards past every name already taken, without regard to case', () => {
    expect(uniqueName('New tile', [tile(1, 'new tile'), tile(2, 'New tile 2')])).toBe('New tile 3')
  })
})

describe('starterTile', () => {
  it('is a valid one-row grid query with the message quoted safely', () => {
    const body = starterTile(5, 'New tile', "It's new", 30)

    expect(body).toMatchObject({
      id: 0,
      visualisationRegistryId: 5,
      name: 'New tile',
      active: true,
      includeGrid: true,
      displayKindId: 0,
      priority: 30,
      columnStart: 0,
      rowStart: 0,
    })
    expect(body.command).toBe("SELECT 'It''s new' AS \"Message\"")
  })
})

describe('copyOfTile', () => {
  it('keeps the query, chart and mapping and drops everything the server owns', () => {
    const copy = copyOfTile(
      {
        id: 7,
        guid: 'g',
        version: 4,
        createdUser: 'a',
        locked: true,
        name: 'Totals',
        command: 'select 1',
        displayKindId: 2,
        mapping: [{ role: 1 }],
        columnStart: 3,
        rowStart: 3,
        columnSpan: 4,
      },
      'Totals (copy)',
      50,
    )

    expect(copy).toMatchObject({
      id: 0,
      name: 'Totals (copy)',
      priority: 50,
      locked: false,
      command: 'select 1',
      displayKindId: 2,
      mapping: [{ role: 1 }],
      columnSpan: 4,
      columnStart: 0,
      rowStart: 0,
    })
    expect(copy).not.toHaveProperty('guid')
    expect(copy).not.toHaveProperty('version')
    expect(copy).not.toHaveProperty('createdUser')
  })
})

describe('nextPriority', () => {
  it('goes after the last tile and starts at ten for none', () => {
    expect(nextPriority([])).toBe(10)
    expect(nextPriority([tile(1, 'a', 40), tile(2, 'b', 20)])).toBe(50)
  })
})
