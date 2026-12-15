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
import { buildInstanceDetails, taskDetails } from '../useDiagramDetails'
import type { ProcessInstanceDetail } from '../instanceApi'
import type { ProcessTask } from '../taskApi'
import type { SearchRow } from '../searchApi'

function instance(patch: Partial<ProcessInstanceDetail> = {}): ProcessInstanceDetail {
  return {
    instance: {
      instanceId: 7,
      definitionKey: 'review',
      businessKey: 'c1',
      startedUser: 'svc',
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

const task = {
  taskId: 't1',
  name: 'Review',
  created: '2026-11-17T09:30:00Z',
  instanceId: 7,
  assignee: 'ann',
  dueDate: '2026-11-18T09:30:00Z',
  overdue: true,
  description: 'Check it',
} as ProcessTask

describe('buildInstanceDetails', () => {
  it('marks done, waiting, skipped and failed elements and adds the ledger', () => {
    const details = buildInstanceDetails(
      instance({
        activities: [
          {
            activityId: 'A',
            name: 'A',
            type: 'serviceTask',
            cancelled: false,
            startTime: null,
            endTime: '2026-11-17T09:00:01Z',
          },
          {
            activityId: 'B',
            name: 'Review',
            type: 'userTask',
            cancelled: false,
            startTime: null,
            endTime: null,
          },
          {
            activityId: 'C',
            name: 'C',
            type: 'serviceTask',
            cancelled: true,
            startTime: null,
            endTime: null,
          },
          {
            activityId: 'D',
            name: 'D',
            type: 'serviceTask',
            cancelled: false,
            startTime: null,
            endTime: null,
          },
        ],
        incidents: [
          {
            id: 'i',
            type: 't',
            message: 'boom',
            activityId: 'D',
            timestamp: null,
            open: true,
            canRetry: false,
          },
        ],
        steps: [
          {
            topic: 'x',
            activityId: 'D',
            status: 4,
            attempts: 3,
            errorCode: 'StepFailed',
            startedDate: '2026-11-17T09:00:00Z',
            finishedDate: null,
            acknowledgedDate: null,
            correlationId: null,
          },
        ],
      }),
      [task],
    )

    expect(details.A?.state).toBe('done')
    expect(details.B).toMatchObject({
      state: 'waiting',
      waitingKind: 'person',
      waitingName: 'ann',
      overdue: true,
      instruction: 'Check it',
    })
    expect(details.C?.state).toBe('skipped')
    expect(details.D).toMatchObject({
      state: 'failed',
      failure: 'boom',
      attempts: 3,
      stepStatus: 4,
      errorCode: 'StepFailed',
    })
    expect(details.Z).toBeUndefined()
  })

  it('takes who a timer or reply waits on from the search row', () => {
    const row = {
      instanceId: 7,
      stepName: 'Wait',
      waitingOnKindId: 4,
      waitingOnName: null,
      waitingSince: '2026-11-17T10:00:00Z',
      dueDate: null,
      overdue: false,
    } as SearchRow

    const details = buildInstanceDetails(
      instance({
        activities: [
          {
            activityId: 'W',
            name: 'Wait',
            type: 'intermediateTimer',
            cancelled: false,
            startTime: null,
            endTime: null,
          },
        ],
      }),
      [],
      row,
    )

    expect(details.W).toMatchObject({
      state: 'waiting',
      waitingKind: 'message',
      since: '2026-11-17T10:00:00Z',
    })
  })

  it('describes only the task element when there is no instance', () => {
    expect(taskDetails(task, 'B').B?.state).toBe('waiting')
  })
})
