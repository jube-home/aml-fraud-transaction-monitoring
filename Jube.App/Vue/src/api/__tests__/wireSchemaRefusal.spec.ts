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
import { ApiError, resetAntiforgeryToken, setApiHandlers, useApi, useApiResult } from '../useApi'
import { encodeWire, resetWire, setWireSchema, wireSchemaHeader, type WireSchema } from '../wire'
import { encryptedType, wireKeyHeader, wireTimeHeader } from '../wireCrypto'
import {
  decryptIntoThisRealm,
  openRequest,
  sealedResponse,
  sealReply,
  serverKeys,
} from '../../test-support/wireCryptoKit'
import {
  bytes,
  headersOf,
  jsonResponse,
  refusal,
  schemaA,
  schemaB,
} from '../../test-support/wireTestKit'

type Handler = (url: string, init: RequestInit) => Response | Promise<Response>

const body = { label: 'x', title: 'y' }

const fetchMock = vi.fn<typeof fetch>()
const onUnauthorized = vi.fn()

let schemaAnswer: () => Response | Promise<Response>
let schemaCalls = 0
let tokenCalls = 0
let restoreDecrypt: () => void = () => undefined
let sends: { url: string; init: RequestInit }[] = []

function serve(handler: Handler): void {
  fetchMock.mockImplementation(async (input, init) => {
    const url = String(input)

    if (url === '/api/WireSchema') {
      schemaCalls += 1

      return schemaAnswer()
    }

    if (url === '/api/AntiforgeryToken') {
      tokenCalls += 1

      return jsonResponse(200, { token: 'tok' })
    }

    if (init?.signal?.aborted) throw new DOMException('aborted', 'AbortError')

    sends.push({ url, init: init! })

    return handler(url, init!)
  })
}

function refuseThenAccept(accept: () => Response = () => jsonResponse(200, { saved: true })): void {
  serve(() => (sends.length === 1 ? refusal('B') : accept()))
}

function sentHashes(): (string | undefined)[] {
  return sends.map((send) => headersOf(send.init)[wireSchemaHeader])
}

function sentBody(index: number): unknown {
  return decode(sends[index]!.init.body as ArrayBuffer)
}

async function failureOf(promise: Promise<unknown>): Promise<ApiError> {
  const caught = await promise.then(
    () => new Error('resolved'),
    (error: unknown) => error,
  )

  expect(caught).toBeInstanceOf(ApiError)

  return caught as ApiError
}

