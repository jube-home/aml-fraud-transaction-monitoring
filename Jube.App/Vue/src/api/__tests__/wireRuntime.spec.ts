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
import { buildRows, dict, many, rows, setOwn } from '../wireRuntime'

describe('setOwn', () => {
  it('assigns an ordinary key', () => {
    const target: Record<string, unknown> = {}

    setOwn(target, 'name', 'x')

    expect(target.name).toBe('x')
  })

  it('defines __proto__ as an own property without changing the prototype', () => {
    const target: Record<string, unknown> = {}

    setOwn(target, '__proto__', { polluted: true })

    expect(Object.getPrototypeOf(target)).toBe(Object.prototype)
    expect(Object.keys(target)).toEqual(['__proto__'])
    expect((target as { polluted?: boolean }).polluted).toBeUndefined()
  })
})

describe('buildRows', () => {
  it('turns columns into row objects keyed by the column names', () => {
    expect(
      buildRows(
        2,
        ['a', 'b'],
        [
          [1, 2],
          ['x', 'y'],
        ],
        null,
        null,
        null,
      ),
    ).toEqual([
      { a: 1, b: 'x' },
      { a: 2, b: 'y' },
    ])
  })

  it('leaves out cells listed as sparse and nulls whole rows listed as null', () => {
    const result = buildRows(
      3,
      ['a', 'b'],
      [
        [1, 2, 3],
        ['x', 'y', 'z'],
      ],
      [[1, [0]]],
      [2],
      null,
    )

    expect(result[0]).toEqual({ a: 1 })
    expect(result[1]).toEqual({ a: 2, b: 'y' })
    expect(result[2]).toBeNull()
  })

  it('turns undefined cells into null and applies the inner converter to each cell', () => {
    const result = buildRows(1, ['a', 'b'], [[undefined], [4]], null, null, (cell) =>
      cell === null ? 'none' : Number(cell) * 2,
    )

    expect(result).toEqual([{ a: 'none', b: 8 }])
  })

  it('returns an empty array for zero rows', () => {
    expect(buildRows(0, ['a'], [[]], null, undefined, null)).toEqual([])
  })
})

describe('many', () => {
  it('maps each item through the converter', () => {
    expect(many([1, 2, 3], (item) => Number(item) + 1)).toEqual([2, 3, 4])
  })

  it('returns null and undefined unchanged', () => {
    expect(many(null, () => 1)).toBeNull()
    expect(many(undefined, () => 1)).toBeUndefined()
  })
})

describe('dict', () => {
  it('maps each value and keeps the keys', () => {
    expect(dict({ a: 1, b: 2 }, (item) => Number(item) * 10)).toEqual({ a: 10, b: 20 })
  })

  it('returns null and undefined unchanged', () => {
    expect(dict(null, () => 1)).toBeNull()
    expect(dict(undefined, () => 1)).toBeUndefined()
  })

  it('keeps a __proto__ key as data', () => {
    const parsed = JSON.parse('{"__proto__": 1}') as Record<string, unknown>

    const result = dict(parsed, (item) => item) as Record<string, unknown>

    expect(Object.keys(result)).toEqual(['__proto__'])
    expect(Object.getPrototypeOf(result)).toBe(Object.prototype)
  })
})

describe('rows', () => {
  it('expands a columnar payload into objects', () => {
    expect(rows([2, ['id'], [[1, 2]], null, null], null)).toEqual([{ id: 1 }, { id: 2 }])
  })

  it('applies the inner converter and honours sparse and null rows', () => {
    expect(
      rows(
        [
          3,
          ['id', 'v'],
          [
            [1, 2, 3],
            [5, 6, 7],
          ],
          [[1, [0]]],
          [2],
        ],
        (cell) => Number(cell) + 1,
      ),
    ).toEqual([{ id: 2 }, { id: 3, v: 7 }, null])
  })

  it('returns null and undefined unchanged', () => {
    expect(rows(null, null)).toBeNull()
    expect(rows(undefined, null)).toBeUndefined()
  })
})
