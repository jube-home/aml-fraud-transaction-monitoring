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

import { decode, decodeTimestampExtension, encode, ExtensionCodec } from '@msgpack/msgpack'
import { inflateLz4, lz4Name } from './wireCompression'
import { noteSessionExpiry } from '../auth/sessionExpiry'
import { buildRows, setOwn, type Convert } from './wireRuntime'
import {
  decoders as compiledDecoders,
  typesHash as compiledTypesHash,
} from '../generated/wire.generated'

export const messagePackType = 'application/x-msgpack'
export const columnarJsonType = 'application/vnd.jube.columnar+json'
export const wireShapeHeader = 'X-Wire-Shape'
export const wireSchemaHeader = 'X-Wire-Schema'

const schemaPath = '/api/WireSchema'
const timestampExtension = -1
const defaultDate = new Date('0001-01-01T00:00:00.000Z')

export interface WireField {
  index: number
  name: string
  type: string
}

export interface WireType {
  fields: WireField[]
}

export interface WireRoute {
  method: string
  template: string
  shape: string
}

const wireModeMessagePack = 3

export interface WireSchema {
  hash: string
  modeId?: number
  typesHash?: string
  generatedDecoders?: boolean
  encryption?: boolean
  encryptionPublicKey?: string
  types: Record<string, WireType>
  routes: WireRoute[]
  defaults?: Record<string, Record<string, unknown>>
}

interface CompiledRoute {
  method: string
  pattern: RegExp
  literals: number
  shape: string
}

export class WireSchemaError extends Error {
  readonly status: number
  readonly platformHold: boolean

  constructor(status: number, platformHold = false) {
    super(`Wire schema unavailable (HTTP ${status}).`)
    this.name = 'WireSchemaError'
    this.status = status
    this.platformHold = platformHold
  }
}

const codec = new ExtensionCodec()

codec.register({
  type: timestampExtension,
  encode: () => null,
  decode: (data: Uint8Array) => {
    return decodeTimestampExtension(data).toISOString()
  },
})

let schema: WireSchema | undefined
let loading: Promise<WireSchema> | undefined
let routes: CompiledRoute[] = []
let generatedDecoders: Record<string, (value: unknown) => unknown> | undefined
const walkers = new Map<string, Convert>()
let decoders = new Map<string, Convert>()
let encoders = new Map<string, Convert>()

export function resetWire(): void {
  schema = undefined
  loading = undefined
  routes = []
  decoders = new Map()
  encoders = new Map()
  walkers.clear()
  generatedDecoders = undefined
}

export function setWireSchema(next: WireSchema): void {
  schema = next
  generatedDecoders =
    next.generatedDecoders !== false && next.typesHash === compiledTypesHash
      ? compiledDecoders
      : undefined
  decoders = new Map()
  encoders = new Map()
  walkers.clear()
  routes = next.routes
    .map((route) => compileRoute(route))
    .sort((left, right) => right.literals - left.literals)
}

function compileRoute(route: WireRoute): CompiledRoute {
  const segments = route.template.split('/').filter((segment) => segment.length > 0)
  let literals = 0

  const pattern = segments
    .map((segment) => {
      if (!segment.startsWith('{')) {
        literals += 1

        return escapePattern(segment)
      }

      return segment.startsWith('{*') ? '.+' : '[^/]+'
    })
    .join('/')

  return {
    method: route.method,
    pattern: new RegExp('^/?' + pattern + '/?$', 'i'),
    literals,
    shape: route.shape,
  }
}

function escapePattern(text: string): string {
  return text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}

export async function loadWireSchema(hash?: string): Promise<WireSchema> {
  if (schema && (hash === undefined || schema.hash === hash)) return schema

  const joined = loading !== undefined
  const loaded = await fetchWireSchema()

  return joined && hash !== undefined && loaded.hash !== hash ? fetchWireSchema() : loaded
}

export function reloadWireSchema(): Promise<WireSchema> {
  return fetchWireSchema()
}

