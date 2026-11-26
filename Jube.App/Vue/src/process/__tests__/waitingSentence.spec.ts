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
import { waitKinds, type SearchRow } from '../searchApi'
import { waitingSentence } from '../waitingSentence'

const t: Translate = (key, params) => `${key}${params === undefined ? '' : JSON.stringify(params)}`

function row(overrides: Partial<SearchRow>): SearchRow {
  return {
    instanceId: 1,
    definitionKey: 'onboard',
    definitionName: null,
    businessKey: 'B-1',
    caseId: null,
    caseKeyValue: null,
    stateId: 1,
    stepName: null,
    waitingOnKindId: null,
    waitingOnName: null,
    waitingSince: null,
    dueDate: null,
    overdue: false,
    hasIncident: false,
    startedUser: 'u',
    createdDate: '2026-01-01T00:00:00Z',
    endedDate: null,
    outcome: null,
    mirroredDate: null,
    ...overrides,
  }
}

describe('waitingSentence', () => {
  it('names the role being waited on', () => {
    expect(
      waitingSentence(t, 'en', row({ waitingOnKindId: waitKinds.role, waitingOnName: 'Analyst' })),
    ).toBe('processInstances.waitingRole{"name":"Analyst"}')
  })

  it('names the person being waited on', () => {
    expect(
      waitingSentence(t, 'en', row({ waitingOnKindId: waitKinds.person, waitingOnName: 'Ada' })),
    ).toBe('processInstances.waitingPerson{"name":"Ada"}')
  })

  it('says a timer or a message is awaited without a name', () => {
    expect(waitingSentence(t, 'en', row({ waitingOnKindId: waitKinds.timer }))).toBe(
      'processInstances.waitingTimer',
    )
    expect(waitingSentence(t, 'en', row({ waitingOnKindId: waitKinds.message }))).toBe(
      'processInstances.waitingMessage',
    )
  })

  it('says nothing is awaited when the kind is absent or nothing', () => {
    expect(waitingSentence(t, 'en', row({}))).toBe('processInstances.waitingNothing')
    expect(waitingSentence(t, 'en', row({ waitingOnKindId: waitKinds.nothing }))).toBe(
      'processInstances.waitingNothing',
    )
  })

  it('appends the step name and how long the wait has lasted', () => {
    const since = new Date(Date.now() - 5 * 60_000).toISOString()

    expect(
      waitingSentence(
        t,
        'en',
        row({ waitingOnKindId: waitKinds.timer, stepName: 'Review', waitingSince: since }),
      ),
    ).toBe(
      'processInstances.waitingTimer: Review, processInstances.waitingFor{"duration":"5 minutes"}',
    )
  })
})
