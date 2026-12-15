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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { ApiError } from '../../api/useApi'
import type { TileDefinition, VisualisationRegistry } from '../types'

const saveLayout = vi.hoisted(() => vi.fn())
const deleteTile = vi.hoisted(() => vi.fn())
const tilesCall = vi.hoisted(() => vi.fn())
const card = vi.hoisted(() => vi.fn())
const createTile = vi.hoisted(() => vi.fn())
const readTile = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({
  dashboardApi: {
    saveLayout,
    deleteTile,
    tiles: tilesCall,
    card,
    createTile,
    readTile,
  },
}))

import DashboardCanvas from '../DashboardCanvas.vue'

let harness: Harness | undefined

const registry: VisualisationRegistry = {
  id: 9,
  guid: 'g',
  name: 'Overview',
  columns: 12,
  columnWidth: 100,
  rowHeight: 80,
}

function tile(id: number, patch: Partial<TileDefinition> = {}): TileDefinition {
  return { id, name: `T${id}`, columnSpan: 4, rowSpan: 2, priority: id, version: 3, ...patch }
}

const tiles = [tile(1), tile(2), tile(3, { locked: true })]

const props = { registry, tiles, parameters: [], generation: 0 }

async function press(testId: string, key: string, init: KeyboardEventInit = {}): Promise<void> {
  const element = harness!.byTestId(testId)!

  element.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, ...init }))
  await harness!.settle()
}

beforeEach(() => {
  saveLayout.mockReset()
  deleteTile.mockReset()
  tilesCall.mockReset()
  card.mockReset()
  for (const mock of [createTile, readTile]) mock.mockReset()
  card.mockReturnValue(new Promise(() => undefined))
})

afterEach(() => harness?.unmount())

