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

const pending = vi.hoisted(() => vi.fn())

vi.mock('../../integrity/api', () => ({ integrityApi: { pending } }))

import { usePendingCounts } from '../usePendingCounts'

let mounted: QueryApp<unknown> | undefined

beforeEach(() => {
  pending.mockReset()
})

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
})

describe('usePendingCounts', () => {
  it('maps each model id to the number of pending items the integrity api returned', async () => {
    pending.mockImplementation((id: number) => Promise.resolve(new Array(id)))
    const ids = ref([1, 3])

    const app = runInQueryApp(() => usePendingCounts(ids))
    mounted = app
    await settleQueries()

    expect(pending).toHaveBeenCalledWith(1)
    expect(pending).toHaveBeenCalledWith(3)
    expect(app.result.value.get(1)).toBe(1)
    expect(app.result.value.get(3)).toBe(3)
  })

  it('reports undefined for a model whose request failed', async () => {
    pending.mockRejectedValue(new Error('refused'))

    const app = runInQueryApp(() => usePendingCounts(ref([5])))
    mounted = app
    await settleQueries()

    expect(app.result.value.has(5)).toBe(true)
    expect(app.result.value.get(5)).toBeUndefined()
  })

  it('makes no request and returns an empty map when there are no ids', async () => {
    const app = runInQueryApp(() => usePendingCounts(ref<number[]>([])))
    mounted = app
    await settleQueries()

    expect(pending).not.toHaveBeenCalled()
    expect(app.result.value.size).toBe(0)
  })
})