describe('a write refused for its wire schema', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock)
    resetAntiforgeryToken()
    resetWire()
    setWireSchema(schemaA)
    onUnauthorized.mockReset()
    setApiHandlers({ onUnauthorized })
    schemaAnswer = () => jsonResponse(200, schemaB)
    schemaCalls = 0
    tokenCalls = 0
    sends = []
  })

  afterEach(() => {
    restoreDecrypt()
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('V-R1 reloads the schema and resends once under the new layout', async () => {
    refuseThenAccept()

    await expect(useApi('/api/Child', { method: 'POST', body })).resolves.toEqual({ saved: true })

    expect(sends).toHaveLength(2)
    expect(sentHashes()).toEqual(['A', 'B'])
    expect(sentBody(0)).toEqual(['x', 'y'])
    expect(sentBody(1)).toEqual(['y', 'x'])
    expect(sentBody(1)).toEqual(decode(encodeWire('Jube.Child', body)))
  })

  it('V-R2 does not resend a 412 that names no schema', async () => {
    serve(() => new Response(null, { status: 412 }))

    const error = await failureOf(useApi('/api/Child', { method: 'POST', body }))

    expect([error.status, error.kind]).toEqual([412, 'conflict'])
    expect(sends).toHaveLength(1)
  })

  it('V-R3 does not resend a JSON body', async () => {
    serve(() => refusal('B'))

    const error = await failureOf(useApi('/api/Other', { method: 'POST', body }))

    expect(error.status).toBe(412)
    expect(sends).toHaveLength(1)
  })

  it('V-R4 does not resend a read', async () => {
    serve(() => refusal('B'))

    const error = await failureOf(useApi('/api/Child'))

    expect(error.status).toBe(412)
    expect(sends).toHaveLength(1)
  })

  it('V-R5 gives up after one resend when refused again', async () => {
    serve(() => refusal('B'))

    const error = await failureOf(useApi('/api/Child', { method: 'POST', body }))

    expect([error.status, error.kind]).toEqual([412, 'conflict'])
    expect(sends).toHaveLength(2)
  })

  it('V-R6 does not fetch the schema when refused with the hash already held', async () => {
    serve(() => refusal('A'))

    const error = await failureOf(useApi('/api/Child', { method: 'POST', body }))

    expect(error.status).toBe(412)
    expect(sends.length).toBeLessThanOrEqual(2)
    expect(schemaCalls).toBe(0)
  })

  it('V-R7 fails after one extra schema fetch when the fetch lands on an old node', async () => {
    schemaAnswer = () => jsonResponse(200, schemaA)
    serve(() => refusal('B'))

    await failureOf(useApi('/api/Child', { method: 'POST', body }))

    expect(sends.length).toBeLessThanOrEqual(2)
    expect(sentHashes().every((hash) => hash === 'A')).toBe(true)
    expect(schemaCalls).toBe(1)
  })

  it.each(['PUT', 'PATCH', 'DELETE'] as const)(
    'V-R8 reloads and resends a packed %s',
    async (method) => {
      refuseThenAccept()

      await useApi('/api/Child', { method, body })

      expect(sentHashes()).toEqual(['A', 'B'])
      expect(sentBody(1)).toEqual(['y', 'x'])
      expect(sends.map((send) => send.init.method)).toEqual([method, method])
    },
  )

  it('V-R9 reports an expired session met while reloading the schema', async () => {
    schemaAnswer = () => jsonResponse(401, {})
    serve(() => refusal('B'))

    const error = await failureOf(useApi('/api/Child', { method: 'POST', body }))

    expect(error.status).toBe(401)
    expect(onUnauthorized).toHaveBeenCalledTimes(1)
  })

  it('V-R10 does not resend once the caller has aborted', async () => {
    const controller = new AbortController()

    schemaAnswer = () => {
      controller.abort()

      return jsonResponse(200, schemaB)
    }
    serve(() => refusal('B'))

    await expect(
      useApi('/api/Child', { method: 'POST', body, signal: controller.signal }),
    ).rejects.toMatchObject({ name: 'AbortError' })

    expect(sends).toHaveLength(1)
  })

  it('V-R11 keeps the antiforgery token across the resend', async () => {
    refuseThenAccept()

    await useApi('/api/Child', { method: 'POST', body })

    expect(tokenCalls).toBe(1)
    expect(sends.map((send) => headersOf(send.init)['X-XSRF-TOKEN'])).toEqual(['tok', 'tok'])
  })

  it('V-R12 seals the resend afresh when encryption is on', async () => {
    restoreDecrypt = decryptIntoThisRealm()

    const { privateKey, publicKey } = await serverKeys()
    const sealing: WireSchema = { ...schemaA, encryption: true, encryptionPublicKey: publicKey }

    setWireSchema(sealing)
    schemaAnswer = () =>
      jsonResponse(200, { ...schemaB, encryption: true, encryptionPublicKey: publicKey })
    serve(async (_url, init) => {
      if (sends.length === 1) return refusal('B')

      const opened = await openRequest(privateKey, 'POST', '/api/Child', init)

      expect(decode(opened.plain!)).toEqual(['y', 'x'])

      const reply = await sealReply(
        opened.key,
        opened.time,
        new Uint8Array(bytes(['p', 'q'])),
        'application/x-msgpack',
      )

      return sealedResponse(reply, 'application/x-msgpack', 200, {
        'X-Wire-Shape': 'Jube.Child',
        [wireSchemaHeader]: 'B',
      })
    })

    await expect(useApi('/api/Child', { method: 'POST', body })).resolves.toEqual({
      title: 'p',
      label: 'q',
    })

    const [first, second] = sends.map((send) => headersOf(send.init))

    expect(first![wireKeyHeader]).not.toBe(second![wireKeyHeader])
    expect(first!['Content-Type']).toBe(encryptedType)
    expect(second![wireTimeHeader]).toBeDefined()
    expect(new Uint8Array(sends[0]!.init.body as ArrayBuffer)).not.toEqual(
      new Uint8Array(sends[1]!.init.body as ArrayBuffer),
    )
  })

  it('V-R13 reports the validation errors of the resend', async () => {
    refuseThenAccept(() =>
      jsonResponse(400, { errors: [{ propertyName: 'Label', errorMessage: 'Required' }] }),
    )

    const error = await failureOf(useApi('/api/Child', { method: 'POST', body }))

    expect(error.status).toBe(400)
    expect(error.fieldErrors).toEqual({ Label: ['Required'] })
  })

  it('V-R14 shares one schema fetch between two refused writes', async () => {
    serve((_url, init) =>
      headersOf(init)[wireSchemaHeader] === 'A' ? refusal('B') : jsonResponse(200, { saved: true }),
    )

    const results = await Promise.all([
      useApi('/api/Child', { method: 'POST', body }),
      useApi('/api/Child', { method: 'PUT', body }),
    ])

    expect(results).toEqual([{ saved: true }, { saved: true }])
    expect(sends).toHaveLength(4)
    expect(schemaCalls).toBe(1)
  })

  it('V-R15 sends the next write under the new schema without fetching again', async () => {
    refuseThenAccept()

    await useApi('/api/Child', { method: 'POST', body })
    await useApi('/api/Child', { method: 'POST', body })

    expect(sentHashes()).toEqual(['A', 'B', 'B'])
    expect(schemaCalls).toBe(1)
  })

  it('V-R16 gives useApiResult the status and body of the resend', async () => {
    refuseThenAccept(() => jsonResponse(201, { id: 9 }))

    await expect(useApiResult('/api/Child', { method: 'POST', body })).resolves.toEqual({
      status: 201,
      body: { id: 9 },
    })
  })

  it('V-R17 resends to the same address including the query string', async () => {
    refuseThenAccept()

    await useApi('/api/Child', { method: 'POST', body, query: { version: 3 } })

    expect(sends.map((send) => send.url)).toEqual(['/api/Child?version=3', '/api/Child?version=3'])
  })
})
