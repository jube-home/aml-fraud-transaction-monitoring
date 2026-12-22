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
import {
  addPlacement,
  applyPlacements,
  cellFromOffset,
  layoutRequest,
  move,
  placements,
  resize,
  rowCount,
  sameLayout,
  settle,
} from '../layout'
import type { TileDefinition } from '../types'

function tile(id: number, patch: Partial<TileDefinition> = {}): TileDefinition {
  return { id, name: `T${id}`, columnSpan: 4, rowSpan: 2, priority: id, version: 1, ...patch }
}

describe('placements', () => {
  it('flows unplaced tiles into the first free cell in priority order', () => {
    const result = placements([tile(1), tile(2), tile(3)], 12)

    expect(result.map((p) => [p.id, p.col, p.row])).toEqual([
      [1, 1, 1],
      [2, 5, 1],
      [3, 9, 1],
    ])
  })

  it('wraps to a new row when the columns are full', () => {
    const result = placements([tile(1), tile(2), tile(3), tile(4)], 12)

    expect(result.find((p) => p.id === 4)).toMatchObject({ col: 1, row: 3 })
  })

  it('puts placed tiles in their cells first and flows the rest around them', () => {
    const result = placements(
      [tile(1, { priority: 1 }), tile(2, { priority: 2, columnStart: 1, rowStart: 1 })],
      12,
    )

    expect(result.find((p) => p.id === 2)).toMatchObject({ col: 1, row: 1 })
    expect(result.find((p) => p.id === 1)).toMatchObject({ col: 5, row: 1 })
  })

  it('clamps a span wider than the grid and a start too far right', () => {
    const result = placements([tile(1, { columnSpan: 20, columnStart: 3, rowStart: 2 })], 6)

    expect(result[0]).toMatchObject({ col: 1, colSpan: 6, row: 2 })
  })

  it('treats a tile with only one of the two starts as unplaced', () => {
    const result = placements([tile(1, { columnStart: 5 })], 12)

    expect(result[0]).toMatchObject({ col: 1, row: 1 })
  })

  it('treats zero spans as one cell', () => {
    const result = placements([tile(1, { columnSpan: 0, rowSpan: 0 })], 12)

    expect(result[0]).toMatchObject({ colSpan: 1, rowSpan: 1 })
  })
})

describe('move and resize', () => {
  const start = placements(
    [
      tile(1, { columnStart: 1, rowStart: 1 }),
      tile(2, { columnStart: 5, rowStart: 1 }),
      tile(3, { columnStart: 1, rowStart: 3 }),
    ],
    12,
  )

  it('moves a tile freely into empty space and leaves the rest where they are', () => {
    const result = move(start, 2, 9, 5, 12)

    expect(result.find((p) => p.id === 2)).toMatchObject({ col: 9, row: 5 })
    expect(result.find((p) => p.id === 1)).toMatchObject({ col: 1, row: 1 })
    expect(result.find((p) => p.id === 3)).toMatchObject({ col: 1, row: 3 })
  })

  it('keeps a moved tile inside the grid', () => {
    const result = move(start, 2, 40, 0, 12)

    expect(result.find((p) => p.id === 2)).toMatchObject({ col: 9, row: 1 })
  })

  it('pushes the tile it lands on downwards, and the ones below that', () => {
    const result = move(start, 1, 1, 3, 12)

    expect(result.find((p) => p.id === 1)).toMatchObject({ row: 3 })
    expect(result.find((p) => p.id === 3)).toMatchObject({ row: 5 })
  })

  it('never lets two tiles overlap after a move', () => {
    const result = move(start, 2, 1, 1, 12)

    for (const a of result)
      for (const b of result)
        if (a.id !== b.id)
          expect(
            a.col < b.col + b.colSpan &&
              b.col < a.col + a.colSpan &&
              a.row < b.row + b.rowSpan &&
              b.row < a.row + a.rowSpan,
          ).toBe(false)
  })

  it('does not move a fixed tile and pushes others around it', () => {
    const fixed = placements(
      [
        tile(1, { columnStart: 1, rowStart: 1, locked: true }),
        tile(2, { columnStart: 5, rowStart: 1 }),
      ],
      12,
    )
    const result = move(fixed, 2, 1, 1, 12)

    expect(result.find((p) => p.id === 1)).toMatchObject({ col: 1, row: 1 })
    expect(result.find((p) => p.id === 2)).toMatchObject({ row: 3 })
    expect(move(fixed, 1, 9, 9, 12).find((p) => p.id === 1)).toMatchObject({ col: 1, row: 1 })
  })

  it('resizes within the grid and pushes what it grows into', () => {
    const result = resize(start, 1, 6, 4, 12)

    expect(result.find((p) => p.id === 1)).toMatchObject({ colSpan: 6, rowSpan: 4 })
    expect(result.find((p) => p.id === 3)!.row).toBeGreaterThanOrEqual(5)
    expect(resize(start, 2, 40, 1, 12).find((p) => p.id === 2)).toMatchObject({ colSpan: 8 })
    expect(resize(start, 2, 0, 0, 12).find((p) => p.id === 2)).toMatchObject({
      colSpan: 1,
      rowSpan: 1,
    })
  })

  it('settle leaves a layout that already fits untouched', () => {
    expect(settle(start, undefined, 12)).toEqual(start)
  })
})

