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
import { escapeToken, isToken, savedAs, tokenGrammar } from '../tokenName'
import fixture from './tokenNameFixture.json'

describe('tokenName', () => {
  it.each(fixture.cases)('escapes $input the way the server does', ({ input, token }) => {
    expect(escapeToken(input)).toBe(token)
  })

  it('is idempotent over the fixture', () => {
    for (const { token } of fixture.cases) expect(escapeToken(token)).toBe(token)
  })

  it('treats only non-empty fixed points as tokens', () => {
    expect(isToken('from_date')).toBe(true)
    expect(isToken('from date')).toBe(false)
    expect(isToken('1st')).toBe(false)
    expect(isToken('')).toBe(false)
    expect(isToken(null)).toBe(false)
  })

  it('matches every escaped token with the shared grammar', () => {
    const whole = new RegExp(`^${tokenGrammar}$`, 'u')

    for (const { token } of fixture.cases.filter((c) => c.token !== ''))
      expect(whole.test(token)).toBe(true)
  })

  it('keeps a combining mark only directly after a letter or another mark', () => {
    expect(escapeToken('तारीख')).toBe('तारीख')
    expect(escapeToken('\u093eabc')).toBe('_abc')
    expect(escapeToken('1\u093e')).toBe('_1_')
  })

  it('escapes null and undefined to an empty token', () => {
    expect(escapeToken(null)).toBe('')
    expect(escapeToken(undefined)).toBe('')
  })

  it('says what will be saved only when escaping changes the text', () => {
    expect(savedAs('from date')).toBe('from_date')
    expect(savedAs('Txn Amount')).toBe('Txn_Amount')
    expect(savedAs('from_date')).toBeUndefined()
    expect(savedAs('')).toBeUndefined()
    expect(savedAs('   ')).toBeUndefined()
    expect(savedAs(null)).toBeUndefined()
  })
})
