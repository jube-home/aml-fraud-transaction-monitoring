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

const useApi = vi.hoisted(() => vi.fn())

vi.mock('../../api/useApi', () => ({ useApi }))

import { offerApi, offerKey } from '../offerApi'

beforeEach(() => {
  useApi.mockReset()
  useApi.mockResolvedValue([])
})

describe('offerApi', () => {
  it('reads the processes offered for a case from the ForCase route with a plain get', async () => {
    await offerApi.forCase(9041)

    expect(useApi.mock.calls).toEqual([['/api/ProcessOffer/ForCase/9041']])
  })

  it('lists the offers of one entity by kind and guid', async () => {
    await offerApi.list(3, 'abc-123')

    expect(useApi.mock.calls).toEqual([['/api/ProcessOffer/ByEntityKindEntityGuid/3/abc-123']])
  })

  it('saves the chosen definition keys with a put carrying the entity and nothing else', async () => {
    await offerApi.save(4, 'abc-123', ['onboard', 'review'])

    expect(useApi).toHaveBeenCalledWith('/api/ProcessOffer', {
      method: 'PUT',
      body: { entityKind: 4, entityGuid: 'abc-123', definitionKeys: ['onboard', 'review'] },
    })
  })

  it('passes a failed save through to the caller', async () => {
    useApi.mockRejectedValue(new Error('refused'))

    await expect(offerApi.save(4, 'abc-123', [])).rejects.toThrow('refused')
  })

  it('keys its cache under the service and the resource name', () => {
    expect(offerKey).toEqual(['service', 'ProcessOffer'])
  })
})
