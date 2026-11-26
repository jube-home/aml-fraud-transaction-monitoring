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

const card = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({ dashboardApi: { card } }))

import DashboardTile from '../DashboardTile.vue'

let harness: Harness | undefined

const registry: VisualisationRegistry = {
  id: 1,
  guid: 'g',
  name: 'Overview',
  columns: 12,
  columnWidth: 100,
  rowHeight: 80,
}

const tile: TileDefinition = { id: 7, name: 'Volume', columnSpan: 4, rowSpan: 2, priority: 1 }

const props = { registry, tile, parameters: [], generation: 0 }

beforeEach(() => {
  card.mockReset()
  card.mockReturnValue(new Promise(() => undefined))
})

afterEach(() => harness?.unmount())

describe('DashboardTile', () => {
  it('is a section named for the tile', async () => {
    harness = await mountWith(DashboardTile, props)

    const section = harness.byTestId('tile-7')!

    expect(section.tagName).toBe('SECTION')
    expect(section.getAttribute('aria-label')).toBe('Volume')
  })

  it('asks for the card of the tile with its parameters, its size and the context', async () => {
    const parameters = [{ id: 3, value: 'x' }]

    harness = await mountWith(DashboardTile, { ...props, parameters, contextId: 55 })

    expect(card).toHaveBeenCalledTimes(1)
    expect(card.mock.calls[0]![0]).toBe(7)
    expect(card.mock.calls[0]![1]).toEqual(parameters)
    expect(card.mock.calls[0]![2]).toEqual({
      width: expect.any(Number),
      height: expect.any(Number),
    })
    expect(card.mock.calls[0]![4]).toBe(55)
  })

  it('shows no failure while the card loads or after it arrives', async () => {
    card.mockResolvedValue({ state: 'ready' })

    harness = await mountWith(DashboardTile, props)

    expect(harness.byTestId('tile-7-failure')).toBeNull()
  })

  it('says the viewer is not permitted when the card is forbidden', async () => {
    card.mockRejectedValue(new ApiError(403, null))

    harness = await mountWith(DashboardTile, props)

    const failure = harness.byTestId('tile-7-failure')!

    expect(failure.getAttribute('role')).toBe('alert')
    expect(failure.textContent).toContain('Volume')
    expect(failure.textContent).toContain('You are not permitted to see this visualisation.')
  })

  it('says the datasource is gone when the card is not found', async () => {
    card.mockRejectedValue(new ApiError(404, null))

    harness = await mountWith(DashboardTile, props)

    expect(harness.byTestId('tile-7-failure')?.textContent).toContain(
      'This datasource is no longer available.',
    )
  })

  it('shows the reasons the server gave when the card is refused as invalid', async () => {
    card.mockRejectedValue(
      new ApiError(400, { reasons: ['The query has no select', 'A parameter is missing'] }),
    )

    harness = await mountWith(DashboardTile, props)

    const reasons = [...harness.byTestId('tile-7-failure')!.querySelectorAll('li')].map(
      (item) => item.textContent,
    )

    expect(reasons).toEqual(['Volume', 'The query has no select', 'A parameter is missing'])
  })

  it('says the tile could not be drawn for any other failure', async () => {
    card.mockRejectedValue(new ApiError(500, null))

    harness = await mountWith(DashboardTile, props)

    expect(harness.byTestId('tile-7-failure')?.textContent).toContain(
      'This tile could not be drawn.',
    )
  })

  it('asks again when the retry button is pressed', async () => {
    card.mockRejectedValue(new ApiError(500, null))

    harness = await mountWith(DashboardTile, props)
    card.mockClear()
    ;(harness.byTestId('tile-7-retry') as HTMLButtonElement).click()
    await harness.settle()

    expect(card).toHaveBeenCalledTimes(1)
  })
})
