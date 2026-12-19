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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { QueryClient } from '@tanstack/vue-query'
import { queryKeys } from '../../api/queryKeys'
import { prefetchDashboards } from '../prefetchDashboards'

const useApi = vi.fn()

vi.mock('../../api/useApi', async (original) => ({
  ...(await original<typeof import('../../api/useApi')>()),
  useApi: (path: string) => useApi(path),
}))

const bundle = [{ registry: { id: 4, guid: 'g' }, parameters: [{ id: 1 }], tiles: [{ id: 2 }] }]
let client: QueryClient

describe('prefetching the dashboard configuration', () => {
  beforeEach(() => {
    client = new QueryClient()
    useApi.mockResolvedValue(bundle)
  })

  afterEach(() => {
    client.clear()
    useApi.mockReset()
  })

  it('fills the three caches a dashboard reads from one request', async () => {
    await prefetchDashboards(client)

    expect(useApi.mock.calls).toEqual([['/api/VisualisationDashboard/All']])
    expect(client.getQueryData(queryKeys.visualisationRegistry('g'))).toEqual(bundle[0]!.registry)
    expect(client.getQueryData(queryKeys.visualisationParameters(4))).toEqual([{ id: 1 }])
    expect(client.getQueryData(queryKeys.visualisationTiles(4))).toEqual([{ id: 2 }])
  })

  it('leaves seeded entries stale so a dashboard checks them again', async () => {
    await prefetchDashboards(client)

    const query = client.getQueryCache().find({ queryKey: queryKeys.visualisationTiles(4) })

    expect(query?.isStaleByTime(30_000)).toBe(true)
  })

  it('does not overwrite what a dashboard has already loaded', async () => {
    client.setQueryData(queryKeys.visualisationTiles(4), [{ id: 9 }])

    await prefetchDashboards(client)

    expect(client.getQueryData(queryKeys.visualisationTiles(4))).toEqual([{ id: 9 }])
  })

  it('seeds nothing when the cache is cleared while the bundle is in flight', async () => {
    let answer: (value: unknown) => void = () => undefined

    useApi.mockReturnValue(new Promise((resolve) => (answer = resolve)))

    const pending = prefetchDashboards(client).catch(() => undefined)

    client.clear()
    answer(bundle)
    await pending

    expect(client.getQueryCache().getAll()).toHaveLength(0)
  })

  it('caches nothing once it is no longer wanted', async () => {
    await prefetchDashboards(client, () => false)

    expect(client.getQueryData(queryKeys.visualisationRegistry('g'))).toBeUndefined()
  })
})
