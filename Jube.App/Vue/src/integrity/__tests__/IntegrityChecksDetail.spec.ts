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
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { RecordedGrid } from '../../test-support/recordingGrid'
import type { IntegrityCheck } from '../types'
import IntegrityChecksDetail from '../IntegrityChecksDetail.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/recordingGrid')).recordingGrid(grids),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  grids.length = 0
})

function check(patch: Partial<IntegrityCheck>): IntegrityCheck {
  return {
    code: 'C1',
    title: 'Check',
    severity: 'Info',
    category: 'Engine',
    entityKind: null,
    entityId: null,
    entityName: null,
    message: 'm',
    ...patch,
  }
}

describe('IntegrityChecksDetail', () => {
  it('lists errors before warnings before information', async () => {
    harness = await mountWith(IntegrityChecksDetail, {
      checks: [
        check({ code: 'I', severity: 'Info' }),
        check({ code: 'E', severity: 'Error' }),
        check({ code: 'W', severity: 'Warning' }),
      ],
    })

    expect(grids[0]!.label).toBe('Checks for this entity')
    expect(grids[0]!.rows.map((row) => row.code)).toEqual(['E', 'W', 'I'])
  })

  it('keeps rows with the same code apart', async () => {
    harness = await mountWith(IntegrityChecksDetail, {
      checks: [check({ code: 'X' }), check({ code: 'X' })],
    })

    expect(grids[0]!.rows.map((row) => row.id)).toEqual(['X|0', 'X|1'])
  })

  it('badges each severity with its word and tone', async () => {
    harness = await mountWith(IntegrityChecksDetail, { checks: [] })

    const badge = grids[0]!.columns.find((column) => column.field === 'severity')!.badge!

    expect(badge('Error')).toEqual({ label: 'Error', tone: 'error' })
    expect(badge('Warning')).toEqual({ label: 'Warning', tone: 'warning' })
    expect(badge('Info')).toEqual({ label: 'Information', tone: 'info' })
  })

  it('names the category in words', async () => {
    harness = await mountWith(IntegrityChecksDetail, { checks: [] })

    expect(grids[0]!.columns.find((column) => column.field === 'category')!.format!('Engine')).toBe(
      'Engine',
    )
    expect(grids[0]!.columns.find((column) => column.field === 'category')!.format!('Other')).toBe(
      'Other',
    )
  })

  it('says none when there are no checks', async () => {
    harness = await mountWith(IntegrityChecksDetail, { checks: [] })

    expect(harness.root.textContent).toBe('None.')
  })
})
