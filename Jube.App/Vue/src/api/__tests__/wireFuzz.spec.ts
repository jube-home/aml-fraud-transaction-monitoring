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

import { encode } from '@msgpack/msgpack'
import { beforeEach, describe, expect, it } from 'vitest'
import {
  decodeColumnarJson,
  decodeWire,
  encodeWire,
  requestShape,
  resetWire,
  setWireSchema,
  type WireRoute,
  type WireSchema,
  type WireType,
} from '../wire'
import { inflateLz4 } from '../wireCompression'
import { bytes, hexBytes, random, serverCompressed } from '../../test-support/wireTestKit'

type Next = () => number

const seed = 20261218
const scalars = ['string', 'char', 'int', 'double', 'bool', 'guid', 'date', 'any', 'bytes']

function below(next: Next, count: number): number {
  return Math.floor(next() * count)
}

function pick<T>(next: Next, items: readonly T[]): T {
  return items[below(next, items.length)]!
}

function makeTypes(next: Next): Record<string, WireType> {
  const types: Record<string, WireType> = {}

  for (let depth = 3; depth >= 1; depth -= 1) {
    const count = 1 + below(next, 6)

    types[`T${depth}`] = {
      fields: Array.from({ length: count }, (_, index) => {
        const nested = depth < 3 && next() < 0.35
        const base = nested ? `T${depth + 1}` : pick(next, scalars)
        const form = pick(next, ['', '', '', '[]', '{}', '{}#'])

        return { index, name: `f${index}`, type: base + form }
      }),
    }
  }

  return types
}

function scalar(next: Next, shape: string): unknown {
  switch (shape) {
    case 'int':
      return below(next, 2_000_000) - 1_000_000
    case 'double':
      return below(next, 1_000_000) / 1024
    case 'bool':
      return next() < 0.5
    case 'char':
      return String.fromCharCode(97 + below(next, 26))
    case 'guid':
      return '3f2504e0-4f89-11d3-9a0c-0305e82c3301'
    case 'date':
      return new Date(1_700_000_000_000 + below(next, 1_000_000_000))
    case 'string':
      return pick(next, ['', 'plain', 'zażółć', '漢字', 'x'.repeat(40)])
    case 'bytes':
      return new Uint8Array(Array.from({ length: below(next, 5) }, () => below(next, 256)))
    default:
      return pick(next, [1, 'two', null, false, { k: 'v' }, [1, [2]], {}])
  }
}

function valueOf(next: Next, types: Record<string, WireType>, shape: string): unknown {
  if (next() < 0.12) return null

  if (shape.endsWith('{}#')) {
    const cell = shape.slice(0, -3)

    return Array.from({ length: below(next, 4) }, () => {
      if (next() < 0.15) return null

      const row: Record<string, unknown> = {}

      for (const key of ['a', 'b', 'c']) {
        if (next() < 0.7) row[key] = valueOf(next, types, cell)
      }

      return row
    })
  }

  if (shape.endsWith('[]'))
    return Array.from({ length: below(next, 3) }, () => valueOf(next, types, shape.slice(0, -2)))

  if (shape.endsWith('{}'))
    return {
      k1: valueOf(next, types, shape.slice(0, -2)),
      k2: valueOf(next, types, shape.slice(0, -2)),
    }

  const described = types[shape]

  if (described === undefined) return scalar(next, shape)

  return Object.fromEntries(
    described.fields.map((field) => [field.name, valueOf(next, types, field.type)]),
  )
}

function normalised(value: unknown): unknown {
  if (value instanceof Date) return value.toISOString()

  if (value instanceof Uint8Array) return Array.from(value)

  if (Array.isArray(value)) return value.map(normalised)

  if (typeof value !== 'object' || value === null) return value

  return Object.fromEntries(Object.entries(value).map(([key, item]) => [key, normalised(item)]))
}

