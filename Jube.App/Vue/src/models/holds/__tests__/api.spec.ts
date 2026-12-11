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

import { describe, expect, it } from 'vitest'
import { defaultHoldFilters, holdQuery, requestStatusKey } from '../api'

describe('held payments requests', () => {
  it('sends held and the limit by default', () => {
    expect(holdQuery(defaultHoldFilters(), null)).toBe('?stateId=1&limit=100')
  })

  it('sends every filter that is set and the cursor', () => {
    const query = new URLSearchParams(
      holdQuery(
        {
          ...defaultHoldFilters(),
          stateId: 0,
          requestFilterId: 2,
          rangeId: 7,
          dueId: 1,
          entryKeyValue: ' ACC-1 ',
          from: '2026-12-01T00:00',
          limit: 50,
        },
        42,
      ),
    )

    expect(query.has('stateId')).toBe(false)
    expect(query.get('requestFilterId')).toBe('2')
    expect(query.get('rangeId')).toBe('7')
    expect(query.get('dueId')).toBe('1')
    expect(query.get('entryKeyValue')).toBe('ACC-1')
    expect(query.get('from')).toBe(new Date('2026-12-01T00:00').toISOString())
    expect(query.has('to')).toBe(false)
    expect(query.get('limit')).toBe('50')
    expect(query.get('cursor')).toBe('42')
  })

  it('names each request status', () => {
    expect([1, 2, 3, 4, 5].map(requestStatusKey)).toEqual([
      'models.holds.status.awaiting',
      'models.holds.status.rejected',
      'models.holds.status.notApplied',
      'models.holds.status.applied',
      'models.holds.status.overtaken',
    ])
  })
})
