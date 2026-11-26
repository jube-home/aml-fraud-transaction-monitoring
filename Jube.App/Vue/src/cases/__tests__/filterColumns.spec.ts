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
import { buildFilterColumns, columnKind, columnText, columnTitle } from '../filterColumns'
import type { CaseColumn } from '../types'
import { row } from './fixtures'

const words: Record<string, string> = {
  'filterBuilder.yes': 'Yes',
  'filterBuilder.no': 'No',
  'cases.closedStatus.closed': 'Closed',
  'cases.closedStatus.open': 'Open',
  'filterBuilder.priority2': 'High',
  'cases.diary.type.paymentHold': 'Payment hold',
}

const context = {
  t: (key: string) => words[key] ?? key,
  number: (value: number) => `n:${value}`,
  dateTime: (value: string) => `d:${value}`,
}

const columns: CaseColumn[] = [
  { field: 'CreatedDate', label: 'CreatedDate', kindId: columnKind.date },
  { field: 'ClosedStatusId', label: 'ClosedStatusId', kindId: columnKind.closedStatus },
  { field: 'Payload.Amount', label: 'Payload.Amount', kindId: columnKind.number },
  { field: 'Payload.Name', label: 'Payload.Name', kindId: columnKind.text },
]

describe('filter columns', () => {
  it('titles a column as the filter builder labels it, and a payload field by its name', () => {
    expect(columns.map(columnTitle)).toEqual([
      'CreatedDate',
      'ClosedStatus',
      'Payload.Amount',
      'Payload.Name',
    ])
    expect(columnTitle({ field: 'DiaryTypeId', label: 'DiaryTypeId', kindId: 7 })).toBe('DiaryType')
  })

  it('builds one grid column each, in the stored order, none sortable on the page', () => {
    const built = buildFilterColumns(columns, context)

    expect(built.map((column) => column.title)).toEqual([
      'CreatedDate',
      'ClosedStatus',
      'Payload.Amount',
      'Payload.Name',
    ])
    expect(new Set(built.map((column) => column.field)).size).toBe(4)
    expect(built.every((column) => column.draw !== undefined)).toBe(true)
    expect(built[2]).toMatchObject({ align: 'end', mono: true, type: 'number' })
  })

  it('writes ids as the words the filter builder uses and numbers and dates through the formatters', () => {
    const closed = columns[1]!

    expect(columnText(closed, 3, context)).toBe('Closed')
    expect(columnText(closed, 0, context)).toBe('Open')
    expect(
      columnText({ field: 'Locked', label: 'Locked', kindId: columnKind.yesNo }, 1, context),
    ).toBe('Yes')
    expect(
      columnText({ field: 'Diary', label: 'Diary', kindId: columnKind.yesNo }, 0, context),
    ).toBe('No')
    expect(
      columnText({ field: 'Priority', label: 'Priority', kindId: columnKind.priority }, 2, context),
    ).toBe('High')
    expect(
      columnText({ field: 'DiaryTypeId', label: 'x', kindId: columnKind.diaryType }, 4, context),
    ).toBe('Payment hold')
    expect(columnText(columns[2]!, 1250.5, context)).toBe('n:1250.5')
    expect(columnText(columns[0]!, '2026-10-20T09:00:00Z', context)).toBe('d:2026-10-20T09:00:00Z')
    expect(columnText(columns[3]!, 'Alice', context)).toBe('Alice')
    expect(columnText(columns[3]!, null, context)).toBe('')
  })

  it('draws each cell from the row value at its own position and keeps text in its own direction', () => {
    const built = buildFilterColumns(columns, context)
    const shown = row({ columnValues: ['2026-10-20T09:00:00Z', 3, 42, 'ابراهيم'] })
    const cells = built.map((column) => column.draw!(shown) as HTMLElement)

    expect(cells.map((cell) => cell.textContent)).toEqual([
      'd:2026-10-20T09:00:00Z',
      'Closed',
      'n:42',
      'ابراهيم',
    ])
    expect(cells[3]!.dir).toBe('auto')
  })

  it('draws an empty cell when the row has no value for the column', () => {
    const built = buildFilterColumns(columns, context)

    expect((built[0]!.draw!(row()) as HTMLElement).textContent).toBe('')
  })
})
