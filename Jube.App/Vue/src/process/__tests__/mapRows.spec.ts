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
import { mapRowsOf, type MapHost, type MapNode, type ProcessMap } from '../mapApi'

function node(id: string, kindId: number, name: string): MapNode {
  return { id, kindId, name, detail: null, enabled: true, running: 0, runs24Hours: 0 }
}

const workflowBinding: MapHost = {
  hostKindId: 2,
  hostName: 'Cases',
  workflowName: 'Cases',
  starts: 'Decides closing the case',
  processKey: 'close',
  enabled: true,
  running: 0,
  runs24Hours: 0,
}

const map: ProcessMap = {
  nodes: [
    node('model:m', 1, 'Payments'),
    node('workflow:1', 2, 'Cases'),
    node('status:s', 3, 'Escalated'),
    node('status:idle', 3, 'Parked'),
    node('form:f', 4, 'Intake'),
    node('process:review', 8, 'review'),
    node('process:close', 8, 'close'),
  ],
  edges: [
    { from: 'model:m', to: 'workflow:1', label: null },
    { from: 'workflow:1', to: 'process:close', label: 'Decides closing the case' },
    { from: 'workflow:1', to: 'status:s', label: null },
    { from: 'workflow:1', to: 'status:idle', label: null },
    { from: 'workflow:1', to: 'form:f', label: null },
    { from: 'status:s', to: 'process:review', label: 'Decides moving the status' },
  ],
  hosts: [
    workflowBinding,
    {
      hostKindId: 3,
      hostName: 'Escalated',
      workflowName: 'Cases',
      starts: 'Decides moving the status',
      processKey: 'review',
      enabled: true,
      running: 1,
      runs24Hours: 4,
    },
  ],
}

describe('mapRowsOf', () => {
  it('lists every attachment the server returns, workflow level bindings included', () => {
    const rows = mapRowsOf(map, false)

    expect(rows.map((row) => row.processKey)).toEqual(['close', 'review'])
    expect(rows.every((row) => row.attached)).toBe(true)
  })

  it('adds each workflow item with no process once, under its workflow, for the coverage view', () => {
    const rows = mapRowsOf(map, true).filter((row) => !row.attached)

    expect(rows.map((row) => row.hostName)).toEqual(['Parked', 'Intake'])
    expect(rows.every((row) => row.workflowName === 'Cases' && row.processKey === '')).toBe(true)
  })
})
