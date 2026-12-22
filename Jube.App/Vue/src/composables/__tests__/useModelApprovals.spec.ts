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

import { useModelApprovals } from '../useModelApprovals'

let mounted: QueryApp<unknown> | undefined

beforeEach(() => {
  status.mockReset()
})

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
})

describe('useModelApprovals', () => {
  it('asks for the approval status of each id under the given kind', async () => {
    status.mockImplementation((target: { entityId: number }) =>
      Promise.resolve({ state: `state-${target.entityId}` }),
    )

    const app = runInQueryApp(() => useModelApprovals(ref([4, 8]), ref<number | undefined>(2)))
    mounted = app
    await settleQueries()

    expect(status).toHaveBeenCalledWith({
      endpoint: '',
      kind: { kind: 2, historyRoute: '' },
      entityId: 4,
    })
    expect(status).toHaveBeenCalledWith({
      endpoint: '',
      kind: { kind: 2, historyRoute: '' },
      entityId: 8,
    })
    expect(app.result.value.get(4)).toEqual({ state: 'state-4' })
    expect(app.result.value.get(8)).toEqual({ state: 'state-8' })
  })

  it('makes no request and returns an empty map while the kind is unknown', async () => {
    const app = runInQueryApp(() => useModelApprovals(ref([4]), ref<number | undefined>(undefined)))
    mounted = app
    await settleQueries()

    expect(status).not.toHaveBeenCalled()
    expect(app.result.value.size).toBe(0)
  })

  it('reports undefined for an id whose request failed', async () => {
    status.mockRejectedValue(new Error('refused'))

    const app = runInQueryApp(() => useModelApprovals(ref([4]), ref<number | undefined>(1)))
    mounted = app
    await settleQueries()

    expect(app.result.value.get(4)).toBeUndefined()
  })
})
