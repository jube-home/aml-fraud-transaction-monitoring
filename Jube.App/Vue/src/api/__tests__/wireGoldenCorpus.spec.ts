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

import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import process from 'node:process'
import { fileURLToPath } from 'node:url'
import { beforeAll, beforeEach, describe, expect, it } from 'vitest'
import { typesHash } from '../../generated/wire.generated'
import typesFile from '../../generated/wireTypes.generated.json'
import {
  decodeWire,
  encodeWire,
  generatedDecodersInUse,
  resetWire,
  setWireSchema,
  type WireSchema,
  type WireType,
} from '../wire'

interface Sample {
  shape: string
  variant: string
  json: unknown
}

interface ServerResponse extends Sample {
  hex: string
  compression?: string | null
}

interface ServerCorpus {
  typesHash: string
  defaults?: Record<string, Record<string, unknown>>
  responses: ServerResponse[]
  requests: Sample[]
}

interface ClientCorpus {
  typesHash: string
  requests: { shape: string; variant: string; hex: string }[]
}

const types = typesFile.types as unknown as Record<string, WireType>
const fixtures = join(dirname(fileURLToPath(import.meta.url)), 'fixtures')
const serverFile = join(fixtures, 'wireGoldenServer.json')
const clientFile = join(fixtures, 'wireGoldenClient.json')
const writing = process.env.JUBE_WIRE_GOLDEN_WRITE === '1'
const regenerate = 'regenerate the corpus with JUBE_WIRE_GOLDEN_WRITE=1 (C#, then vitest)'

let server: ServerCorpus

function parsed(json: unknown): unknown {
  return typeof json === 'string' ? JSON.parse(json) : json
}

function schema(extra: Partial<WireSchema> = {}): WireSchema {
  return { hash: 'golden', types, routes: [], defaults: server.defaults, ...extra }
}

function normalise(value: unknown, shape: string, bytesAsBinary = true): unknown {
  if (value === null || value === undefined) return null

  if (shape.endsWith('{}#')) {
    const cell = shape.slice(0, -3)

    return (value as (Record<string, unknown> | null)[]).map((row) =>
      row === null
        ? null
        : Object.fromEntries(
            Object.entries(row).map(([key, item]) => [key, normalise(item, cell, bytesAsBinary)]),
          ),
    )
  }

  if (shape.endsWith('[]'))
    return (value as unknown[]).map((item) => normalise(item, shape.slice(0, -2), bytesAsBinary))

  if (shape.endsWith('{}'))
    return Object.fromEntries(
      Object.entries(value as object).map(([key, item]) => [
        key,
        normalise(item, shape.slice(0, -2), bytesAsBinary),
      ]),
    )

  const base = shape.endsWith('?') ? shape.slice(0, -1) : shape

  if (base === 'date') return new Date(value as string).toISOString()

  if (base === 'bytes' && bytesAsBinary)
    return Uint8Array.from(atob(value as string), (character) => character.charCodeAt(0))

  const described = types[base]

  if (described === undefined) return value

  const source = value as Record<string, unknown>

  return Object.fromEntries(
    described.fields.map((field) => [
      field.name,
      normalise(
        source[field.name] === undefined
          ? server.defaults?.[base]?.[field.name]
          : source[field.name],
        field.type,
        bytesAsBinary,
      ),
    ]),
  )
}

function binary(value: unknown, shape: string): unknown {
  if (value === null || value === undefined) return value

  if (shape.endsWith('[]') || shape.endsWith('{}#'))
    return (value as unknown[]).map((item) =>
      binary(item, shape.slice(0, shape.endsWith('[]') ? -2 : -3)),
    )

  if (shape.endsWith('{}'))
    return Object.fromEntries(
      Object.entries(value as object).map(([key, item]) => [key, binary(item, shape.slice(0, -2))]),
    )

  const base = shape.endsWith('?') ? shape.slice(0, -1) : shape

  if (base === 'bytes')
    return Uint8Array.from(atob(value as string), (character) => character.charCodeAt(0))

  const described = types[base]

  if (described === undefined) return value

  const result = { ...(value as Record<string, unknown>) }

  for (const field of described.fields) {
    if (result[field.name] !== undefined)
      result[field.name] = binary(result[field.name], field.type)
  }

  return result
}

function hexOf(buffer: ArrayBuffer): string {
  return Array.from(new Uint8Array(buffer), (byte) => byte.toString(16).padStart(2, '0')).join('')
}

function bufferOf(hex: string): ArrayBuffer {
  return Uint8Array.from(hex.match(/../g) ?? [], (pair) => parseInt(pair, 16)).buffer
}

function label(sample: { shape: string; variant: string }): string {
  return `${sample.shape} (${sample.variant})`
}

function responseFailures(): string[] {
  const failures: string[] = []

  for (const sample of server.responses) {
    try {
      const decoded = decodeWire(bufferOf(sample.hex), sample.shape, sample.compression)

      expect(decoded).toEqual(normalise(parsed(sample.json), sample.shape))
    } catch (error) {
      failures.push(`${label(sample)}: ${(error as Error).message.slice(0, 600)}`)
    }
  }

  return failures
}

function encoded(): ClientCorpus {
  const requests = server.requests
    .map((sample) => ({
      shape: sample.shape,
      variant: sample.variant,
      hex: hexOf(encodeWire(sample.shape, binary(parsed(sample.json), sample.shape))),
    }))
    .sort((left, right) => (label(left) < label(right) ? -1 : 1))

  return { typesHash: server.typesHash, requests }
}

describe('the golden wire corpus', () => {
  beforeAll(() => {
    expect(existsSync(serverFile), `${serverFile} is missing: ${regenerate}`).toBe(true)
    server = JSON.parse(readFileSync(serverFile, 'utf8')) as ServerCorpus
  })

  beforeEach(() => {
    resetWire()
  })

  it('V-C1 was written for the types compiled into this client', () => {
    expect(server.typesHash, regenerate).toBe(typesHash)
  })

  it('V-C2 decodes every server response with the runtime decoders', () => {
    setWireSchema(schema())

    expect(generatedDecodersInUse()).toBe(false)
    expect(server.responses.length).toBeGreaterThan(0)
    expect(responseFailures().slice(0, 10)).toEqual([])
  })

  it('V-C3 decodes every server response with the generated decoders', () => {
    setWireSchema(schema({ typesHash }))

    expect(generatedDecodersInUse()).toBe(true)
    expect(responseFailures().slice(0, 10)).toEqual([])
  })

  it('V-C4 encodes every request as the committed client corpus records', () => {
    setWireSchema(schema())

    const actual = encoded()

    if (writing) {
      mkdirSync(fixtures, { recursive: true })
      writeFileSync(clientFile, JSON.stringify(actual, null, 2) + '\n')
    }

    const committed = JSON.parse(readFileSync(clientFile, 'utf8')) as ClientCorpus

    expect(actual.requests.length).toBeGreaterThan(0)
    expect(actual, regenerate).toEqual(committed)
  })

  it('V-C5 round trips every populated request', () => {
    setWireSchema(schema())

    const failures: string[] = []

    for (const sample of server.requests.filter((request) => request.variant === 'populated')) {
      try {
        const body = parsed(sample.json)
        const decoded = decodeWire(
          encodeWire(sample.shape, binary(body, sample.shape)),
          sample.shape,
        )

        expect(decoded).toEqual(normalise(body, sample.shape))
      } catch (error) {
        failures.push(`${label(sample)}: ${(error as Error).message.slice(0, 600)}`)
      }
    }

    expect(failures.slice(0, 10)).toEqual([])
  })
})
