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

import { decode } from '@msgpack/msgpack'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  decodeWire,
  encodeWire,
  generatedDecodersInUse,
  loadWireSchema,
  resetWire,
  setWireSchema,
  WireSchemaError,
  wireSchemaInUse,
  type WireSchema,
} from '../wire'
import { typesHash } from '../../generated/wire.generated'
import {
  bytes,
  deferred,
  jsonResponse,
  schemaA,
  schemaB,
  type Deferred,
} from '../../test-support/wireTestKit'

const fetchMock = vi.fn<typeof fetch>()
let pending: Deferred<Response>[] = []

function answer(index: number, schema: WireSchema): void {
  pending[index]!.resolve(jsonResponse(200, schema))
}

async function fetches(count: number): Promise<void> {
  await vi.waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(count))
}

describe('loading the wire schema', () => {
  beforeEach(() => {
    pending = []
    fetchMock.mockImplementation(() => {
      const next = deferred<Response>()

      pending.push(next)

      return next.promise
    })
    vi.stubGlobal('fetch', fetchMock)
    resetWire()
  })

  afterEach(() => {
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('V-L1 shares one fetch between callers on a cold module', async () => {
    const calls = [loadWireSchema(), loadWireSchema(), loadWireSchema()]

    answer(0, schemaA)

    const [first, second, third] = await Promise.all(calls)

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(second).toBe(first)
    expect(third).toBe(first)
  })

  it('V-L2 does not fetch the hash it holds', async () => {
    setWireSchema(schemaA)

    await expect(loadWireSchema('A')).resolves.toBe(schemaA)
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('V-L3 fetches a hash it does not hold and adopts it', async () => {
    setWireSchema(schemaA)

    const call = loadWireSchema('B')

    answer(0, schemaB)

    expect((await call).hash).toBe('B')
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(wireSchemaInUse()).toBe('B')
  })

  it('V-L4 fetches once more when the fetch it joined returns another hash', async () => {
    const first = loadWireSchema()
    const second = loadWireSchema('B')

    answer(0, schemaA)
    await fetches(2)
    answer(1, schemaB)

    expect((await first).hash).toBe('A')
    expect((await second).hash).toBe('B')
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('V-L5 shares the second fetch between joiners', async () => {
    const calls = [loadWireSchema(), loadWireSchema('B'), loadWireSchema('B')]

    answer(0, schemaA)
    await fetches(2)
    answer(1, schemaB)

    const results = await Promise.all(calls)

    expect(results.map((schema) => schema.hash)).toEqual(['A', 'B', 'B'])
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('V-L6 does not loop when the second fetch returns the old hash too', async () => {
    const first = loadWireSchema()
    const second = loadWireSchema('B')

    answer(0, schemaA)
    await fetches(2)
    answer(1, schemaA)

    await first
    expect((await second).hash).toBe('A')
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('V-L7 rejects every joined caller and fetches again afterwards', async () => {
    const calls = Promise.allSettled([loadWireSchema(), loadWireSchema()])

    pending[0]!.resolve(jsonResponse(503, {}))

    for (const result of await calls) {
      expect(result.status).toBe('rejected')
      expect((result as PromiseRejectedResult).reason).toBeInstanceOf(WireSchemaError)
      expect((result as PromiseRejectedResult).reason.status).toBe(503)
    }

    const again = loadWireSchema()

    await fetches(2)
    answer(1, schemaA)
    await expect(again).resolves.toMatchObject({ hash: 'A' })
  })

  it('V-L8 marks a platform hold on the error', async () => {
    const call = loadWireSchema()

    pending[0]!.resolve(jsonResponse(503, {}, { 'X-Platform-Hold': 'true' }))

    await expect(call).rejects.toMatchObject({ status: 503, platformHold: true })
  })

  it('V-L9 lets the last write win when a schema is set while a fetch is pending', async () => {
    const call = loadWireSchema()

    setWireSchema(schemaB)
    answer(0, schemaA)

    expect((await call).hash).toBe('A')
    expect(wireSchemaInUse()).toBe('A')
  })

  it('V-L10 fetches again after a network failure', async () => {
    const failed = loadWireSchema()

    pending[0]!.reject(new TypeError('offline'))
    await expect(failed).rejects.toThrow('offline')

    const again = loadWireSchema()

    await fetches(2)
    answer(1, schemaA)
    await expect(again).resolves.toMatchObject({ hash: 'A' })
  })

  it('V-L11 revalidates the schema as a same-origin JSON request', async () => {
    const call = loadWireSchema()

    answer(0, schemaA)
    await call

    expect(fetchMock.mock.calls[0]).toEqual([
      '/api/WireSchema',
      { cache: 'no-cache', credentials: 'same-origin', headers: { Accept: 'application/json' } },
    ])
  })

  it('V-L12 keeps the schema a fetch delivers after a reset, without fetching again', async () => {
    const call = loadWireSchema()

    resetWire()
    answer(0, schemaA)
    await call

    await expect(loadWireSchema()).resolves.toMatchObject({ hash: 'A' })
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('V-L13 drops the generated decoders when the types hash moves on', () => {
    setWireSchema({ ...schemaA, typesHash })
    expect(generatedDecodersInUse()).toBe(true)

    setWireSchema({ ...schemaB, typesHash: 'other' })
    expect(generatedDecodersInUse()).toBe(false)
    expect(decodeWire(bytes(['p', 'q']), 'Jube.Child')).toEqual({ title: 'p', label: 'q' })
  })

  it('V-L14 encodes with the positions of the schema now in use', () => {
    setWireSchema(schemaA)
    expect(decode(encodeWire('Jube.Child', { label: 'l', title: 't' }))).toEqual(['l', 't'])

    setWireSchema(schemaB)
    expect(decode(encodeWire('Jube.Child', { label: 'l', title: 't' }))).toEqual(['t', 'l'])
  })

  it('V-L15 decodes with the names of the schema now in use', () => {
    setWireSchema(schemaA)
    expect(decodeWire(bytes(['p', 'q']), 'Jube.Child')).toEqual({ label: 'p', title: 'q' })

    setWireSchema(schemaB)
    expect(decodeWire(bytes(['p', 'q']), 'Jube.Child')).toEqual({ title: 'p', label: 'q' })
  })
})
