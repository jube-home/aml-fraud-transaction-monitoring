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
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import type { Translate } from '../../cases/duration'
import {
  attentionCell,
  instanceAge,
  instanceColumns,
  instanceRow,
  instanceStateBadge,
  instanceWaiting,
  type InstanceGridRow,
} from '../instanceGrid'
import { searchRowState, waitKinds, type SearchRow } from '../searchApi'
import { formatWhen } from '../instanceApi'

const t: Translate = (key, params) =>
  params === undefined ? key : `${key}${JSON.stringify(params)}`
const context = { t, locale: 'en' }

function search(patch: Partial<SearchRow> = {}): SearchRow {
  return {
    instanceId: 5,
    definitionKey: 'onboard',
    definitionName: 'Onboarding',
    businessKey: 'BK-1',
    caseId: null,
    caseKeyValue: null,
    stateId: searchRowState.running,
    stepName: 'Review',
    waitingOnKindId: null,
    waitingOnName: null,
    waitingSince: null,
    dueDate: null,
    overdue: false,
    hasIncident: false,
    startedUser: 'ada',
    createdDate: '2026-03-01T10:00:00Z',
    endedDate: null,
    outcome: null,
    mirroredDate: null,
    ...patch,
  }
}

beforeEach(() => {
  document.body.innerHTML = ''
})

afterEach(() => {
  document.body.innerHTML = ''
})

describe('instanceAge', () => {
  it('measures a finished instance from its start to its end', () => {
    expect(instanceAge(search({ endedDate: '2026-03-01T10:10:00Z' }), t)).toBe(
      'processStatus.durations.minutes{"n":10}',
    )
  })

  it('never goes negative when the end precedes the start', () => {
    expect(instanceAge(search({ endedDate: '2026-02-01T10:00:00Z' }), t)).toBe(
      'processStatus.durations.seconds{"n":0}',
    )
  })
})

describe('instanceWaiting', () => {
  it('is empty when not waiting on anything or when the instance is not running', () => {
    expect(instanceWaiting(search(), t)).toBe('')
    expect(
      instanceWaiting(
        search({ waitingOnKindId: waitKinds.role, stateId: searchRowState.completed }),
        t,
      ),
    ).toBe('')
  })

  it('names the kind, with the name when there is one', () => {
    expect(instanceWaiting(search({ waitingOnKindId: waitKinds.timer }), t)).toBe(
      'processSearch.waiting.3',
    )
    expect(
      instanceWaiting(search({ waitingOnKindId: waitKinds.role, waitingOnName: 'Analyst' }), t),
    ).toBe('processSearch.waiting.1: Analyst')
  })
})

describe('instanceRow', () => {
  it('shows step and due for a running instance and no result', () => {
    const row = instanceRow(search({ dueDate: '2026-03-02T10:00:00Z', outcome: 'x' }), context)

    expect(row.process).toBe('Onboarding')
    expect(row.step).toBe('Review')
    expect(row.due).toBe(formatWhen('2026-03-02T10:00:00Z', 'en'))
    expect(row.result).toBe('')
  })

  it('shows the outcome and no step or due for a finished instance', () => {
    const row = instanceRow(
      search({
        stateId: searchRowState.completed,
        dueDate: '2026-03-02T10:00:00Z',
        outcome: 'Approved',
        definitionName: null,
      }),
      context,
    )

    expect(row.process).toBe('onboard')
    expect(row.step).toBe('')
    expect(row.due).toBe('')
    expect(row.result).toBe('Approved')
  })

  it('is about the case key value when there is one, else the business key', () => {
    expect(instanceRow(search({ caseKeyValue: 'ACC-1' }), context).about).toBe('ACC-1')
    expect(instanceRow(search(), context).about).toBe('BK-1')
  })

  it('flags an incident above overdue, and overdue only while running', () => {
    expect(instanceRow(search({ hasIncident: true, overdue: true }), context).attention).toBe(
      'incident',
    )
    expect(instanceRow(search({ overdue: true }), context).attention).toBe('overdue')
    expect(
      instanceRow(search({ overdue: true, stateId: searchRowState.completed }), context).attention,
    ).toBe('')
  })
})

describe('instanceStateBadge', () => {
  it('is info for running, success for completed and warning for cancelled', () => {
    expect(instanceStateBadge(searchRowState.running, t)).toEqual({
      label: 'processSearch.rowStates.RUNNING',
      tone: 'info',
    })
    expect(instanceStateBadge(searchRowState.completed, t)).toEqual({
      label: 'processSearch.rowStates.COMPLETED',
      tone: 'success',
    })
    expect(instanceStateBadge(searchRowState.cancelled, t)).toEqual({
      label: 'processSearch.rowStates.CANCELLED',
      tone: 'warning',
    })
  })
})

describe('attentionCell', () => {
  const rowOf = (patch: Partial<SearchRow>) =>
    instanceRow(search(patch), context) as InstanceGridRow

  it('is empty when nothing needs attention', () => {
    expect(attentionCell(rowOf({}), t).children).toHaveLength(0)
  })

  it('has an incident badge and an overdue badge, each with a test id for the instance', () => {
    const cell = attentionCell(rowOf({ hasIncident: true, overdue: true }), t)

    expect([...cell.children].map((child) => (child as HTMLElement).dataset.testid)).toEqual([
      'search-incident-5',
      'search-overdue-5',
    ])
  })

  it('leaves out the overdue badge once the instance has finished', () => {
    expect(
      attentionCell(rowOf({ overdue: true, stateId: searchRowState.completed }), t).children,
    ).toHaveLength(0)
  })
})

describe('instanceColumns', () => {
  it('omits the process column unless a cell is supplied for it', () => {
    expect(instanceColumns(context).map((column) => column.field)).not.toContain('process')
    expect(instanceColumns(context, { process: () => document.createElement('i') })[0]!.field).toBe(
      'process',
    )
  })

  it('draws the about column with the supplied cell, and plainly without one', () => {
    const plain = instanceColumns(context).find((column) => column.field === 'about')!
    const drawn = instanceColumns(context, { about: () => document.createElement('b') }).find(
      (column) => column.field === 'about',
    )!

    expect(plain.draw).toBeUndefined()
    expect(drawn.draw!({}).tagName).toBe('B')
  })

  it('ends with a pinned open action and badges the state column', () => {
    const columns = instanceColumns(context)

    expect(columns.at(-1)!.actions!({})).toEqual([{ id: 'open', label: 'processSearch.open' }])
    expect(
      columns.find((column) => column.field === 'stateId')!.badge!(searchRowState.running),
    ).toMatchObject({ tone: 'info' })
  })
})
