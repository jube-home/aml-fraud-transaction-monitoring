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
import { auditParameters, guessType, referencedNames } from '../parameters'
import { parameterType } from '../types'

describe('referencedNames', () => {
  it('finds each named parameter once, ignoring quoted text, casts and plain words', () => {
    expect(
      referencedNames(
        "select '@notme' as a, x::text, @from, @to, @from from t where e = 'it''s @no' and n > @minAmount",
      ),
    ).toEqual(['from', 'to', 'minAmount'])
  })

  it('finds nothing in an empty or missing command and ignores a double at sign', () => {
    expect(referencedNames(undefined)).toEqual([])
    expect(referencedNames('')).toEqual([])
    expect(referencedNames('select a@@b')).toEqual([])
  })
})

describe('auditParameters', () => {
  const definitions = [
    { id: 1, name: 'From', dataTypeId: 4, defaultValue: null, required: false },
    { id: 2, name: 'Region', dataTypeId: 1, defaultValue: null, required: false },
  ]
  const tile = (id: number, command: string) => ({
    id,
    name: `T${id}`,
    columnSpan: 1,
    rowSpan: 1,
    priority: id,
    command,
  })

  it('counts the tiles using each parameter without regard to case, and flags the rest', () => {
    const audit = auditParameters(definitions, [
      tile(1, 'select @from'),
      tile(2, 'select @FROM, @channel'),
      tile(3, 'select @Channel'),
    ])

    expect(audit.usage).toEqual({ 1: 2, 2: 0 })
    expect(audit.unused).toEqual([2])
    expect(audit.undeclared).toEqual([{ name: 'channel', tiles: [2, 3] }])
  })
})

describe('a parameter name with spaces', () => {
  it('is matched by the underscored name the SQL uses', () => {
    const audit = auditParameters(
      [
        {
          id: 1,
          name: 'Percentage Contribution Greater Than',
          dataTypeId: 3,
          defaultValue: null,
          required: true,
        },
      ],
      [
        {
          id: 1,
          name: 'T',
          columnSpan: 1,
          rowSpan: 1,
          priority: 1,
          command: 'select @Percentage_Contribution_Greater_Than',
        },
      ],
    )

    expect(audit.usage).toEqual({ 1: 1 })
    expect(audit.unused).toEqual([])
    expect(audit.undeclared).toEqual([])
  })
})

describe('a parameter name outside the token grammar', () => {
  it('is matched by the token the shared escape gives, including Unicode letters', () => {
    const tile = (command: string) => ({
      id: 1,
      name: 'T',
      columnSpan: 1,
      rowSpan: 1,
      priority: 1,
      command,
    })

    expect(
      auditParameters(
        [{ id: 1, name: 'from-date', dataTypeId: 4, defaultValue: null, required: false }],
        [tile('select @from_date')],
      ).usage,
    ).toEqual({ 1: 1 })

    expect(referencedNames('select @date_début, @تاريخ')).toEqual(['date_début', 'تاريخ'])
  })
})

describe('guessType', () => {
  it.each([
    ['isActive', parameterType.flag],
    ['hasAlert', parameterType.flag],
    ['isolation', parameterType.text],
    ['from', parameterType.dateTime],
    ['toDate', parameterType.dateTime],
    ['createdTime', parameterType.dateTime],
    ['topN', parameterType.integer],
    ['rowLimit', parameterType.integer],
    ['minAmount', parameterType.decimal],
    ['channel', parameterType.text],
  ])('%s is type %i', (name, expected) => {
    expect(guessType(name)).toBe(expected)
  })
})
