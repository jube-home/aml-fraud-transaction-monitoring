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
import { canonicalise, complete, suggest, tokenAt } from '../findText'

const names = ['AccountId', 'BillingCountry', 'AmountEUR', 'Channel']

describe('tokenAt', () => {
  it('finds the word the caret is in', () => {
    expect(tokenAt('ACC-1 Bill', 10)).toEqual({ start: 6, end: 10, text: 'Bill' })
    expect(tokenAt('ACC-1 Bill', 2)).toEqual({ start: 0, end: 5, text: 'ACC-1' })
    expect(tokenAt('', 0).text).toBe('')
  })
})

describe('suggest', () => {
  it('offers names that start with the text first and then those that contain it, ignoring case', () => {
    expect(suggest(names, 'a')).toEqual(['AccountId', 'AmountEUR', 'Channel'])
    expect(suggest(names, 'COUNT')).toEqual(['AccountId', 'BillingCountry'])
  })

  it('offers nothing for an empty word, a value being typed, a quote or a name already complete', () => {
    expect(suggest(names, '')).toEqual([])
    expect(suggest(names, 'AccountId:AC')).toEqual([])
    expect(suggest(names, 'AccountId=AC')).toEqual([])
    expect(suggest(names, '"acc')).toEqual([])
    expect(suggest(names, 'channel')).toEqual([])
  })

  it('caps the list', () => {
    expect(
      suggest(
        Array.from({ length: 20 }, (_, i) => `Field${i}`),
        'f',
        5,
      ),
    ).toHaveLength(5)
  })
})

describe('complete', () => {
  it('replaces the word at the caret with the name and a colon and leaves the rest alone', () => {
    expect(complete('ACC-1 Bil Channel:web', 9, 'BillingCountry')).toEqual({
      text: 'ACC-1 BillingCountry: Channel:web',
      caret: 21,
    })
  })
})

describe('canonicalise', () => {
  it('fixes the case of a field name before a colon or an equals sign and nothing else', () => {
    expect(canonicalise('billingcountry:gb ACCOUNTID=acc-1 plain Unknown:x', names)).toBe(
      'BillingCountry:gb AccountId=acc-1 plain Unknown:x',
    )
  })

  it('keeps the spacing as typed', () => {
    expect(canonicalise('  channel:web   a', names)).toBe('  Channel:web   a')
  })
})
