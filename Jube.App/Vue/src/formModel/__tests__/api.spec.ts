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
import { ApiError } from '../../api/useApi'
import { formModelApi } from '../api'
import type { FormModel } from '../types'

const useApi = vi.hoisted(() => vi.fn())

vi.mock('../../api/useApi', async (original) => ({
  ...(await original<typeof import('../../api/useApi')>()),
  useApi,
}))

function modelWith(parent: string | null): FormModel {
  return {
    area: 'Thing',
    endpoint: '/api/Thing',
    keys: { id: 'id', parent, naturalKey: 'name' },
  } as unknown as FormModel
}

beforeEach(() => {
  useApi.mockReset()
  useApi.mockResolvedValue([])
})

describe('formModelApi.records', () => {
  it('reads the whole list when the area has no parent', async () => {
    await formModelApi.records(modelWith(null), 4)

    expect(useApi).toHaveBeenCalledExactlyOnceWith('/api/Thing')
  })

  it('reads the whole list when no parent was asked for', async () => {
    await formModelApi.records(modelWith('thingId'), undefined)

    expect(useApi).toHaveBeenCalledExactlyOnceWith('/api/Thing')
  })

  it('reads the list route of the child declaration for the parent', async () => {
    await formModelApi.records(modelWith('thingId'), 4, '/api/Thing/ByThingGuid')

    expect(useApi).toHaveBeenCalledExactlyOnceWith('/api/Thing/ByThingGuid/4')
  })

  it('reads the route named after the parent key when there is no list route', async () => {
    await formModelApi.records(modelWith('entityGuid'), 'a b')

    expect(useApi).toHaveBeenCalledExactlyOnceWith('/api/Thing/ByEntityGuid/a%20b')
  })

  it('passes a missing parent route on as the failure it is, and never reads the whole list', async () => {
    useApi.mockRejectedValueOnce(new ApiError(404, undefined))

    await expect(formModelApi.records(modelWith('thingId'), 4)).rejects.toMatchObject({
      status: 404,
    })

    expect(useApi).toHaveBeenCalledExactlyOnceWith('/api/Thing/ByThingId/4')
  })
})