export function wireSchemaInUse(): string | undefined {
  return schema?.hash
}

function fetchWireSchema(): Promise<WireSchema> {
  loading ??= fetch(schemaPath, {
    headers: { Accept: 'application/json' },
    credentials: 'same-origin',
    cache: 'no-cache',
  })
    .then(async (response) => {
      if (!response.ok)
        throw new WireSchemaError(
          response.status,
          response.headers.get('X-Platform-Hold') === 'true',
        )

      noteSessionExpiry(undefined, response.headers.get('Date'))

      const next = (await response.json()) as WireSchema

      setWireSchema(next)

      return next
    })
    .finally(() => {
      loading = undefined
    })

  return loading
}

export function generatedDecodersInUse(): boolean {
  return generatedDecoders !== undefined
}

export function wireEncryptionKey(): string | undefined {
  return schema?.encryption === true && schema.encryptionPublicKey
    ? schema.encryptionPublicKey
    : undefined
}

export function requestShape(method: string, path: string): string | undefined {
  if (schema?.modeId !== undefined && schema.modeId !== wireModeMessagePack) return undefined

  const pathOnly = path.split('?')[0] ?? path
  const upper = method.toUpperCase()

  return routes.find((route) => route.method === upper && route.pattern.test(pathOnly))?.shape
}

const columnarSuffix = '{}#'

function splitShape(shape: string): {
  base: string
  many: boolean
  map: boolean
  nullable: boolean
} {
  let base = shape
  let many = false
  let map = false

  if (base.endsWith('[]')) {
    many = true
    base = base.slice(0, -2)
  } else if (base.endsWith('{}')) {
    map = true
    base = base.slice(0, -2)
  }

  const nullable = base.endsWith('?')

  if (nullable) base = base.slice(0, -1)

  return { base, many, map, nullable }
}

const primitiveTags = new Set([
  'string',
  'char',
  'int',
  'double',
  'bool',
  'guid',
  'date',
  'any',
  'bytes',
])

function decoderFor(shape: string): Convert {
  if (decoders.has(shape)) return decoders.get(shape) ?? null

  const { base, many, map } = splitShape(shape)
  let compiled: Convert

  if (shape.endsWith(columnarSuffix)) {
    const inner = decoderFor(shape.slice(0, -columnarSuffix.length))

    compiled = (value) => {
      if (value == null) return value

      const [rowCount, keys, columns, sparse, nullRows] = value as [
        number,
        string[],
        unknown[][],
        [number, number[]][] | null,
        number[] | null,
      ]

      return buildRows(rowCount, keys, columns, sparse, nullRows, inner)
    }
  } else if (many || map) {
    const inner = decoderFor(shape.slice(0, -2))

    if (inner === null) {
      compiled = null
    } else if (many) {
      compiled = (value) => (value == null ? value : (value as unknown[]).map(inner))
    } else {
      compiled = (value) => {
        if (value == null) return value

        const result: Record<string, unknown> = {}

        for (const [key, item] of Object.entries(value as Record<string, unknown>)) {
          setOwn(result, key, inner(item))
        }

        return result
      }
    }
  } else if (primitiveTags.has(base)) {
    compiled = null
  } else if (generatedDecoders?.[base] !== undefined) {
    compiled = generatedDecoders[base]!
  } else {
    let fields: { name: string; index: number; convert: Convert }[] | undefined

    compiled = (value) => {
      if (value == null) return value

      fields ??= fieldsOf(base).map((field) => ({
        name: field.name,
        index: field.index,
        convert: decoderFor(field.type),
      }))

      const source = value as unknown[]
      const result: Record<string, unknown> = {}

      for (const field of fields) {
        const item = source[field.index] ?? null

        result[field.name] = field.convert === null ? item : field.convert(item)
      }

      return result
    }
  }

  decoders.set(shape, compiled)

  return compiled
}

interface ColumnarJsonRows {
  count: number
  keys: string[]
  columns: unknown[][]
  missing?: [number, number[]][] | null
  nulls?: number[] | null
}

