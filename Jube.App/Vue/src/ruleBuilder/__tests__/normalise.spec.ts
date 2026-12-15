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
import { normaliseRuleText } from '../format'

describe('pasted text is normalised outside literals (D6)', () => {
  it.each([
    ['a tab indent', 'If x Then\n\tReturn True', 'If x Then\n  Return True'],
    ['CRLF and CR', 'a\r\nb\rc', 'a\nb\nc'],
    ['a non-breaking space', 'Return Payload.Amount > 1', 'Return Payload.Amount > 1'],
    ['a figure and a narrow space', 'Return Payload.Amount > 1', 'Return Payload.Amount > 1'],
    ['a zero-width space after a field', 'Return Payload.Amount​ > 1', 'Return Payload.Amount > 1'],
    ['a byte order mark', '﻿Return True', 'Return True'],
  ])('%s', (_, text, expected) => {
    expect(normaliseRuleText(text)).toBe(expected)
  })

  it('leaves the inside of a literal exactly as typed', () => {
    const text = 'Return Payload.Country = "a b\tc​" And\tTrue'

    expect(normaliseRuleText(text)).toBe('Return Payload.Country = "a b\tc​" And  True')
  })

  it('handles a doubled quote and an unclosed literal', () => {
    expect(normaliseRuleText('x = "a""\tb"\t')).toBe('x = "a""\tb"  ')
    expect(normaliseRuleText('x = "a\tb')).toBe('x = "a\tb')
  })

  it('is idempotent', () => {
    const once = normaliseRuleText('\tA "\t"\r\n')

    expect(normaliseRuleText(once)).toBe(once)
  })
})
