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
import type { ProcessTask } from '../../process/taskApi'
import {
  dueText,
  instruction,
  instructionTitle,
  ordered,
  processName,
  sinceText,
  taskHolder,
  waitingColumns,
  type WaitingContext,
  type WaitingItem,
} from '../waitingGrid'

const texts: Record<string, string> = {
  'cases.time.in': 'in {duration}',
  'cases.time.overdue': '{duration} overdue',
  'cases.time.minutes': '{n} min',
  'cases.time.hours': '{n} h',
  'cases.time.days': '{n} d',
  'cases.needsAction.ago': '{duration} ago',
  'cases.needsAction.justNow': 'Just now',
  'cases.needsAction.heldBy': 'Held by {name}',
  'cases.needsAction.overdue': 'Overdue',
}

const now = Date.parse('2026-11-20T12:00:00Z')

const context: WaitingContext = {
  t: (key, params) =>
    (texts[key] ?? key).replace(/\{(\w+)\}/g, (_, name) => String(params?.[name] ?? '')),
  number: (value) => String(value),
  nowMs: now,
}

function task(patch: Partial<ProcessTask>): ProcessTask {
  return {
    taskId: 't1',
    name: 'Review',
    created: '2026-11-20T09:00:00Z',
    instanceId: 1,
    definitionKey: 'review',
    businessKey: 'b',
    caseId: 1,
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

function item(patch: Partial<WaitingItem>): WaitingItem {
  return {
    rowId: 'r1',
    kind: 'task',
    key: 'ACC-1',
    href: '/cases/1',
    what: 'Do it',
    title: null,
    kindLabel: '',
    process: 'Review',
    dueIso: null,
    overdue: false,
    sinceIso: null,
    who: null,
    taskId: 'r1',
    modelId: null,
    ...patch,
  }
}

describe('waitingGrid', () => {
  it('prefers the description, then the subject, then the name, and titles a described task', () => {
    expect(instruction(task({ description: 'Call back', subject: 'S' }))).toBe('Call back')
    expect(instructionTitle(task({ description: 'Call back', subject: 'S' }))).toBe('S')
    expect(instruction(task({ subject: 'S' }))).toBe('S')
    expect(instruction(task({}))).toBe('Review')
    expect(instructionTitle(task({ description: '  ' }))).toBeNull()
  })

  it('names the process by its definition name, falling back to the key', () => {
    expect(processName(task({ definitionName: 'Breach review' }))).toBe('Breach review')
    expect(processName(task({ definitionName: null }))).toBe('review')
  })

  it('orders by urgency without changing the input', () => {
    const input = [
      task({ taskId: 'b', created: '2026-11-02T00:00:00Z' }),
      task({ taskId: 'a', overdue: true }),
    ]

    expect(ordered(input).map((row) => row.taskId)).toEqual(['a', 'b'])
    expect(input[0]!.taskId).toBe('b')
  })

  it('names the holder only when someone else holds the task', () => {
    expect(taskHolder(task({ assignee: 'sam' }), context.t)).toBe('Held by sam')
    expect(taskHolder(task({ assignee: 'alex', claimedByMe: true }), context.t)).toBeNull()
  })

  it('writes the due time relative to now, and the waiting time as ago', () => {
    expect(dueText(item({ dueIso: '2026-11-20T14:00:00Z' }), context)).toBe('in 2 h')
    expect(dueText(item({ dueIso: '2026-11-20T11:00:00Z' }), context)).toBe('1 h overdue')
    expect(dueText(item({}), context)).toBe('')
    expect(sinceText('2026-11-20T09:00:00Z', context)).toBe('3 h ago')
    expect(sinceText('2026-11-20T11:59:50Z', context)).toBe('Just now')
    expect(sinceText(null, context)).toBe('')
  })

  it('has the case columns for cases and adds kind for models', () => {
    const fields = (mode: 'cases' | 'models') =>
      waitingColumns(mode, context, () => undefined).map((column) => column.field)

    expect(fields('cases')).toEqual([
      'key',
      'what',
      'process',
      'dueIso',
      'sinceIso',
      'who',
      'actions',
    ])
    expect(fields('models')).toEqual([
      'key',
      'kindLabel',
      'what',
      'process',
      'dueIso',
      'sinceIso',
      'who',
      'actions',
    ])
  })

  it('draws a key link that opens through the callback on a plain click only', () => {
    const opened: string[] = []
    const column = waitingColumns('cases', context, (row) => opened.push(row.rowId))[0]!
    const link = column.draw!(item({})) as HTMLAnchorElement

    expect(link.getAttribute('href')).toBe('/cases/1')

    link.addEventListener('click', (event) => event.preventDefault())
    link.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, ctrlKey: true }))
    expect(opened).toEqual([])

    link.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true }))
    expect(opened).toEqual(['r1'])
  })

  it('draws the Overdue badge only for an overdue row', () => {
    const column = waitingColumns('cases', context, () => undefined).find(
      (candidate) => candidate.field === 'dueIso',
    )!

    expect(
      column.draw!(item({ overdue: true, dueIso: '2026-11-20T11:00:00Z' })).textContent,
    ).toContain('Overdue')
    expect(column.draw!(item({ dueIso: '2026-11-20T14:00:00Z' })).textContent).not.toContain(
      'Overdue',
    )
  })
})