describe('locked tiles that were never placed', () => {
  const tiles = [
    tile(1, { columnStart: 1, rowStart: 1 }),
    tile(2, { locked: true, priority: 2 }),
    tile(3, { columnStart: 5, rowStart: 1 }),
  ]

  it('flow around the placed tiles exactly as they will once saved', () => {
    const result = placements(tiles, 12)

    expect(result.find((p) => p.id === 2)).toMatchObject({ col: 9, row: 1, floating: true })
  })

  it('follow the free cells when a tile is moved away, so the editor shows the saved result', () => {
    const result = move(placements(tiles, 12), 1, 1, 6, 12)

    expect(result.find((p) => p.id === 1)).toMatchObject({ col: 1, row: 6 })
    expect(result.find((p) => p.id === 2)).toMatchObject({ col: 1, row: 1 })
  })

  it('are never overlapped by a tile dropped on their cell and never move by hand', () => {
    const result = move(placements(tiles, 12), 3, 9, 1, 12)

    expect(result.find((p) => p.id === 3)).toMatchObject({ col: 9, row: 1 })
    expect(result.find((p) => p.id === 2)).toMatchObject({ col: 5, row: 1 })
    expect(move(placements(tiles, 12), 2, 1, 9, 12).find((p) => p.id === 2)).toMatchObject({
      col: 9,
      row: 1,
    })
  })

  it('are left out of the request and keep their place among the others', () => {
    const all = move(placements(tiles, 12), 1, 1, 6, 12)
    const request = layoutRequest(1, applyPlacements(tiles, all))

    expect(request.tiles.map((t) => t.id)).toEqual([1, 3])
    expect(request.tiles[0]).toMatchObject({ columnStart: 1, rowStart: 6 })
  })
})

describe('adding a tile', () => {
  it('puts it in the first free cell and leaves the others where they are', () => {
    const start = placements(
      [tile(1, { columnStart: 1, rowStart: 1 }), tile(2, { columnStart: 5, rowStart: 1 })],
      12,
    )
    const result = addPlacement(start, 9, 4, 2, 12)

    expect(result.find((p) => p.id === 9)).toMatchObject({ col: 9, row: 1, colSpan: 4, rowSpan: 2 })
    expect(result.find((p) => p.id === 1)).toMatchObject({ col: 1, row: 1 })
  })

  it('wraps to a new row when the first row is full and never overlaps', () => {
    const start = placements(
      [
        tile(1, { columnStart: 1, rowStart: 1, columnSpan: 12 }),
        tile(2, { columnStart: 1, rowStart: 3, columnSpan: 6 }),
      ],
      12,
    )
    const result = addPlacement(start, 9, 6, 1, 12)

    expect(result.find((p) => p.id === 9)).toMatchObject({ col: 7, row: 3 })
  })
})

describe('saving', () => {
  const tiles = [tile(1), tile(2), tile(3, { locked: true })]

  it('stamps every tile with its cell and renumbers priority in reading order', () => {
    const all = move(placements(tiles, 12), 2, 1, 1, 12)
    const stamped = applyPlacements(tiles, all)

    expect(stamped.find((t) => t.id === 2)).toMatchObject({
      columnStart: 1,
      rowStart: 1,
      priority: 10,
    })
    expect(stamped.every((t) => (t.columnStart ?? 0) > 0 && (t.rowStart ?? 0) > 0)).toBe(true)
  })

  it('leaves locked tiles out of the request', () => {
    const request = layoutRequest(9, applyPlacements(tiles, placements(tiles, 12)))

    expect(request.visualisationRegistryId).toBe(9)
    expect(request.tiles.map((t) => t.id)).toEqual([1, 2])
    expect(request.tiles[0]).toMatchObject({ version: 1, columnSpan: 4, rowSpan: 2 })
  })

  it('compares layouts by position, size and order only', () => {
    const a = applyPlacements(tiles, placements(tiles, 12))

    expect(
      sameLayout(
        a,
        a.map((t) => ({ ...t, name: 'other' })),
      ),
    ).toBe(true)
    expect(
      sameLayout(
        a,
        a.map((t) => ({ ...t, rowStart: 9 })),
      ),
    ).toBe(false)
    expect(sameLayout(a, a.slice(1))).toBe(false)
  })
})

describe('geometry', () => {
  it('turns a pointer offset into whole cells', () => {
    expect(cellFromOffset(149, -81, 100, 80)).toEqual({ columns: 1, rows: -1 })
    expect(cellFromOffset(10, 10, 0, 0)).toEqual({ columns: 0, rows: 0 })
  })

  it('counts the rows used', () => {
    expect(rowCount(placements([tile(1), tile(2), tile(3), tile(4)], 12))).toBe(4)
  })
})
