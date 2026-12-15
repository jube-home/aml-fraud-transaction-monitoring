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
import { instanceColumns, type FirstResponderListContext } from '../firstResponderListGrid'

const context: FirstResponderListContext = {
  t: (key) => key,
  dateTime: (value) => `at ${value}`,
  number: (value) => `#${value}`,
}

describe('the first responder list columns', () => {
  const columns = instanceColumns(context)

  it('offers the columns of a report in order, ending in the actions', () => {
    expect(columns.map((column) => column.field)).toEqual([
      'createdDate',
      'windowFromDate',
      'windowToDate',
      'statusId',
      'checksEvaluated',
      'alertCount',
      'newAlertCount',
      'noteCount',
      'createdUser',
      '',
    ])
    expect(columns.map((column) => column.title)).toEqual([
      'firstResponder.columns.created',
      'firstResponder.columns.windowFrom',
      'firstResponder.columns.windowTo',
      'firstResponder.columns.status',
      'firstResponder.columns.checks',
      'firstResponder.columns.alerts',
      'firstResponder.columns.newAlerts',
      'firstResponder.columns.notes',
      'firstResponder.columns.createdBy',
      'crud.actions',
    ])
  })

  it('formats the dates through the page and shows a dash for a missing one', () => {
    for (const field of ['createdDate', 'windowFromDate', 'windowToDate']) {
      const column = columns.find((candidate) => candidate.field === field)!

      expect(column.format?.('2026-11-26T10:00:00Z')).toBe('at 2026-11-26T10:00:00Z')
      expect(column.format?.(null)).toBe('–')
    }
  })

  it('draws the status as a badge with its tone', () => {
    const status = columns.find((column) => column.field === 'statusId')!

    expect(status.badge?.(2)).toEqual({ label: 'firstResponder.states.2', tone: 'info' })
    expect(status.badge?.(4)).toEqual({ label: 'firstResponder.states.4', tone: 'error' })
  })

  it('formats the counts through the page', () => {
    for (const field of ['checksEvaluated', 'alertCount', 'newAlertCount', 'noteCount']) {
      const column = columns.find((candidate) => candidate.field === field)!

      expect(column.type).toBe('number')
      expect(column.format?.(12)).toBe('#12')
      expect(column.format?.(null)).toBe('#0')
    }
  })

  it('keeps one pinned Actions column with Open', () => {
    const actions = columns.at(-1)!

    expect(actions.pinned).toBe(true)
    expect(actions.actions?.({})).toEqual([{ id: 'open', label: 'crud.open' }])
  })
})
