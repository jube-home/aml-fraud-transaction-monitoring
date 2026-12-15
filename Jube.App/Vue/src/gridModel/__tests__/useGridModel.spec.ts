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
import { afterEach, describe, expect, it, vi } from 'vitest'
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { runInApp, type HostedSetup } from '../../test-support/runInApp'
import type { GridModel } from '../types'
import { useGridModel } from '../useGridModel'

const model = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({ gridModelApi: { model } }))

const hosted: HostedSetup<unknown>[] = []

function mount(client: QueryClient, area: string) {
  const app = runInApp(() => useGridModel(area), [[VueQueryPlugin, { queryClient: client }]])

  hosted.push(app)

  return app
}

afterEach(() => {
  for (const app of hosted.splice(0)) app.unmount()
  model.mockReset()
  vi.useRealTimers()
})

describe('useGridModel', () => {
  it('fetches the grid model of an area once however many times it is mounted', async () => {
    model.mockResolvedValue({ area: 'A' } as unknown as GridModel)

    const client = new QueryClient()
    const first = mount(client, 'A')

    await vi.waitFor(() => expect(first.result.isSuccess.value).toBe(true))

    const second = mount(client, 'A')

    await vi.waitFor(() => expect(second.result.isSuccess.value).toBe(true))

    expect(model).toHaveBeenCalledTimes(1)
    expect(model).toHaveBeenCalledWith('A')
  })

  it('fetches once for each area', async () => {
    model.mockImplementation((area: string) => Promise.resolve({ area } as unknown as GridModel))

    const client = new QueryClient()
    const a = mount(client, 'A')
    const b = mount(client, 'B')

    await vi.waitFor(() => expect(a.result.isSuccess.value && b.result.isSuccess.value).toBe(true))

    expect(model.mock.calls.map((call) => call[0]).sort()).toEqual(['A', 'B'])
  })

  it('never fetches again after ten minutes', async () => {
    model.mockResolvedValue({ area: 'A' } as unknown as GridModel)

    const client = new QueryClient()
    const first = mount(client, 'A')

    await vi.waitFor(() => expect(first.result.isSuccess.value).toBe(true))

    vi.useFakeTimers()
    await vi.advanceTimersByTimeAsync(10 * 60 * 1000)

    const later = mount(client, 'A')

    await vi.advanceTimersByTimeAsync(0)

    expect(later.result.data.value).toEqual({ area: 'A' })
    expect(model).toHaveBeenCalledTimes(1)
  })
})
