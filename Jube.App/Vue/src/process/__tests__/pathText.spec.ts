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
import type { Translate } from '../diagramText'
import { plainState } from '../pathText'

const t: Translate = (key, params) =>
  params === undefined ? key : `${key}${JSON.stringify(params)}`
const minutesAgo = (minutes: number) => new Date(Date.now() - minutes * 60_000).toISOString()
const minutesAhead = (minutes: number) =>
  new Date(Date.now() + minutes * 60_000 + 30_000).toISOString()

describe('plainState', () => {
  it('is empty when nothing is known about the step', () => {
    expect(plainState(t, undefined, 'en')).toBe('')
  })

  it('is empty for a pending or skipped step', () => {
    expect(plainState(t, { state: 'pending' }, 'en')).toBe('')
    expect(plainState(t, { state: 'skipped' }, 'en')).toBe('')
  })

  it('says how long ago a step finished, or that it just did', () => {
    expect(plainState(t, { state: 'done' }, 'en')).toBe('processDiagram.states.doneNow')
    expect(plainState(t, { state: 'done', endedAt: minutesAgo(3) }, 'en')).toBe(
      'processDiagram.states.done{"duration":"3 minutes"}',
    )
  })

  it('names the failure when there is one', () => {
    expect(plainState(t, { state: 'failed', failure: 'no route' }, 'en')).toBe(
      'processDiagram.states.failed{"message":"no route"}',
    )
    expect(plainState(t, { state: 'failed' }, 'en')).toBe('processDiagram.states.failedPlain')
  })

  it('says who a waiting step waits on, with how long, and flags it overdue', () => {
    expect(
      plainState(
        t,
        {
          state: 'waiting',
          waitingKind: 'role',
          waitingName: 'Analyst',
          since: minutesAgo(5),
          overdue: true,
        },
        'en',
      ),
    ).toBe(
      'processDiagram.states.waitingRole{"name":"Analyst"}, processInstances.waitingFor{"duration":"5 minutes"}, processDiagram.states.overdue',
    )
  })

  it('says how long remains until the due date when the step is not overdue', () => {
    expect(
      plainState(t, { state: 'waiting', waitingKind: 'timer', due: minutesAhead(3) }, 'en'),
    ).toBe('processDiagram.states.waitingTimer, caseProcess.dueIn{"duration":"3 minutes"}')
  })

  it('uses the person, message and unnamed forms', () => {
    expect(
      plainState(t, { state: 'waiting', waitingKind: 'person', waitingName: 'Ada' }, 'en'),
    ).toBe('processDiagram.states.waitingPerson{"name":"Ada"}')
    expect(plainState(t, { state: 'waiting', waitingKind: 'message' }, 'en')).toBe(
      'processDiagram.states.waitingMessage',
    )
    expect(plainState(t, { state: 'waiting' }, 'en')).toBe('processDiagram.states.waiting')
  })
})
