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

import { beforeEach, describe, expect, it, vi } from 'vitest'

const api = vi.hoisted(() => ({
  approve: vi.fn(),
  reject: vi.fn(),
  retract: vi.fn(),
  resubmit: vi.fn(),
}))

vi.mock('../api', () => ({ suppressionApi: api }))

import { ApiError } from '../../api/useApi'
import { suppressionApprovalSource, suppressionRows, suppressionStatus } from '../approvalSource'
import type { CaseSuppression } from '../types'

function item(patch: Partial<CaseSuppression> = {}): CaseSuppression {
  return {
    id: 5,
    overrideKey: 'IpAddress',
    stateId: 1,
    version: 2,
    approvalsRequired: 2,
    approvalsRecorded: 1,
    canDecide: true,
    canApprove: true,
    canRetract: false,
    canResubmit: false,
    createdUser: 'maker',
    approvals: [
      {
        id: 1,
        suppressionVersion: 1,
        decisionId: 2,
        note: 'No',
        createdUser: 'sam',
        createdDate: '2026-11-01T00:00:00Z',
      },
    ],
    ...patch,
  } as CaseSuppression
}

const text = {
  decision: (id: number) => `decision ${id}`,
  approve: 'Approve',
  reject: 'Reject',
  retract: 'Retract',
  resubmit: 'Resubmit',
  expiryInvalid: 'Expiry must be in the future',
  failed: 'Failed',
}

const expiry = () => ({ value: '2099-01-01T00:00:00Z', valid: true })

beforeEach(() => {
  for (const call of Object.values(api)) call.mockReset().mockResolvedValue({})
})

describe('suppressionApprovalSource', () => {
  it('maps the state, maker and counts', () => {
    expect(suppressionStatus(item())).toMatchObject({
      pending: true,
      rejected: false,
      draft: false,
      currentVersion: 2,
      effectiveVersion: null,
      makerUser: 'maker',
      approvalsRecorded: 1,
      approvalsRequired: 2,
      canApprove: true,
    })
    expect(suppressionStatus(item({ stateId: 2 }))).toMatchObject({ effectiveVersion: 2 })
    expect(suppressionStatus(item({ stateId: 3 }))).toMatchObject({ rejected: true })
    expect(suppressionStatus(item({ stateId: 4 }))).toMatchObject({ draft: true })
  })

  it('puts the current request above the decisions and has no versions', async () => {
    const source = suppressionApprovalSource(item(), text, expiry)
    const rows = suppressionRows(item(), text.decision)

    expect(rows[0]).toMatchObject({ pending: false, decision: '' })
    expect(rows[1]).toMatchObject({ decision: 'decision 2', note: 'No', by: 'sam' })
    expect(await source.versions()).toEqual([])
    expect(source.actions!(rows[0]!)).toEqual([])
    expect(source.actions!(rows[1]!)).toEqual([])
  })

  it('offers no decision as a row action whoever the caller is', () => {
    const blocked = item({ canApprove: false, applyBlockId: 4, applyBlockPermissionId: 2 })
    const source = suppressionApprovalSource(blocked, text, expiry)
    const row = suppressionRows(blocked, text.decision)[0]!

    expect(source.actions!(row)).toEqual([])
    expect(suppressionStatus(blocked)).toMatchObject({ pending: true, canApprove: true })

    const own = item({ canDecide: false, canApprove: false, decideBlockId: 3 })

    expect(
      suppressionApprovalSource(own, text, expiry).actions!(
        suppressionRows(own, text.decision)[0] ?? row,
      ),
    ).toEqual([])
  })

  it('offers the maker only what they can do', () => {
    const mine = item({ canDecide: false, canRetract: true, canResubmit: true })
    const source = suppressionApprovalSource(mine, text, expiry)
    const row = suppressionRows(mine, text.decision)[0]!

    expect(source.actions!(row).map((action) => action.id)).toEqual(['retract', 'resubmit'])
  })

  it('sends the id, note and expiry', async () => {
    const source = suppressionApprovalSource(item(), text, expiry)
    const body = { id: 5, note: 'ok', expiryDate: '2099-01-01T00:00:00Z' }

    await source.decide('Approve', 2, 'ok')
    await source.decide('Reject', 2, 'ok')
    await source.act('Retract', 'ok')
    await source.act('Resubmit', 'ok')

    for (const call of Object.values(api)) expect(call).toHaveBeenCalledWith(body)
  })

  it('refuses a resubmit with a past expiry and shows a conflict as a refusal', async () => {
    const past = suppressionApprovalSource(item(), text, () => ({ value: null, valid: false }))

    await expect(past.act('Resubmit', null)).rejects.toMatchObject({ status: 400 })
    expect(api.resubmit).not.toHaveBeenCalled()

    api.approve.mockRejectedValue(new ApiError(409, { message: 'Already approved' }))

    await expect(
      suppressionApprovalSource(item(), text, expiry).decide('Approve', 2, null),
    ).rejects.toMatchObject({ status: 400, body: { message: 'Already approved' } })
  })
})
