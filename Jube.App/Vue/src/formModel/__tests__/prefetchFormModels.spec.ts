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
import { prefetchFormModels } from '../useFormModels'

const useApi = vi.fn()

vi.mock('../../api/useApi', async (original) => ({
  ...(await original<typeof import('../../api/useApi')>()),
  useApi: (path: string) => useApi(path),
}))

let client: QueryClient

describe('prefetching the form models', () => {
  beforeEach(() => {
    client = new QueryClient()
    useApi.mockResolvedValue([])
  })

  afterEach(() => {
    client.clear()
    useApi.mockReset()
  })

  it('V-P17 caches the form models for good under their key', async () => {
    await prefetchFormModels(client)

    const query = client.getQueryCache().find({ queryKey: queryKeys.formModels() })

    expect(query?.options).toMatchObject(typeModelCache)
    expect(useApi.mock.calls.map((call) => call[0])).toEqual(['/api/FormModel'])
  })

  it('does not ask again for models it already holds', async () => {
    await prefetchFormModels(client)
    await prefetchFormModels(client)

    expect(useApi).toHaveBeenCalledTimes(1)
  })
})