function walkerFor(shape: string, visiting: Set<string> = new Set()): Convert {
  if (walkers.has(shape)) return walkers.get(shape) ?? null

  const { base, many, map } = splitShape(shape)
  let compiled: Convert = null

  if (shape.endsWith(columnarSuffix)) {
    compiled = (value) => {
      if (value == null) return value

      const rows = value as ColumnarJsonRows

      return buildRows(rows.count, rows.keys, rows.columns, rows.missing, rows.nulls, null)
    }
  } else if (many || map) {
    const inner = walkerFor(shape.slice(0, -2), visiting)

    if (inner === null) {
      compiled = null
    } else if (many) {
      compiled = (value) => {
        if (value == null) return value

        const list = value as unknown[]

        for (let index = 0; index < list.length; index += 1) list[index] = inner(list[index])

        return list
      }
    } else {
      compiled = (value) => {
        if (value == null) return value

        const record = value as Record<string, unknown>

        for (const key of Object.keys(record)) record[key] = inner(record[key])

        return record
      }
    }
  } else if (!primitiveTags.has(base) && !visiting.has(base)) {
    visiting.add(base)

    const fields = fieldsOf(base)
      .map((field) => ({ name: field.name, convert: walkerFor(field.type, visiting) }))
      .filter((field) => field.convert !== null)

    visiting.delete(base)

    if (fields.length > 0) {
      compiled = (value) => {
        if (value == null) return value

        const record = value as Record<string, unknown>

        for (const field of fields) {
          if (field.name in record) record[field.name] = field.convert!(record[field.name])
        }

        return record
      }
    }
  }

  walkers.set(shape, compiled)

  return compiled
}

export function decodeColumnarJson(value: unknown, shape: string): unknown {
  const convert = walkerFor(shape)

  return convert === null ? value : convert(value)
}

function defaultFor(base: string): unknown {
  switch (base) {
    case 'int':
    case 'double':
      return 0
    case 'bool':
      return false
    case 'char':
      return '\u0000'
    case 'guid':
      return '00000000-0000-0000-0000-000000000000'
    case 'date':
      return defaultDate
    default:
      return null
  }
}

function carriedDefault(type: string, name: string): unknown {
  const defaults = schema?.defaults

  if (defaults === undefined || !Object.prototype.hasOwnProperty.call(defaults, type))
    return undefined

  const members = defaults[type]!

  return Object.prototype.hasOwnProperty.call(members, name) ? members[name] : undefined
}

function fresh(value: unknown): unknown {
  if (Array.isArray(value)) return []

  return typeof value === 'object' && value !== null ? {} : value
}

