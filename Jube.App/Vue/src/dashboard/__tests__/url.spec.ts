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
import {
  listedEntries,
  namedValues,
  parametersFromQuery,
  parseEdit,
  sameValues,
  serialiseEdit,
  withEdit,
} from '../url'
import type { DirectoryEntry, ParameterDefinition } from '../types'

const definitions: ParameterDefinition[] = [
  { id: 1, name: 'Region', dataTypeId: 1, defaultValue: 'North', required: true },
  { id: 2, name: null, dataTypeId: 2, defaultValue: '1', required: false },
]

describe('parametersFromQuery', () => {
  it('keeps strings and the first of repeated names, dropping the rest', () => {
    expect(
      parametersFromQuery({ Region: 'West', Since: ['a', 'b'], Empty: null, Gone: undefined }),
    ).toEqual({
      Region: 'West',
      Since: 'a',
    })
  })
})

describe('namedValues', () => {
  it('keys the values by parameter name and skips unnamed parameters', () => {
    expect(namedValues(definitions, { 1: 'South', 2: '5' })).toEqual({ Region: 'South' })
  })

  it('writes a blank for a parameter with no value', () => {
    expect(namedValues(definitions, {})).toEqual({ Region: '' })
  })
})

describe('sameValues', () => {
  it('compares by content', () => {
    expect(sameValues({ a: '1' }, { a: '1' })).toBe(true)
    expect(sameValues({ a: '1' }, { a: '2' })).toBe(false)
    expect(sameValues({ a: '1' }, { a: '1', b: '2' })).toBe(false)
  })
})

describe('listedEntries', () => {
  it('drops entries not shown in the directory and sorts by name', () => {
    const entries: DirectoryEntry[] = [
      { id: 1, guid: 'b', name: 'Beta', contextKindId: 1 },
      { id: 2, guid: 'c', name: 'Hidden', contextKindId: 2 },
      { id: 3, guid: 'a', name: 'Alpha', contextKindId: 1 },
    ]

    expect(listedEntries(entries).map((entry) => entry.guid)).toEqual(['a', 'b'])
  })
})

describe('edit query', () => {
  it('parses each valid value', () => {
    expect(parseEdit('new', false)).toEqual({ kind: 'new' })
    expect(parseEdit('settings', true)).toEqual({ kind: 'settings' })
    expect(parseEdit('parameter:4', true)).toEqual({ kind: 'parameter', id: 4 })
    expect(parseEdit(['tile:21', 'settings'], true)).toEqual({ kind: 'tile', id: 21 })
  })

  it('rejects values for the wrong page and malformed values', () => {
    expect(parseEdit('new', true)).toBeUndefined()
    expect(parseEdit('settings', false)).toBeUndefined()
    expect(parseEdit('tile:3', false)).toBeUndefined()

    for (const bad of ['tile:0', 'tile:-1', 'tile:1.5', 'tile:', 'tile:x', 'other', '', null, 5]) {
      expect(parseEdit(bad, true)).toBeUndefined()
    }
  })

  it('serialises what it parses', () => {
    for (const value of ['settings', 'parameter:4', 'tile:21']) {
      expect(serialiseEdit(parseEdit(value, true)!)).toBe(value)
    }

    expect(serialiseEdit({ kind: 'new' })).toBe('new')
  })

  it('sets and clears the edit key while keeping the other query keys', () => {
    expect(withEdit({ Region: 'West' }, { kind: 'tile', id: 2 })).toEqual({
      Region: 'West',
      path: 'tile:2',
    })
    expect(withEdit({ Region: 'West', path: 'settings' }, undefined)).toEqual({ Region: 'West' })
    expect(withEdit({ path: 'settings' }, { kind: 'tile', id: 2 })).toEqual({ path: 'tile:2' })
  })

  it('never reads the edit key as a dashboard parameter', () => {
    expect(parametersFromQuery({ Region: 'West', path: 'settings' })).toEqual({ Region: 'West' })
  })
})