function samples(count: number): { schema: WireSchema; shape: string; value: unknown }[] {
  const next = random(seed)

  return Array.from({ length: count }, (_, index) => {
    const types = makeTypes(next)
    const shape = pick(next, ['T1', 'T1', 'T1[]', 'T1{}', 'T1{}#'])

    return {
      schema: { hash: `s${index}`, types, routes: [] },
      shape,
      value: valueOf(next, types, shape),
    }
  })
}

function prototypes(): unknown {
  return [Object.getOwnPropertyNames(Object.prototype), Object.getOwnPropertyNames(Array.prototype)]
}

function attempt(run: () => unknown): void {
  try {
    run()
  } catch (error) {
    expect(error).toBeInstanceOf(Error)
  }
}

const hostileKeys = ['__proto__', 'constructor', 'prototype', 'toString', 'hasOwnProperty']

function expectOwnHostileKeys(row: unknown): void {
  for (const key of hostileKeys)
    expect(Object.getOwnPropertyDescriptor(row, key)?.value).toBe(`sent ${key}`)

  expect(Object.getPrototypeOf(row)).toBe(Object.prototype)
}

const pair: WireSchema = {
  hash: 'pair',
  types: {
    Pair: {
      fields: [
        { index: 0, name: 'left', type: 'string' },
        { index: 1, name: 'right', type: 'int' },
      ],
    },
  },
  routes: [],
}