function encoderFor(shape: string): Convert {
  if (encoders.has(shape)) return encoders.get(shape) ?? null

  const { base, many, map, nullable } = splitShape(shape)
  let compiled: Convert

  if (shape.endsWith(columnarSuffix)) {
    const inner = encoderFor(shape.slice(0, -columnarSuffix.length))

    compiled = (value) => {
      if (value == null) return value

      const rows = value as (Record<string, unknown> | null)[]
      const keys: string[] = []
      const seen = new Set<string>()
      const nullRows: number[] = []

      rows.forEach((row, index) => {
        if (row == null) {
          nullRows.push(index)
          return
        }

        for (const key of Object.keys(row)) {
          if (!seen.has(key)) {
            seen.add(key)
            keys.push(key)
          }
        }
      })

      const sparse: [number, number[]][] = []
      let anySparse = false

      const columns = keys.map((key, column) =>
        rows.map((row, index) => {
          if (row == null) return null

          if (!Object.prototype.hasOwnProperty.call(row, key)) {
            const last = sparse[sparse.length - 1]

            if (last !== undefined && last[0] === column) last[1].push(index)
            else sparse.push([column, [index]])

            anySparse = true

            return null
          }

          const cell = row[key]

          return inner === null ? (cell ?? null) : inner(cell)
        }),
      )

      return [
        rows.length,
        keys,
        columns,
        anySparse ? sparse : null,
        nullRows.length > 0 ? nullRows : null,
      ]
    }
  } else if (many || map) {
    const inner = encoderFor(shape.slice(0, -2))

    if (inner === null) {
      compiled = null
    } else if (many) {
      compiled = (value) => (value == null ? value : (value as unknown[]).map(inner))
    } else {
      compiled = (value) => {
        if (value == null) return value

        const result: Record<string, unknown> = {}

        for (const [key, item] of Object.entries(value as Record<string, unknown>)) {
          setOwn(result, key, inner(item))
        }

        return result
      }
    }
  } else if (primitiveTags.has(base)) {
    const fallback = nullable ? null : defaultFor(base)

    compiled = (value) => {
      if (value === undefined) return fallback

      if (value === null) return null

      return base === 'date' && typeof value === 'string' ? new Date(value) : value
    }
  } else {
    let fields: { name: string; index: number; convert: Convert; fallback: unknown }[] | undefined
    let length = 0

    compiled = (value) => {
      if (value == null) return null

      if (fields === undefined) {
        const described = fieldsOf(base)

        fields = described.map((field) => ({
          name: field.name,
          index: field.index,
          convert: encoderFor(field.type),
          fallback: carriedDefault(base, field.name),
        }))
        length = described.reduce((highest, field) => Math.max(highest, field.index + 1), 0)
      }

      const source = value as Record<string, unknown>
      const result: unknown[] = new Array<unknown>(length).fill(null)

      for (const field of fields) {
        let item = source[field.name]

        if (item === undefined && field.fallback !== undefined) item = fresh(field.fallback)

        result[field.index] = field.convert === null ? (item ?? null) : field.convert(item)
      }

      return result
    }
  }

  encoders.set(shape, compiled)

  return compiled
}

function fieldsOf(type: string): WireField[] {
  const described = schema?.types[type]

  if (described === undefined) throw new Error(`Wire type ${type} is not in the loaded schema.`)

  return described.fields
}

const protoKey = '__proto__'
const protoStandIn = '\u0000__proto__'
const keyText = new TextDecoder('utf-8', { ignoreBOM: true })
let protoKeySeen = false

const protoSafeKeys = {
  canBeCached: (byteLength: number): boolean => byteLength === protoKey.length,
  decode: (bytes: Uint8Array, offset: number, byteLength: number): string => {
    const key = keyText.decode(bytes.subarray(offset, offset + byteLength))

    if (key !== protoKey) return key

    protoKeySeen = true

    return protoStandIn
  },
}

function restoreProtoKeys(value: unknown): unknown {
  if (Array.isArray(value)) return value.map(restoreProtoKeys)

  if (
    typeof value !== 'object' ||
    value === null ||
    Object.getPrototypeOf(value) !== Object.prototype
  )
    return value

  const result: Record<string, unknown> = {}

  for (const [key, item] of Object.entries(value))
    setOwn(result, key === protoStandIn ? protoKey : key, restoreProtoKeys(item))

  return result
}

export function decodeWire(
  buffer: ArrayBuffer,
  shape: string,
  compression?: string | null,
): unknown {
  if (compression !== undefined && compression !== null && compression !== lz4Name)
    throw new Error(`Unknown wire compression ${compression}.`)

  const body = compression === lz4Name ? inflateLz4(buffer) : buffer
  protoKeySeen = false

  const decoded = decode(body, { extensionCodec: codec, keyDecoder: protoSafeKeys })
  const value = protoKeySeen ? restoreProtoKeys(decoded) : decoded
  const convert = decoderFor(shape)

  return convert === null ? value : convert(value)
}

export function encodeWire(shape: string, body: unknown): ArrayBuffer {
  const convert = encoderFor(shape)
  const packed = encode(convert === null ? body : convert(body))

  return packed.buffer.slice(
    packed.byteOffset,
    packed.byteOffset + packed.byteLength,
  ) as ArrayBuffer
}
