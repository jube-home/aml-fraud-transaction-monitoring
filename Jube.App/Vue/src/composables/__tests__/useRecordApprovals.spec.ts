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

import { ref } from 'vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { runInQueryApp, settleQueries, type QueryApp } from '../../test-support/runInQueryApp'

const status = vi.hoisted(() => vi.fn())

vi.mock('../../approval/api', () => ({ approvalApi: { status } }))

import { approvalKey, useRecordApprovals, type ApprovalTarget } from '../useRecordApprovals'

let mounted: QueryApp<unknown> | undefined

beforeEach(() => {
  status.mockReset()
})

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
})

describe('approvalKey', () => {
  it('joins the kind and the id so the same id under two kinds stays apart', () => {
    expect(approvalKey(3, 17)).toBe('3:17')
    expect(approvalKey(4, 17)).not.toBe(approvalKey(3, 17))
  })
})

describe('useRecordApprovals', () => {
  it('keys each status by kind and id', async () => {
    status.mockImplementation((target: { kind: { kind: number }; entityId: number }) =>
      Promise.resolve({ state: `${target.kind.kind}-${target.entityId}` }),
    )
    const targets = ref<ApprovalTarget[]>([
      { kind: 1, id: 10 },
      { kind: 2, id: 10 },
    ])

    const app = runInQueryApp(() => useRecordApprovals(targets))
    mounted = app
    await settleQueries()

    expect(app.result.value.get('1:10')).toEqual({ state: '1-10' })
    expect(app.result.value.get('2:10')).toEqual({ state: '2-10' })
  })

  it('reports undefined for a target whose request failed', async () => {
    status.mockRejectedValue(new Error('refused'))

    const app = runInQueryApp(() => useRecordApprovals(ref([{ kind: 1, id: 3 }])))
    mounted = app
    await settleQueries()

    expect(app.result.value.has('1:3')).toBe(true)
    expect(app.result.value.get('1:3')).toBeUndefined()
  })

  it('returns an empty map for no targets', async () => {
    const app = runInQueryApp(() => useRecordApprovals(ref<ApprovalTarget[]>([])))
    mounted = app
    await settleQueries()

    expect(status).not.toHaveBeenCalled()
    expect(app.result.value.size).toBe(0)
  })
})
