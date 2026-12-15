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
  createBody,
  draftOf,
  isRename,
  lockedTileUsing,
  newDraft,
  retype,
  sameDraft,
  suits,
  updateBody,
} from '../parameterDraft'
import { parameterType, type ParameterDefinition } from '../types'

const definition: ParameterDefinition = {
  id: 4,
  name: 'from',
  dataTypeId: parameterType.dateTime,
  defaultValue: '7',
  required: true,
  version: 2,
  visualisationRegistryId: 5,
  active: true,
  description: 'window',
}

describe('parameterDraft', () => {
  it('starts a new parameter as text with no default, and a declared one from its name', () => {
    expect(newDraft()).toEqual({
      name: '',
      dataTypeId: parameterType.text,
      defaultValue: '',
      required: false,
    })
    expect(newDraft('topN')).toEqual({
      name: 'topN',
      dataTypeId: parameterType.integer,
      defaultValue: '0',
      required: false,
    })
  })

  it('reads a flag default stored as true as 1', () => {
    expect(
      draftOf({ ...definition, dataTypeId: parameterType.flag, defaultValue: 'true' }).defaultValue,
    ).toBe('1')
    expect(draftOf({ ...definition, defaultValue: null }).defaultValue).toBe('')
  })

  it('keeps a default that suits the new type and resets one that does not', () => {
    const draft = { name: 'a', dataTypeId: parameterType.text, defaultValue: '12', required: false }

    expect(retype(draft, parameterType.integer).defaultValue).toBe('12')
    expect(retype({ ...draft, defaultValue: 'x' }, parameterType.decimal).defaultValue).toBe('0')
    expect(retype({ ...draft, defaultValue: '2.5' }, parameterType.integer).defaultValue).toBe('0')
    expect(retype(draft, parameterType.flag).defaultValue).toBe('0')
    expect(
      retype({ ...draft, dataTypeId: parameterType.flag, defaultValue: '1' }, parameterType.text),
    ).toMatchObject({ dataTypeId: parameterType.text, defaultValue: '1' })
  })

  it.each([
    [parameterType.integer, '-3', true],
    [parameterType.integer, '3.1', false],
    [parameterType.decimal, '3.1', true],
    [parameterType.decimal, '1e3', true],
    [parameterType.dateTime, '30', true],
    [parameterType.flag, '2', false],
    [parameterType.text, 'anything', true],
  ])('type %i suits %s: %s', (type, value, expected) => {
    expect(suits(type, value)).toBe(expected)
  })

  it('posts a new parameter active and unlocked, with no default for empty text', () => {
    expect(createBody(5, newDraft())).toMatchObject({
      id: 0,
      visualisationRegistryId: 5,
      active: true,
      locked: false,
      defaultValue: null,
    })
    expect(createBody(5, newDraft('limit')).defaultValue).toBe('0')
  })

  it('puts the whole definition back with the version and the drafted fields', () => {
    expect(
      updateBody(definition, {
        name: 'start',
        dataTypeId: 2,
        defaultValue: ' 5 ',
        required: false,
      }),
    ).toEqual({
      ...definition,
      name: 'start',
      dataTypeId: 2,
      defaultValue: '5',
      required: false,
    })
  })

  it('compares drafts field by field', () => {
    const draft = draftOf(definition)

    expect(sameDraft(draft, { ...draft })).toBe(true)
    expect(sameDraft(draft, { ...draft, required: false })).toBe(false)
  })

  it('treats a rename as a change of token, case included', () => {
    expect(isRename(definition, draftOf(definition))).toBe(false)
    expect(isRename(definition, { ...draftOf(definition), name: ' from ' })).toBe(false)
    expect(isRename(definition, { ...draftOf(definition), name: 'From' })).toBe(true)
  })

  it('finds a locked tile that uses the token, whatever its case, and ignores literals', () => {
    const tiles = [
      { id: 1, name: 'Open', columnSpan: 1, rowSpan: 1, priority: 1, command: 'select @from' },
      {
        id: 2,
        name: 'Literal',
        columnSpan: 1,
        rowSpan: 1,
        priority: 2,
        command: "select '@from'",
        locked: true,
      },
      {
        id: 3,
        name: 'Fixed',
        columnSpan: 1,
        rowSpan: 1,
        priority: 3,
        command: 'select @FROM',
        locked: true,
      },
    ]

    expect(lockedTileUsing(definition, tiles)?.name).toBe('Fixed')
    expect(lockedTileUsing(definition, tiles.slice(0, 2))).toBeUndefined()
  })
})
