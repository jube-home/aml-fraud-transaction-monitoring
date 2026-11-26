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

import { describe, expect, it, vi } from 'vitest'
import type { InventoryRow } from '../governanceApi'
import { actionsCell, inventoryColumns, statusCell, statusClass } from '../governanceGrid'

const row: InventoryRow = {
  kindId: 1,
  modelGuid: 'a0000000-0000-0000-0000-000000000001',
  name: 'Model',
  recorded: true,
  ownerUser: 'owner',
  riskTierId: 2,
  nextReviewDate: '2026-05-06T00:00:00Z',
  reviewStatusId: 3,
}

describe('the governance inventory columns', () => {
  it('maps a review status to its badge and keeps the test id of the status', () => {
    expect([statusClass(4), statusClass(3), statusClass(2), statusClass(1)]).toEqual([
      'badge-error',
      'badge-warning',
      'badge-success',
      'badge-ghost',
    ])

    const cell = statusCell(row, { t: (key) => key, edit: vi.fn() })

    expect(cell.className).toContain('badge-warning')
    expect(cell.dataset.testid).toBe(`governance-status-${row.modelGuid}`)
  })

  it('edits a row from its button and offers the card as a download link', () => {
    const edit = vi.fn()
    const cell = actionsCell(row, { t: (key) => key, edit })

    ;(
      cell.querySelector(`[data-testid="governance-edit-${row.modelGuid}"]`) as HTMLButtonElement
    ).click()

    const card = cell.querySelector(
      `[data-testid="governance-card-${row.modelGuid}"]`,
    ) as HTMLAnchorElement

    expect(edit).toHaveBeenCalledWith(row)
    expect(card.getAttribute('href')).toContain(`/Card/ByKindIdModelGuid/1/${row.modelGuid}`)
    expect(card.hasAttribute('download')).toBe(true)
  })

  it('formats the kind, the tier and the review date', () => {
    const columns = inventoryColumns({ t: (key) => key, edit: vi.fn() })

    expect(columns[1]!.format!(1)).toBe('governance.kinds.1')
    expect(columns[3]!.format!(null)).toBe('')
    expect(columns[3]!.format!(2)).toBe('governance.tiers.2')
    expect(columns[4]!.format!(row.nextReviewDate)).toBe('2026-05-06')
  })
})
