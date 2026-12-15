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
import { dueBy, legKindText } from '../holdText'

describe('dueBy', () => {
  it('takes the earlier of the hold period and the case diary and says which', () => {
    expect(dueBy('2026-01-01T00:00:00Z', '2026-01-02T00:00:00Z')).toEqual({
      date: '2026-01-01T00:00:00Z',
      source: 'period',
    })
    expect(dueBy('2026-01-03T00:00:00Z', '2026-01-02T00:00:00Z')).toEqual({
      date: '2026-01-02T00:00:00Z',
      source: 'diary',
    })
    expect(dueBy('2026-01-03T00:00:00Z', null)?.source).toBe('period')
    expect(dueBy(null, '2026-01-02T00:00:00Z')?.source).toBe('diary')
    expect(dueBy(undefined, null)).toBeNull()
  })
})

describe('legKindText', () => {
  it('names the messages sent after a release or refusal', () => {
    expect(legKindText((key) => key, 6)).toBe('caseDetail.hold.leg.kind.noticeEmail')
    expect(legKindText((key) => key, 7)).toBe('caseDetail.hold.leg.kind.noticeSms')
  })
})
