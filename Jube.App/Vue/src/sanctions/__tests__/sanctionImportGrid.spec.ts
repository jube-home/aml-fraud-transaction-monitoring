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
import { importColumns, type SanctionImportGridContext } from '../sanctionImportGrid'

const context: SanctionImportGridContext = {
  t: (key) => key,
  dateTime: (value) => `at ${value}`,
  number: (value) => `#${value}`,
}

const countFields = [
  'totalRows',
  'insertedCount',
  'revivedCount',
  'unchangedCount',
  'removedCount',
  'rejectedCount',
]

describe('the sanctions import list columns', () => {
  const columns = importColumns(context)

  it('offers when, who, the file, the status and the six counts in order', () => {
    expect(columns.map((column) => column.field)).toEqual([
      'createdDate',
      'createdUser',
      'fileName',
      'statusId',
      ...countFields,
    ])
    expect(columns.map((column) => column.title)).toEqual([
      'sanctionsLoader.columns.created',
      'sanctionsLoader.columns.createdBy',
      'sanctionsLoader.columns.file',
      'sanctionsLoader.columns.status',
      'sanctionsLoader.counts.rows',
      'sanctionsLoader.counts.inserted',
      'sanctionsLoader.counts.revived',
      'sanctionsLoader.counts.unchanged',
      'sanctionsLoader.counts.removed',
      'sanctionsLoader.counts.rejected',
    ])
  })

  it('formats the date through the page and shows a dash for a missing date or user', () => {
    const created = columns.find((column) => column.field === 'createdDate')!
    const user = columns.find((column) => column.field === 'createdUser')!

    expect(created.format?.('2026-11-26T10:00:00Z')).toBe('at 2026-11-26T10:00:00Z')
    expect(created.format?.(null)).toBe('–')
    expect(user.format?.('Administrator')).toBe('Administrator')
    expect(user.format?.(null)).toBe('–')
  })

  it('says the loader downloaded an import that has no file name', () => {
    const file = columns.find((column) => column.field === 'fileName')!

    expect(file.format?.('sdn.csv')).toBe('sdn.csv')
    expect(file.format?.(null)).toBe('sanctionsLoader.byLoader')
  })

  it('draws the status as a badge with its tone', () => {
    const status = columns.find((column) => column.field === 'statusId')!

    expect(status.badge?.(1)).toEqual({ label: 'sanctionsLoader.states.pending', tone: 'neutral' })
    expect(status.badge?.(2)).toEqual({ label: 'sanctionsLoader.states.running', tone: 'info' })
    expect(status.badge?.(3)).toEqual({
      label: 'sanctionsLoader.states.succeeded',
      tone: 'success',
    })
    expect(status.badge?.(4)).toEqual({ label: 'sanctionsLoader.states.failed', tone: 'error' })
  })

  it('formats a count through the page and shows a dash until it is known', () => {
    for (const field of countFields) {
      const column = columns.find((candidate) => candidate.field === field)!

      expect(column.type).toBe('number')
      expect(column.format?.(12)).toBe('#12')
      expect(column.format?.(0)).toBe('#0')
      expect(column.format?.(null)).toBe('–')
    }
  })
})
