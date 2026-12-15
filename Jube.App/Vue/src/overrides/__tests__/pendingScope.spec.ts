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
import type { PendingRow } from '../../integrity/types'
import { awaitingOverrides, isOverrideKind } from '../pendingScope'

const rows = [
  ['AccountId', 'A1'],
  ['AccountId', 'A1'],
  ['AccountId', 'A10'],
  ['IP', 'A1'],
  ['Odd = key / value', 'x / y = z'],
].map(([scopeKey, scopeValue]) => ({ scopeKey, scopeValue }) as PendingRow)

describe('overrides awaiting approval by spine level', () => {
  it('counts everything at the top, then by key, then by exact value', () => {
    expect(awaitingOverrides(rows)).toBe(5)
    expect(awaitingOverrides(rows, 'AccountId')).toBe(3)
    expect(awaitingOverrides(rows, 'AccountId', 'A1')).toBe(2)
  })

  it('narrows the exact value to the model the override sits on', () => {
    const onModels = [1, 1, 2].map(
      (modelId) => ({ scopeKey: 'AccountId', scopeValue: 'A1', modelId }) as PendingRow,
    )

    expect(awaitingOverrides(onModels, 'AccountId', 'A1', 1)).toBe(2)
    expect(awaitingOverrides(onModels, 'AccountId', 'A1', 2)).toBe(1)
    expect(awaitingOverrides(onModels, 'AccountId', 'A1', 3)).toBe(0)
  })

  it('is not confused by a key or value that contains the separators of the display name', () => {
    expect(awaitingOverrides(rows, 'Odd = key / value', 'x / y = z')).toBe(1)
    expect(awaitingOverrides(rows, 'Odd')).toBe(0)
  })

  it('recognises the two override approval kinds only', () => {
    expect([22, 23, 21, 24].map(isOverrideKind)).toEqual([true, true, false, false])
  })
})
