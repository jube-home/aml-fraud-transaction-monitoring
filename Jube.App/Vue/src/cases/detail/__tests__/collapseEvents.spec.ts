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
import { collapseEvents } from '../collapseEvents'
import type { CaseEventEntry } from '../types'

function event(id: number, type: number, user = 'sam'): CaseEventEntry {
  return { id, caseId: 1, caseEventTypeId: type, createdUser: user } as CaseEventEntry
}

describe('collapseEvents', () => {
  it('leaves views out until asked for', () => {
    const events = [event(1, 4), event(2, 16), event(3, 9)]

    expect(collapseEvents(events, false).map((row) => row.event.id)).toEqual([3])
    expect(collapseEvents(events, true)).toHaveLength(3)
  })

  it('collapses consecutive rows of the same type and user only', () => {
    const rows = collapseEvents([event(1, 4), event(2, 4), event(3, 4, 'kim'), event(4, 4)], true)

    expect(rows.map((row) => row.repeats)).toEqual([2, 1, 1])
  })

  it('keeps rows that carry a change', () => {
    const changed = { ...event(1, 9), before: 'a', after: 'b' }

    expect(collapseEvents([changed, changed], true)).toHaveLength(2)
  })
})
