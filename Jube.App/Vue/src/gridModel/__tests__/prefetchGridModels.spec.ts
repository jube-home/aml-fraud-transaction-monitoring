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
import { typeModelCache } from '../../api/typeModelCache'
import { prefetchGridModels } from '../useGridModel'

const useApi = vi.fn()

vi.mock('../../api/useApi', async (original) => ({
  ...(await original<typeof import('../../api/useApi')>()),
  useApi: (path: string) => useApi(path),
}))

let areas: string[] = []
let client: QueryClient

function paths(): unknown[] {
  return useApi.mock.calls.map((call) => call[0])
}

describe('prefetching the grid models', () => {
  beforeEach(() => {
    client = new QueryClient()
    areas = []
    useApi.mockImplementation(() => Promise.resolve(areas.map((area) => ({ area }))))
  })

  afterEach(() => {
    client.clear()
    useApi.mockReset()
  })

  it('V-P12 asks only for the pack when no area is permitted', async () => {
    await prefetchGridModels(client)

    expect(paths()).toEqual(['/api/GridModel/All'])
  })

  it('V-P13 caches an area under its name as given', async () => {
    areas = ['A/B c']

    await prefetchGridModels(client)

    expect(paths()).toEqual(['/api/GridModel/All'])
    expect(client.getQueryData(queryKeys.gridModel('A/B c'))).toEqual({ area: 'A/B c' })
  })

  it('V-P17 caches each area for good under its key', async () => {
    areas = ['A']

    await prefetchGridModels(client)

    const query = client.getQueryCache().find({ queryKey: queryKeys.gridModel('A') })

    expect(query?.options).toMatchObject(typeModelCache)
  })
})
