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
import type { Translate } from '../../cases/duration'
import { dueCell, taskColumns, taskRow, type TaskGridRow } from '../taskGrid'
import type { ProcessTask } from '../taskApi'
import { formatWhen } from '../instanceApi'

const t: Translate = (key, params) =>
  params === undefined ? key : `${key}${JSON.stringify(params)}`
const context = { t, locale: 'en' }

function task(patch: Partial<ProcessTask> = {}): ProcessTask {
  return {
    taskId: 't-1',
    name: 'Review',
    created: '2026-03-01T10:00:00Z',
    instanceId: 7,
    definitionKey: 'onboard',
    definitionName: 'Onboarding',
    businessKey: 'BK-1',
    caseId: null,
    caseKey: null,
    caseKeyValue: null,
    caseWorkflowFormId: null,
    formName: null,
    assignee: null,
    claimedByMe: false,
    decisionRequestId: null,
    decisionKind: null,
    dueDate: null,
    overdue: false,
    offersOutcome: false,
    subject: null,
    ...patch,
  }
}

describe('taskRow', () => {
  it('labels the process by name, falling back to the key', () => {
    expect(taskRow(task(), context).process).toBe('Onboarding')
    expect(taskRow(task({ definitionName: null }), context).process).toBe('onboard')
  })

  it('says what the task is about: the case number, else the subject, else the business key', () => {
    expect(taskRow(task({ caseId: 9041 }), context).about).toBe(
      'processTasks.caseNumber{"id":9041}',
    )
    expect(taskRow(task({ subject: 'Ada Lovelace' }), context).about).toBe('Ada Lovelace')
    expect(taskRow(task(), context).about).toBe('BK-1')
  })

  it('shows the assignee, or that the task is unclaimed', () => {
    expect(taskRow(task({ assignee: 'ada' }), context).heldBy).toBe('ada')
    expect(taskRow(task(), context).heldBy).toBe('processTasks.unclaimed')
  })

  it('formats the created time and shows no due text without a due date', () => {
    const row = taskRow(task(), context)

    expect(row.createdText).toBe(formatWhen('2026-03-01T10:00:00Z', 'en'))
    expect(row.dueText).toBe('')
  })

  it('shows the due date, or the word overdue when it has passed', () => {
    expect(taskRow(task({ dueDate: '2026-03-02T10:00:00Z' }), context).dueText).toBe(
      formatWhen('2026-03-02T10:00:00Z', 'en'),
    )
    expect(taskRow(task({ dueDate: '2026-03-02T10:00:00Z', overdue: true }), context).dueText).toBe(
      'processTasks.overdue',
    )
  })
})

describe('dueCell', () => {
  it('is empty when there is no due date', () => {
    const cell = dueCell(taskRow(task(), context))

    expect(cell.textContent).toBe('')
    expect(cell.dataset.testid).toBeUndefined()
  })

  it('shows the due text under a test id for the task', () => {
    const cell = dueCell(taskRow(task({ dueDate: '2026-03-02T10:00:00Z' }), context))

    expect(cell.dataset.testid).toBe('task-due-t-1')
    expect(cell.className).toBe('')
  })

  it('marks an overdue task as an error badge', () => {
    const cell = dueCell(taskRow(task({ dueDate: '2026-03-02T10:00:00Z', overdue: true }), context))

    expect(cell.className).toBe('badge badge-error badge-sm')
    expect(cell.textContent).toBe('processTasks.overdue')
  })
})

describe('taskColumns', () => {
  it('lists the task, process, about, held by, created, due and a pinned action column in order', () => {
    const columns = taskColumns(context, {
      task: () => document.createElement('i'),
      about: () => document.createElement('b'),
    })

    expect(columns.map((column) => column.field)).toEqual([
      'name',
      'process',
      'about',
      'heldBy',
      'createdText',
      'dueText',
      '',
    ])
    expect(columns.at(-1)).toMatchObject({ pinned: true })
    expect(columns.at(-1)!.actions!({})).toEqual([{ id: 'open', label: 'processTasks.open' }])
  })

  it('draws the task and about columns with the supplied cells and the process with its key as the tooltip', () => {
    const cells = {
      task: vi.fn(() => document.createElement('i')),
      about: vi.fn(() => document.createElement('b')),
    }
    const columns = taskColumns(context, cells)
    const row = taskRow(task(), context) as TaskGridRow

    expect(columns[0]!.draw!(row).tagName).toBe('I')
    expect(columns[2]!.draw!(row).tagName).toBe('B')
    expect(cells.task).toHaveBeenCalledWith(row)

    const process = columns[1]!.draw!(row) as HTMLElement

    expect(process.textContent).toBe('Onboarding')
    expect(process.title).toBe('onboard')
  })
})
