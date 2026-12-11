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
import { formatWhen, historyMarkers, stateClass, type ProcessInstanceDetail } from '../instanceApi'

function detail(patch: Partial<ProcessInstanceDetail> = {}): ProcessInstanceDetail {
  return {
    instance: {
      instanceId: 1,
      definitionKey: 'review',
      businessKey: 'c1',
      startedUser: 'alice',
      hookId: null,
      createdDate: '2026-11-17T09:00:00Z',
      state: 'ACTIVE',
      endTime: null,
    },
    diagramXml: '<x/>',
    versionNumber: 1,
    activities: [],
    incidents: [],
    steps: [],
    variables: [],
    engineReachable: true,
    ...patch,
  }
}

const activity = (activityId: string, endTime: string | null, cancelled = false) => ({
  activityId,
  name: null,
  type: 'serviceTask',
  cancelled,
  startTime: '2026-11-17T09:00:00Z',
  endTime,
})

describe('history markers', () => {
  it('marks finished, running and failed activities apart', () => {
    const markers = historyMarkers(
      detail({
        activities: [
          activity('Start', '2026-11-17T09:00:01Z'),
          activity('Score', '2026-11-17T09:00:02Z'),
          activity('Wait', null),
        ],
        incidents: [
          {
            id: 'i',
            type: 'failedExternalTask',
            message: null,
            activityId: 'Score',
            timestamp: null,
            open: true,
            canRetry: false,
          },
        ],
      }),
    )

    expect(markers.completed).toEqual(['Start'])
    expect(markers.active).toEqual(['Wait'])
    expect(markers.incident).toEqual(['Score'])
  })

  it('ignores cancelled activities and resolved incidents', () => {
    const markers = historyMarkers(
      detail({
        activities: [
          activity('A', '2026-11-17T09:00:02Z', true),
          activity('B', '2026-11-17T09:00:02Z'),
        ],
        incidents: [
          {
            id: 'i',
            type: 'x',
            message: null,
            activityId: 'B',
            timestamp: null,
            open: false,
            canRetry: false,
          },
        ],
      }),
    )

    expect(markers).toEqual({ completed: ['B'], active: [], incident: [] })
  })

  it('shows an activity that ran again and is now active as active only', () => {
    const markers = historyMarkers(
      detail({ activities: [activity('Loop', '2026-11-17T09:00:02Z'), activity('Loop', null)] }),
    )

    expect(markers.active).toEqual(['Loop'])
    expect(markers.completed).toEqual([])
  })
})

describe('presentation', () => {
  it('colours the engine states apart and treats the unknown as neutral', () => {
    expect(stateClass('ACTIVE')).not.toBe(stateClass('COMPLETED'))
    expect(stateClass('EXTERNALLY_TERMINATED')).toBe(stateClass('INTERNALLY_TERMINATED'))
    expect(stateClass('UNKNOWN')).toBe('badge-ghost')
  })

  it('formats a date in the locale and nothing for no date', () => {
    expect(formatWhen(null, 'en')).toBe('')
    expect(formatWhen('2026-11-17T09:00:00Z', 'en')).toMatch(/^17 Nov 2026, \d{2}:00$/)
  })
})