describe('DashboardCanvas', () => {
  it('draws every tile in its cell with a handle, a size and a resize corner', async () => {
    harness = await mountWith(DashboardCanvas, props)

    expect(harness.byTestId('canvas-tile-1')).not.toBeNull()
    expect(harness.byTestId('canvas-tile-2')).not.toBeNull()
    expect(harness.byTestId('canvas-move-1')?.getAttribute('aria-label')).toBe('Move tile T1')
    expect(harness.byTestId('canvas-resize-1')?.getAttribute('aria-label')).toBe('Resize tile T1')
    expect(harness.byTestId('canvas-tile-2')!.style.gridColumn).toBe('5 / span 4')
    expect(harness.byTestId('canvas-save')).toBeNull()
    expect(harness.byTestId('dashboard-canvas-save')).toHaveProperty('disabled', true)
  })

  it('locks a locked tile so it cannot be moved, resized or deleted', async () => {
    harness = await mountWith(DashboardCanvas, props)

    expect(harness.byTestId('canvas-move-3')).toHaveProperty('disabled', true)
    expect(harness.byTestId('canvas-resize-3')).toHaveProperty('disabled', true)
    expect(harness.byTestId('canvas-remove-3')).toHaveProperty('disabled', true)

    await press('canvas-tile-3', 'ArrowRight')

    expect((harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).disabled).toBe(true)
    expect(harness.byTestId('dashboard-canvas-announce')?.textContent).toContain('locked')
  })

  it('moves a focused tile with the arrow keys, resizes it with shift, and announces it', async () => {
    harness = await mountWith(DashboardCanvas, props)

    await press('canvas-tile-1', 'ArrowDown')

    expect(harness.byTestId('canvas-tile-1')!.style.gridRow).toBe('2 / span 2')
    expect((harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).disabled).toBe(false)
    expect(harness.byTestId('dashboard-canvas-announce')?.textContent).toContain('row 2')

    await press('canvas-tile-1', 'ArrowRight', { shiftKey: true })

    expect(harness.byTestId('canvas-tile-1')!.style.gridColumn).toBe('1 / span 5')
    expect(harness.byTestId('dashboard-canvas-announce')?.textContent).toContain('5 columns')
  })

  it('asks for the card again at the new size once a tile is resized', async () => {
    card.mockResolvedValue({ stateId: 1 })

    harness = await mountWith(DashboardCanvas, props)

    const before = card.mock.calls.filter((call) => call[0] === 1).length

    await press('canvas-tile-1', 'ArrowRight', { shiftKey: true })

    const after = card.mock.calls.filter((call) => call[0] === 1)

    expect(after.length).toBe(before + 1)
    expect(after.at(-1)![2]).toEqual({ width: 600, height: 160 })
  })

  it('discards changes back to the saved arrangement', async () => {
    harness = await mountWith(DashboardCanvas, props)

    await press('canvas-tile-1', 'ArrowDown')
    ;(harness.byTestId('dashboard-canvas-discard') as HTMLButtonElement).click()
    await harness.settle()

    expect(harness.byTestId('canvas-tile-1')!.style.gridRow).toBe('1 / span 2')
    expect((harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).disabled).toBe(true)
  })

  it('saves every unlocked tile in one request with its cell and reading order', async () => {
    saveLayout.mockResolvedValue({
      visualisationRegistryId: 9,
      tiles: [
        { id: 1, version: 4 },
        { id: 2, version: 4 },
      ],
    })

    harness = await mountWith(DashboardCanvas, props)

    await press('canvas-tile-1', 'ArrowDown')
    ;(harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).click()
    await harness.settle()

    expect(saveLayout).toHaveBeenCalledTimes(1)

    const sent = saveLayout.mock.calls[0]![0]

    expect(sent.visualisationRegistryId).toBe(9)
    expect(sent.tiles.map((t: { id: number }) => t.id)).toEqual([1, 2])
    expect(sent.tiles[0]).toMatchObject({ id: 1, version: 3, columnStart: 1, rowStart: 2 })
    expect(sent.tiles[1]).toMatchObject({ id: 2, version: 3, columnStart: 5, rowStart: 1 })
    expect(harness.byTestId('dashboard-canvas-saved')).not.toBeNull()
    expect((harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).disabled).toBe(true)
  })

  it('offers to reload when someone else changed the dashboard', async () => {
    saveLayout.mockRejectedValue(new ApiError(409, { code: 'VersionConflict' }))

    harness = await mountWith(DashboardCanvas, props)

    await press('canvas-tile-1', 'ArrowDown')
    ;(harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).click()
    await harness.settle()

    expect(harness.byTestId('dashboard-canvas-conflict')?.getAttribute('role')).toBe('alert')
    expect((harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).disabled).toBe(false)
  })

  it('says the layout could not be saved for any other failure and keeps the changes', async () => {
    saveLayout.mockRejectedValue(new ApiError(500, null))

    harness = await mountWith(DashboardCanvas, props)

    await press('canvas-tile-2', 'ArrowDown')
    ;(harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).click()
    await harness.settle()

    expect(harness.byTestId('dashboard-canvas-failed')).not.toBeNull()
    expect((harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).disabled).toBe(false)
  })

  it('cannot finish while there are unsaved changes', async () => {
    harness = await mountWith(DashboardCanvas, props, ['done'])

    expect(harness.byTestId('dashboard-canvas-done')).toHaveProperty('disabled', false)

    await press('canvas-tile-1', 'ArrowDown')

    expect(harness.byTestId('dashboard-canvas-done')).toHaveProperty('disabled', true)
  })

  it('deletes a tile only on the second press', async () => {
    deleteTile.mockResolvedValue(undefined)

    harness = await mountWith(DashboardCanvas, props)

    const remove = harness.byTestId('canvas-remove-2') as HTMLButtonElement

    remove.click()
    await harness.settle()

    expect(deleteTile).not.toHaveBeenCalled()
    expect(remove.getAttribute('aria-label')).toBe('Confirm deleting tile T2')

    remove.click()
    await harness.settle()

    expect(deleteTile).toHaveBeenCalledWith(2)
    expect(harness.byTestId('canvas-tile-2')).toBeNull()
  })

  it('keeps the tile and says so when it cannot be deleted', async () => {
    deleteTile.mockRejectedValue(new ApiError(500, null))

    harness = await mountWith(DashboardCanvas, props)

    const remove = harness.byTestId('canvas-remove-2') as HTMLButtonElement

    remove.click()
    await harness.settle()
    remove.click()
    await harness.settle()

    expect(harness.byTestId('canvas-tile-2')).not.toBeNull()
    expect(harness.byTestId('dashboard-canvas-remove-failed')).not.toBeNull()
  })

  it('adds a tile in the first free cell, grants it no roles of its own and leaves it unsaved', async () => {
    createTile.mockResolvedValue({
      id: 40,
      guid: 'g40',
      name: 'New tile',
      columnSpan: 4,
      rowSpan: 2,
      priority: 40,
      version: 1,
    })
    harness = await mountWith(DashboardCanvas, props)

    harness.byTestId('dashboard-canvas-add')!.click()
    await harness.settle()

    expect(createTile).toHaveBeenCalledWith(
      expect.objectContaining({ id: 0, visualisationRegistryId: 9, columnStart: 0, rowStart: 0 }),
    )
    expect(createTile).toHaveBeenCalledTimes(1)
    expect(harness.byTestId('canvas-tile-40')).not.toBeNull()
    expect(harness.byTestId('dashboard-canvas-save')!.hasAttribute('disabled')).toBe(false)
  })

  it('duplicates a tile with no server owned fields', async () => {
    readTile.mockResolvedValue({ id: 1, guid: 'g1', version: 3, name: 'T1', command: 'select 1' })
    createTile.mockResolvedValue({
      id: 41,
      guid: 'g41',
      name: 'T1 (copy)',
      columnSpan: 4,
      rowSpan: 2,
      priority: 50,
      version: 1,
    })
    harness = await mountWith(DashboardCanvas, props)

    harness.byTestId('canvas-duplicate-1')!.click()
    await harness.settle()

    const body = createTile.mock.calls[0]![0] as Record<string, unknown>

    expect(body).toMatchObject({ id: 0, command: 'select 1', name: 'T1 (copy)' })
    expect(body).not.toHaveProperty('guid')
    expect(harness.byTestId('canvas-tile-41')).not.toBeNull()
  })

  it('says so, and adds nothing, when the tile cannot be created', async () => {
    createTile.mockRejectedValue(new Error('no'))
    harness = await mountWith(DashboardCanvas, props)

    harness.byTestId('dashboard-canvas-add')!.click()
    await harness.settle()

    expect(harness.byTestId('dashboard-canvas-create-failed')).not.toBeNull()
    expect(harness.byTestId('dashboard-canvas-save')!.hasAttribute('disabled')).toBe(true)
  })

  it('undoes and redoes moves and resizes one step at a time, and is clean again at the start', async () => {
    harness = await mountWith(DashboardCanvas, props)

    expect(harness.byTestId('dashboard-canvas-undo')!.hasAttribute('disabled')).toBe(true)

    await press('canvas-tile-1', 'ArrowDown')
    await press('canvas-tile-1', 'ArrowRight', { shiftKey: true })

    harness.byTestId('dashboard-canvas-undo')!.click()
    await harness.settle()
    expect(harness.byTestId('canvas-tile-1')!.style.gridColumn).toBe('1 / span 4')
    expect(harness.byTestId('canvas-tile-1')!.style.gridRow).toBe('2 / span 2')

    harness.byTestId('dashboard-canvas-undo')!.click()
    await harness.settle()
    expect(harness.byTestId('canvas-tile-1')!.style.gridRow).toBe('1 / span 2')
    expect((harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).disabled).toBe(true)

    harness.byTestId('dashboard-canvas-redo')!.click()
    await harness.settle()
    expect(harness.byTestId('canvas-tile-1')!.style.gridRow).toBe('2 / span 2')
    expect((harness.byTestId('dashboard-canvas-save') as HTMLButtonElement).disabled).toBe(false)
  })

  it('undoes with the keyboard shortcut and forgets a redo once something new is done', async () => {
    harness = await mountWith(DashboardCanvas, props)

    await press('canvas-tile-1', 'ArrowDown')
    await press('canvas-tile-1', 'z', { ctrlKey: true })
    expect(harness.byTestId('canvas-tile-1')!.style.gridRow).toBe('1 / span 2')

    await press('canvas-tile-1', 'ArrowRight')
    expect(harness.byTestId('dashboard-canvas-redo')!.hasAttribute('disabled')).toBe(true)
  })
})
