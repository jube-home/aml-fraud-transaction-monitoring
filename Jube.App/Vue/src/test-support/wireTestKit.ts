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
import {
  messagePackType,
  wireSchemaHeader,
  wireShapeHeader,
  type WireSchema,
  type WireType,
} from '../api/wire'

export function random(seed: number): () => number {
  let state = seed

  return () => {
    state = (state * 1664525 + 1013904223) % 4294967296

    return state / 4294967296
  }
}

export function bytes(value: unknown): ArrayBuffer {
  const packed = encode(value)

  return packed.buffer.slice(
    packed.byteOffset,
    packed.byteOffset + packed.byteLength,
  ) as ArrayBuffer
}

export function packedResponse(
  shape: string,
  value: unknown,
  hash: string,
  init: ResponseInit = {},
): Response {
  const headers = new Headers(init.headers)

  headers.set('Content-Type', messagePackType)
  headers.set(wireShapeHeader, shape)
  headers.set(wireSchemaHeader, hash)

  return new Response(bytes(value), { ...init, status: init.status ?? 200, headers })
}

export function jsonResponse(
  status: number,
  body: unknown,
  headers: Record<string, string> = {},
): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json', ...headers },
  })
}

export function refusal(hash: string): Response {
  return new Response(null, { status: 412, headers: { [wireSchemaHeader]: hash } })
}

export interface Deferred<T> {
  promise: Promise<T>
  resolve: (value: T) => void
  reject: (error: unknown) => void
}

export function deferred<T>(): Deferred<T> {
  let resolve!: (value: T) => void
  let reject!: (error: unknown) => void

  const promise = new Promise<T>((accept, refuse) => {
    resolve = accept
    reject = refuse
  })

  return { promise, resolve, reject }
}

function rowType(): WireType {
  return {
    fields: [
      { index: 0, name: 'id', type: 'int' },
      { index: 1, name: 'name', type: 'string' },
      { index: 2, name: 'when', type: 'date' },
      { index: 3, name: 'child', type: 'Jube.Child' },
      { index: 4, name: 'children', type: 'Jube.Child[]' },
      { index: 5, name: 'extras', type: 'any{}' },
      { index: 6, name: 'score', type: 'double?' },
      { index: 7, name: 'active', type: 'bool' },
      { index: 8, name: 'interval', type: 'char' },
    ],
  }
}

function schemaOf(hash: string, first: string, second: string): WireSchema {
  return {
    hash,
    types: {
      'Jube.Row': rowType(),
      'Jube.Child': {
        fields: [
          { index: 0, name: first, type: 'string' },
          { index: 1, name: second, type: 'string' },
        ],
      },
    },
    routes: [
      { method: 'POST', template: 'api/Row', shape: 'Jube.Row' },
      { method: 'PUT', template: 'api/Row/{id:int}', shape: 'Jube.Row' },
      { method: 'POST', template: 'api/Child', shape: 'Jube.Child' },
      { method: 'PUT', template: 'api/Child', shape: 'Jube.Child' },
      { method: 'PATCH', template: 'api/Child', shape: 'Jube.Child' },
      { method: 'DELETE', template: 'api/Child', shape: 'Jube.Child' },
    ],
  }
}

export const schemaA: WireSchema = schemaOf('A', 'label', 'title')

export const schemaB: WireSchema = schemaOf('B', 'title', 'label')

export function headersOf(init: RequestInit | undefined): Record<string, string> {
  return (init?.headers ?? {}) as Record<string, string>
}

export const serverCompressed =
  'C8012363D20000053FF91ADC002893A3474554AC6170692F456E746974792F30AE4A7562652E44746F2E5468696E6793A4504F5322001C3122000C43001C3221000D43001C3322000C43001C3421000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D43000DA8000C43000DA7000D430007A800505468696E67'

export const compressedSchema = {
  hash: 'z',
  types: {
    'Jube.Dto.Query.WireSchema.WireSchemaRouteDto': {
      fields: [
        { index: 0, name: 'method', type: 'string' },
        { index: 1, name: 'template', type: 'string' },
        { index: 2, name: 'shape', type: 'string' },
      ],
    },
  },
  routes: [],
}

export const compressedShape = 'Jube.Dto.Query.WireSchema.WireSchemaRouteDto[]'

export function hexBytes(hex: string): ArrayBuffer {
  return Uint8Array.from(hex.match(/../g)!.map((pair) => parseInt(pair, 16))).buffer
}
