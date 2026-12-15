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

vi.mock('../../../api/useApi', () => ({ useApi }))

import { operationsApi } from '../operationsApi'

beforeEach(() => {
  useApi.mockReset()
})

describe('operationsApi.change', () => {
  it('sends the case back without its archive json, which template braces in it would have the firewall drop', async () => {
    useApi.mockResolvedValueOnce({
      id: 9041,
      locked: false,
      closedStatusId: 0,
      json: '{"activation": {"Rule": {"visible": true}}}',
    })
    useApi.mockResolvedValueOnce({})

    await operationsApi.change(9041, { locked: true, lockedUser: 'sam' })

    const [url, options] = useApi.mock.calls[1]!

    expect(url).toBe('/api/Case')
    expect(options.method).toBe('PUT')
    expect(options.body).toEqual({ id: 9041, locked: true, lockedUser: 'sam', closedStatusId: 0 })
    expect(options.body).not.toHaveProperty('json')
  })
})
