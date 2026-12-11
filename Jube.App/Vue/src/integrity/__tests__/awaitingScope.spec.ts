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
import { awaitingInList, awaitingValuesOf } from '../model'
import type { PendingRow } from '../types'

function row(kind: number, entityId: number, parentId: number | null): PendingRow {
  return {
    kind,
    entityId,
    name: `${kind}-${entityId}`,
    version: 1,
    deleted: false,
    makerUser: null,
    parentId,
  }
}

const rows = [row(6, 147, null), row(3, 6, 1), row(3, 11, 2), row(5, 6, 1)]

describe('awaiting approval by spine level', () => {
  it('counts direct children of a model, which carry no parent', () => {
    expect(awaitingInList(rows, 6, 1)).toBe(1)
  })

  it('counts values held under the records of a list level', () => {
    expect(awaitingInList(rows, 2, 1)).toBe(2)
  })

  it('counts only the values of one record', () => {
    expect(awaitingValuesOf(rows, 2, 1)).toBe(1)
    expect(awaitingValuesOf(rows, 4, 1)).toBe(1)
    expect(awaitingValuesOf(rows, 6, 147)).toBe(0)
  })
})
