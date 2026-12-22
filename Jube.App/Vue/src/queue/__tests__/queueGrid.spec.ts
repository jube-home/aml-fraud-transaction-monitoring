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
import type { DeadRow } from '../queueApi'
import { actionsCell, deadColumns, errorCell, type QueueGridContext } from '../queueGrid'

const row: DeadRow = {
  id: 7,
  entityAnalysisModelGuid: 'model-guid',
  attempts: 3,
  lastError: 'The model failed',
  enqueuedBy: 'worker',
  createdDate: '2026-02-02T10:00:00',
}

function context(): QueueGridContext {
  return { t: (key) => key, dateTime: (value) => `at ${value}`, requeue: vi.fn(), remove: vi.fn() }
}

describe('the dead queue columns', () => {
  it('draws a requeue and a delete button per row with the test ids the page is driven by', () => {
    const subject = context()
    const cell = actionsCell(row, subject)
    const requeue = cell.querySelector('[data-testid="queue-requeue-7"]') as HTMLButtonElement
    const remove = cell.querySelector('[data-testid="queue-delete-7"]') as HTMLButtonElement

    requeue.click()
    remove.click()

    expect(subject.requeue).toHaveBeenCalledWith(7)
    expect(subject.remove).toHaveBeenCalledWith(7)
  })

  it('shows the last error as text and an empty one as nothing', () => {
    expect(errorCell(row).textContent).toBe('The model failed')
    expect(errorCell({ ...row, lastError: null }).textContent).toBe('')
  })

  it('offers a column for each figure of a dead row and formats the created date', () => {
    const columns = deadColumns(context())

    expect(columns.map((c) => c.field)).toEqual([
      'entityAnalysisModelGuid',
      'attempts',
      'lastError',
      'enqueuedBy',
      'createdDate',
      '',
    ])
    expect(columns[4]!.format!(row.createdDate)).toBe('at 2026-02-02T10:00:00')
  })
})
