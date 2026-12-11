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
import { affectedByCaseChange, isCaseScopedArea } from '../caseKeys'

const hit = (area: string, queryKey: unknown[]) => affectedByCaseChange(area, 7)({ queryKey })

describe('caseKeys', () => {
  it('refreshes only the changed case', () => {
    expect(hit('Case', ['service', 'Case', 'detail', 7])).toBe(true)
    expect(hit('Case', ['service', 'Case', 'detail', 8])).toBe(false)
  })

  it('leaves reference lists alone', () => {
    expect(hit('Case', ['service', 'Case', 'statuses', 'g'])).toBe(false)
    expect(hit('Case', ['service', 'Case', 'macros', 'g'])).toBe(false)
  })

  it('maps a child area to what it affects', () => {
    expect(hit('CaseNote', ['service', 'Case', 'notes', 'AccountId', '1'])).toBe(true)
    expect(hit('CaseNote', ['service', 'Case', 'summary', 7])).toBe(true)
    expect(hit('CaseNote', ['service', 'Case', 'detail', 7])).toBe(false)
    expect(hit('CaseTag', ['service', 'CaseTag', 'byCase', 7])).toBe(true)
    expect(hit('CaseTag', ['service', 'CaseTag', 'byCase', 8])).toBe(false)
  })

  it('knows which areas carry a case', () => {
    expect(isCaseScopedArea('CaseNote')).toBe(true)
    expect(isCaseScopedArea('Dictionary')).toBe(false)
  })
})
