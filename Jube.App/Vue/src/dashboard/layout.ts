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

import type { Layout, Placement, TileDefinition } from './types'

export const priorityStep = 10

function clampSpan(span: number, columns: number): number {
  return Math.min(Math.max(Math.trunc(span) || 1, 1), columns)
}

function overlaps(a: Placement, b: Placement): boolean {
  return (
    a.col < b.col + b.colSpan &&
    b.col < a.col + a.colSpan &&
    a.row < b.row + b.rowSpan &&
    b.row < a.row + a.rowSpan
  )
}

function isPlaced(tile: TileDefinition): boolean {
  return (tile.columnStart ?? 0) > 0 && (tile.rowStart ?? 0) > 0
}

function order(a: TileDefinition, b: TileDefinition): number {
  return a.priority - b.priority || a.id - b.id
}

function flow(candidate: Placement, taken: Placement[], width: number): Placement {
  const placed = { ...candidate, col: 1, row: 1 }

  for (;;) {
    if (!taken.some((other) => overlaps(placed, other))) return placed

    if (placed.col + placed.colSpan <= width) {
      placed.col += 1
    } else {
      placed.col = 1
      placed.row += 1
    }
  }
}

export function placements(tiles: TileDefinition[], columns: number): Placement[] {
  const width = Math.max(columns, 1)
  const result: Placement[] = []

  for (const tile of [...tiles].sort(order)) {
    if (!isPlaced(tile)) continue

    const colSpan = clampSpan(tile.columnSpan, width)
    const rowSpan = Math.max(Math.trunc(tile.rowSpan) || 1, 1)

    result.push({
      id: tile.id,
      col: Math.min(Math.max(tile.columnStart ?? 1, 1), width - colSpan + 1),
      row: Math.max(tile.rowStart ?? 1, 1),
      colSpan,
      rowSpan,
      fixed: tile.locked === true,
    })
  }

  for (const tile of [...tiles].sort(order)) {
    if (isPlaced(tile)) continue

    result.push(
      flow(
        {
          id: tile.id,
          col: 1,
          row: 1,
          colSpan: clampSpan(tile.columnSpan, width),
          rowSpan: Math.max(Math.trunc(tile.rowSpan) || 1, 1),
          fixed: tile.locked === true,
          floating: tile.locked === true,
        },
        result,
        width,
      ),
    )
  }

  return result
}

export function addPlacement(
  all: Placement[],
  id: number,
  colSpan: number,
  rowSpan: number,
  columns: number,
): Placement[] {
  const width = Math.max(columns, 1)
  const added = flow(
    {
      id,
      col: 1,
      row: 1,
      colSpan: clampSpan(colSpan, width),
      rowSpan: Math.max(Math.trunc(rowSpan) || 1, 1),
      fixed: false,
    },
    all,
    width,
  )

  return settle([...all, added], undefined, width)
}

export function settle(
  all: Placement[],
  anchorId: number | undefined,
  columns: number,
): Placement[] {
  const width = Math.max(columns, 1)
  const anchors = all
    .filter((placement) => !placement.floating && (placement.fixed || placement.id === anchorId))
    .map((placement) => ({ ...placement }))
  const movable = all
    .filter((placement) => !placement.fixed && placement.id !== anchorId)
    .map((placement) => ({ ...placement }))
    .sort((a, b) => a.row - b.row || a.col - b.col || a.id - b.id)
  const settled = [...anchors]

  for (const placement of movable) {
    while (settled.some((other) => overlaps(placement, other))) placement.row += 1

    settled.push(placement)
  }

  for (const floating of all.filter((placement) => placement.floating))
    settled.push(flow({ ...floating }, settled, width))

  return all.map((placement) => settled.find((other) => other.id === placement.id)!)
}

function clearOfFixed(all: Placement[], placement: Placement): Placement {
  const candidate = { ...placement }

  while (
    all.some(
      (other) =>
        other.fixed && !other.floating && other.id !== candidate.id && overlaps(candidate, other),
    )
  )
    candidate.row += 1

  return candidate
}

export function move(
  all: Placement[],
  id: number,
  col: number,
  row: number,
  columns: number,
): Placement[] {
  const width = Math.max(columns, 1)

  return settle(
    all.map((placement) =>
      placement.id === id && !placement.fixed
        ? clearOfFixed(all, {
            ...placement,
            col: Math.min(Math.max(Math.round(col), 1), width - placement.colSpan + 1),
            row: Math.max(Math.round(row), 1),
          })
        : placement,
    ),
    id,
    width,
  )
}

export function resize(
  all: Placement[],
  id: number,
  colSpan: number,
  rowSpan: number,
  columns: number,
): Placement[] {
  const width = Math.max(columns, 1)
  const current = all.find((placement) => placement.id === id)

  if (!current || current.fixed) return all

  const grown: Placement = {
    ...current,
    colSpan: Math.min(Math.max(Math.round(colSpan), 1), width - current.col + 1),
    rowSpan: Math.max(Math.round(rowSpan), 1),
  }

  if (
    all.some((other) => other.fixed && !other.floating && other.id !== id && overlaps(grown, other))
  )
    return all

  return settle(
    all.map((placement) => (placement.id === id ? grown : placement)),
    id,
    width,
  )
}

export function applyPlacements(tiles: TileDefinition[], all: Placement[]): TileDefinition[] {
  const ranked = [...all].sort((a, b) => a.row - b.row || a.col - b.col || a.id - b.id)

  return tiles.map((tile) => {
    const placement = all.find((candidate) => candidate.id === tile.id)

    if (!placement) return tile

    return {
      ...tile,
      columnStart: placement.col,
      rowStart: placement.row,
      columnSpan: placement.colSpan,
      rowSpan: placement.rowSpan,
      priority: (ranked.findIndex((candidate) => candidate.id === tile.id) + 1) * priorityStep,
    }
  })
}

export function layoutRequest(registryId: number, tiles: TileDefinition[]): Layout {
  return {
    visualisationRegistryId: registryId,
    tiles: tiles
      .filter((tile) => tile.locked !== true)
      .map((tile) => ({
        id: tile.id,
        version: tile.version ?? 0,
        columnStart: tile.columnStart ?? 0,
        rowStart: tile.rowStart ?? 0,
        columnSpan: tile.columnSpan,
        rowSpan: tile.rowSpan,
        priority: tile.priority,
      })),
  }
}

export function sameLayout(a: TileDefinition[], b: TileDefinition[]): boolean {
  if (a.length !== b.length) return false

  return a.every((tile) => {
    const other = b.find((candidate) => candidate.id === tile.id)

    return (
      !!other &&
      (other.columnStart ?? 0) === (tile.columnStart ?? 0) &&
      (other.rowStart ?? 0) === (tile.rowStart ?? 0) &&
      other.columnSpan === tile.columnSpan &&
      other.rowSpan === tile.rowSpan &&
      other.priority === tile.priority
    )
  })
}

export function cellFromOffset(
  offsetX: number,
  offsetY: number,
  cellWidth: number,
  cellHeight: number,
): { columns: number; rows: number } {
  return {
    columns: cellWidth > 0 ? Math.round(offsetX / cellWidth) : 0,
    rows: cellHeight > 0 ? Math.round(offsetY / cellHeight) : 0,
  }
}

export function rowCount(all: Placement[]): number {
  return all.reduce((most, placement) => Math.max(most, placement.row + placement.rowSpan - 1), 1)
}