describe('fuzzing the wire codec', () => {
  beforeEach(() => {
    resetWire()
  })

  it('V-Z1 gives back what it encodes over 500 random schemas', () => {
    const failures: string[] = []

    for (const sample of samples(500)) {
      setWireSchema(sample.schema)

      const decoded = decodeWire(encodeWire(sample.shape, sample.value), sample.shape)

      try {
        expect(normalised(decoded)).toEqual(normalised(sample.value))
      } catch {
        failures.push(
          `${sample.schema.hash} ${sample.shape} ${JSON.stringify(sample.schema.types)}`,
        )
      }
    }

    expect(failures.slice(0, 3)).toEqual([])
  })

  it('V-Z2 leaves the prototypes alone however a byte is altered', () => {
    const next = random(seed + 1)
    const before = prototypes()

    for (const sample of samples(200)) {
      setWireSchema(sample.schema)

      const altered = new Uint8Array(encodeWire(sample.shape, sample.value).slice(0))

      altered[below(next, altered.length)] = below(next, 256)

      attempt(() => decodeWire(altered.buffer, sample.shape))
    }

    expect(({} as Record<string, unknown>).polluted).toBeUndefined()
    expect(prototypes()).toEqual(before)
  })

  it('V-Z3 ends on every prefix of a body', () => {
    const before = prototypes()

    for (const sample of samples(20)) {
      setWireSchema(sample.schema)

      const whole = encodeWire(sample.shape, sample.value)

      for (let length = 0; length < whole.byteLength; length += 1)
        attempt(() => decodeWire(whole.slice(0, length), sample.shape))
    }

    expect(prototypes()).toEqual(before)
  })

  it('V-Z4 keeps hostile keys as own properties of maps, row grids and columnar JSON', () => {
    const before = prototypes()
    const sent = Object.fromEntries(hostileKeys.map((key) => [key, `sent ${key}`]))
    const columns = hostileKeys.map((key) => [`sent ${key}`])

    setWireSchema(pair)

    expectOwnHostileKeys(decodeWire(bytes(sent), 'any{}'))
    expectOwnHostileKeys(decodeWire(encodeWire('any{}', sent), 'any{}'))
    expectOwnHostileKeys(
      (decodeWire(bytes([1, hostileKeys, columns, null, null]), 'any{}#') as unknown[])[0],
    )
    expectOwnHostileKeys((decodeWire(encodeWire('any{}#', [sent]), 'any{}#') as unknown[])[0])
    expectOwnHostileKeys(
      (decodeColumnarJson({ count: 1, keys: hostileKeys, columns }, 'any{}#') as unknown[])[0],
    )
    expect(prototypes()).toEqual(before)
  })

  it('V-Z5 reads a short array as nulls and ignores extra positions', () => {
    setWireSchema(pair)

    expect(decodeWire(bytes([]), 'Pair')).toEqual({ left: null, right: null })
    expect(decodeWire(bytes(['a']), 'Pair')).toEqual({ left: 'a', right: null })
    expect(decodeWire(bytes(['a', 2, 'later', 4]), 'Pair')).toEqual({ left: 'a', right: 2 })
  })

  it('V-Z6 still decodes after rows whose counts and indexes do not add up', () => {
    setWireSchema(pair)

    for (const rows of [
      [1, ['a'], [['x']], [[7, [0]]], null],
      [1, ['a'], [['x']], null, [9]],
      [50, ['a'], [['x']], null, null],
      [-1, ['a'], [['x']], null, null],
      [1, ['a', 'b'], [], null, null],
    ])
      attempt(() => decodeWire(bytes(rows), 'any{}#'))

    expect(decodeWire(bytes([1, ['a'], [['x']], null, null]), 'any{}#')).toEqual([{ a: 'x' }])
    expect(decodeWire(bytes(['a', 2]), 'Pair')).toEqual({ left: 'a', right: 2 })
  })

  it('V-Z7 refuses a mutated LZ4 header with its own errors', () => {
    const whole = new Uint8Array(hexBytes(serverCompressed))
    const unexpected: string[] = []

    for (let index = 0; index < 10; index += 1) {
      for (let replacement = 0; replacement < 256; replacement += 1) {
        if (replacement === whole[index]) continue

        const altered = whole.slice()

        altered[index] = replacement

        try {
          inflateLz4(altered.buffer)
          unexpected.push(`${index}=${replacement} accepted`)
        } catch (error) {
          const message = (error as Error).message

          if (!message.startsWith('A compressed MessagePack body'))
            unexpected.push(`${index}=${replacement} ${message}`)
        }
      }
    }

    expect(unexpected.slice(0, 5)).toEqual([])
  })

  it('V-Z8 picks the matching template with the most literal segments', () => {
    const next = random(seed + 2)
    const words = ['api', 'case', 'rows', 'a.b', 'x']
    const segment = () =>
      next() < 0.3 ? pick(next, ['{id}', '{id:int}', '{key:guid}']) : pick(next, words)
    const routes: WireRoute[] = Array.from({ length: 300 }, (_, index) => {
      const parts = Array.from({ length: 1 + below(next, 4) }, segment)

      if (next() < 0.1) parts.push('{*rest}')

      return { method: pick(next, ['GET', 'POST']), template: parts.join('/'), shape: `S${index}` }
    })
    const literals = (route: WireRoute) =>
      route.template.split('/').filter((part) => !part.startsWith('{')).length
    const matches = (route: WireRoute, path: string[]) => {
      const parts = route.template.split('/')
      const open = parts.at(-1)!.startsWith('{*')

      return (
        (open ? path.length >= parts.length : path.length === parts.length) &&
        parts.every(
          (part, at) => part.startsWith('{') || part.toLowerCase() === path[at]?.toLowerCase(),
        )
      )
    }

    setWireSchema({ hash: 'routes', types: {}, routes })

    for (let round = 0; round < 1000; round += 1) {
      const path = Array.from({ length: 1 + below(next, 5) }, () => pick(next, [...words, '12']))
      const method = pick(next, ['GET', 'POST'])
      const candidates = routes.filter((route) => route.method === method && matches(route, path))
      const address =
        pick(next, ['/', '']) +
        path.join('/') +
        pick(next, ['', '/']) +
        pick(next, ['', '?a=1/b', '?x={id}'])
      const shape = requestShape(next() < 0.5 ? method : method.toLowerCase(), address)

      if (candidates.length === 0) {
        expect(shape, address).toBeUndefined()
        continue
      }

      const most = Math.max(...candidates.map(literals))

      expect(candidates.filter((route) => literals(route) === most).map((r) => r.shape)).toContain(
        shape,
      )
    }
  })
})
