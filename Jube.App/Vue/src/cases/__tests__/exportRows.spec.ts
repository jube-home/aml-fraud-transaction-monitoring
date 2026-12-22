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
import { exportColumns, exportName, flattenRow, toCsv } from '../exportRows'
import type { CaseColumn } from '../types'
import { row } from './fixtures'

const t = (key: string) => key

const extra: CaseColumn[] = [
  { field: 'CreatedDate', label: 'CreatedDate', kindId: 3 },
  { field: 'ClosedStatusId', label: 'ClosedStatusId', kindId: 5 },
  { field: 'Locked', label: 'Locked', kindId: 4 },
  { field: 'Payload.Amount', label: 'Payload.Amount', kindId: 2 },
  { field: 'Payload.Name', label: 'Payload.Name', kindId: 1 },
]

describe('exportRows', () => {
  it('adds the filter columns after the list columns with the builder titles, in the stored order', () => {
    const base = exportColumns(t)
    const all = exportColumns(t, extra)

    expect(all.slice(0, base.length)).toEqual(base)
    expect(all.slice(base.length).map((column) => [column.title, column.type])).toEqual([
      ['CreatedDate', 'date'],
      ['ClosedStatus', 'text'],
      ['Locked', 'text'],
      ['Payload.Amount', 'number'],
      ['Payload.Name', 'text'],
    ])
  })

  it('exports the filter values as the list shows them: words for ids, raw numbers, dates and text', () => {
    const flat = flattenRow(
      row({ columnValues: ['2026-10-20T09:30:00Z', 3, 1, 1250.5, 'Alice'] }),
      t,
      extra,
    )
    const fields = exportColumns(t, extra).map((column) => column.field)

    expect(Object.keys(flat).sort()).toEqual([...fields].sort())
    expect(fields.slice(-5).map((field) => flat[field])).toEqual([
      '2026-10-20T09:30:00Z',
      'cases.closedStatus.closed',
      'filterBuilder.yes',
      1250.5,
      'Alice',
    ])
  })

  it('leaves a filter without columns exactly as it was', () => {
    expect(exportColumns(t, [])).toEqual(exportColumns(t))
    expect(flattenRow(row(), t, [])).toEqual(flattenRow(row(), t))
  })

  it('has a cell for every column and no cell without a column', () => {
    const flat = flattenRow(row({ caseId: 9041 }), t)
    const fields = exportColumns(t).map((column) => column.field)

    expect(Object.keys(flat).sort()).toEqual([...fields].sort())
  })

  it('flattens the nested risk, attention and service level into plain values', () => {
    const flat = flattenRow(row({ caseId: 9041 }), t)

    expect(flat.case).toBe('C-9041')
    expect(typeof flat.priority).toBe('number')
    expect(typeof flat.why).toBe('string')
    expect(Object.values(flat).some((value) => typeof value === 'object' && value !== null)).toBe(
      false,
    )
  })

  it('writes a byte order mark, a header and quotes anything that needs it', () => {
    const csv = toCsv(
      [
        { title: 'Name', field: 'name', type: 'text' },
        { title: 'Count', field: 'count', type: 'number' },
        { title: 'When', field: 'when', type: 'date' },
      ],
      [{ name: 'He said "hi", twice', count: 3, when: '2026-10-24T09:30:00Z' }, { name: null }],
    )

    expect(csv.startsWith('﻿Name,Count,When\r\n')).toBe(true)
    expect(csv).toContain('"He said ""hi"", twice",3,2026-10-24T09:30:00.000Z\r\n')
    expect(csv.endsWith(',,\r\n')).toBe(true)
  })

  it('names the file after the day it was taken', () => {
    expect(exportName('csv', new Date('2026-10-24T23:59:00Z'))).toBe('cases-2026-10-24.csv')
  })
})
