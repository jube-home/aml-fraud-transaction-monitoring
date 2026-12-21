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

import { afterEach, describe, expect, it } from 'vitest'
import { stubApi } from '../../cases/checklist/__tests__/support'
import { processApprovalSource } from '../processApprovalSource'
import type { Caller, ProcessDefinition } from '../processApi'

let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  api?.restore()
  api = undefined
})

const definition: ProcessDefinition = {
  id: 7,
  definitionKey: 'review',
  kind: 1,
  name: 'Review',
  latestVersionNumber: 2,
  latestStatus: 2,
  approvedVersionNumber: 1,
  createdUser: 'alice',
  createdDate: null,
}

function version(id: number, number: number, status: number, patch: Record<string, unknown> = {}) {
  return {
    id,
    processDefinitionId: 7,
    definitionKey: 'review',
    kind: 1,
    versionNumber: number,
    status,
    createdUser: 'alice',
    createdDate: '2026-11-01T10:00:00Z',
    submittedUser: status === 1 ? null : 'alice',
    submittedDate: null,
    decidedUser: null,
    decidedDate: null,
    decisionReason: null,
    ...patch,
  }
}

function sourceFor(caller: Caller, versions: object[], submitted: number[] = []) {
  api = stubApi([
    ['GET', /\/api\/ProcessDefinition\/7\/Versions$/, () => ({ status: 200, body: versions })],
  ])

  return processApprovalSource({
    definition,
    caller: () => caller,
    t: (key: string) => key,
    submit: (version) => submitted.push(version.id),
    open: () => undefined,
  })
}

const bob: Caller = { userName: 'bob', permissions: [44] }
const alice: Caller = { userName: 'alice', permissions: [44, 81] }

describe('processApprovalSource', () => {
  it('reports the newest version as the one waiting, with the approved one as the running version', async () => {
    const source = sourceFor(bob, [version(10, 1, 3, { decidedUser: 'carol' }), version(11, 2, 2)])
    const status = await source.status()

    expect(status).toMatchObject({
      currentVersion: 2,
      effectiveVersion: 1,
      pending: true,
      rejected: false,
      draft: false,
      canApprove: true,
      approvalsRequired: 1,
    })
  })

  it('does not let the person who submitted a version approve it, and offers them a retract', async () => {
    const source = sourceFor(alice, [version(11, 2, 2)])
    const status = await source.status()
    const rows = source.rows!(status, [], await source.versions())

    expect(status.canApprove).toBe(false)
    expect(source.actions!(rows[0]!).map((action) => action.id)).toEqual(['retract', 'open'])
  })

  it('offers an approver approve and reject on the pending row only', async () => {
    const source = sourceFor(bob, [version(10, 1, 3, { decidedUser: 'carol' }), version(11, 2, 2)])
    const status = await source.status()
    const rows = source.rows!(status, [], await source.versions())

    expect(rows.map((row) => row.version)).toEqual([2, 1])
    expect(rows[0]!.pending).toBe(true)
    expect(source.actions!(rows[0]!).map((action) => action.id)).toEqual([
      'approve',
      'reject',
      'open',
    ])
    expect(source.actions!(rows[1]!).map((action) => action.id)).toEqual(['open'])
  })

  it('shows a draft as a draft and hands its submit to the host instead of deciding it', async () => {
    const submitted: number[] = []
    const source = sourceFor(alice, [version(11, 2, 1)], submitted)
    const status = await source.status()
    const rows = source.rows!(status, [], await source.versions())

    expect(status.draft).toBe(true)
    expect(source.actions!(rows[0]!).map((action) => action.id)).toEqual(['submit', 'open'])
    expect(source.custom!('submit', rows[0]!)).toBe(true)
    expect(source.custom!('approve', rows[0]!)).toBe(false)
    expect(submitted).toEqual([11])
  })

  it('approves, rejects with its reason and retracts through the process endpoints', async () => {
    const source = sourceFor(bob, [version(11, 2, 2)])

    await source.status()
    api!.restore()
    api = stubApi([
      ['POST', /\/Version\/11\/Approve$/, () => ({ status: 200, body: {} })],
      ['POST', /\/Version\/11\/Reject$/, () => ({ status: 200, body: {} })],
      ['POST', /\/Version\/11\/Retract$/, () => ({ status: 200, body: {} })],
    ])

    await source.decide('Approve', 2, null)
    await source.decide('Reject', 2, 'Calls the wrong agent.')
    await source.act('Retract', null)

    expect(api.calls.map((call) => [call.method, call.path.replace(/.*Version\//, '')])).toEqual([
      ['POST', '11/Approve'],
      ['POST', '11/Reject'],
      ['POST', '11/Retract'],
    ])
    expect(api.calls[1]!.body).toEqual({ reason: 'Calls the wrong agent.' })
    expect(source.noteRequired).toEqual(['Reject'])
  })
})
