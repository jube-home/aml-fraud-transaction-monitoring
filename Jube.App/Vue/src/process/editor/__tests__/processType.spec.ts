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
import { allowsCaseForms, allowsTriggers, processTypes } from '../processType'

describe('processType', () => {
  it('allows case forms and triggers only on a case process or one with no type', () => {
    expect(processTypes.filter((type) => allowsCaseForms(type))).toEqual([1])
    expect(processTypes.filter((type) => allowsTriggers(type))).toEqual([1])
    expect(allowsCaseForms(null)).toBe(true)
    expect(allowsTriggers(undefined)).toBe(true)
  })

  it('declares the four types of the server', () => {
    expect(processTypes).toEqual([1, 2, 3, 4])
  })
})
