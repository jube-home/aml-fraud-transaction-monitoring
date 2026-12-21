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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError, resetAntiforgeryToken, setApiHandlers, useApi } from '../useApi'
import {
  columnarJsonType,
  messagePackType,
  resetWire,
  setWireSchema,
  type WireSchema,
} from '../wire'
import {
  decryptIntoThisRealm,
  openRequest,
  sealedResponse,
  sealReply,
  serverKeys,
} from '../../test-support/wireCryptoKit'
import {
  bytes,
  deferred,
  jsonResponse,
  packedResponse,
  schemaA,
  schemaB,
} from '../../test-support/wireTestKit'

type Handler = (url: string, init: RequestInit) => Response | Promise<Response>

const fetchMock = vi.fn<typeof fetch>()
const onUnauthorized = vi.fn()
const onPlatformHold = vi.fn()

let schemaAnswer: () => Response | Promise<Response>
let schemaCalls = 0
let restoreDecrypt: () => void = () => undefined
let sends: string[] = []

function serve(handler: Handler): void {
  fetchMock.mockImplementation(async (input, init) => {
    const url = String(input)

    if (url === '/api/WireSchema') {
      schemaCalls += 1

      return schemaAnswer()
    }

    if (url === '/api/AntiforgeryToken') return jsonResponse(200, { token: 'tok' })

    sends.push(`${init?.method ?? 'GET'} ${url}`)

    return handler(url, init!)
  })
}

function columnar(hash: string): Response {
  return new Response(JSON.stringify({ count: 1, keys: ['label'], columns: [['x']] }), {
    status: 200,
    headers: {
      'Content-Type': columnarJsonType,
      'X-Wire-Shape': 'any{}#',
      'X-Wire-Schema': hash,
    },
  })
}

describe('reading a response against the wire schema', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock)
    resetAntiforgeryToken()
    resetWire()
    setWireSchema(schemaA)
    onUnauthorized.mockReset()
    onPlatformHold.mockReset()
    setApiHandlers({ onUnauthorized, onPlatformHold })
    schemaAnswer = () => jsonResponse(200, schemaB)
    schemaCalls = 0
    sends = []
  })

  afterEach(() => {
    restoreDecrypt()
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('V-G1 reloads the schema and decodes with the layout the response names', async () => {
    serve(() => packedResponse('Jube.Child', ['p', 'q'], 'B'))

    await expect(useApi('/api/Child')).resolves.toEqual({ title: 'p', label: 'q' })
  })

  it.each(['X-Wire-Shape', 'X-Wire-Schema'])(
    'V-G2 refuses a MessagePack response without %s',
    async (missing) => {
      serve(() => {
        const response = packedResponse('Jube.Child', ['p'], 'A')

        response.headers.delete(missing)

        return response
      })

      await expect(useApi('/api/Child')).rejects.toThrow('named no wire shape')
    },
  )

  it('V-G3 reports a schema it cannot load as an ApiError', async () => {
    schemaAnswer = () => jsonResponse(200, schemaA)
    serve(() => packedResponse('Jube.Child', ['p'], 'B'))

    await expect(useApi('/api/Child')).rejects.toBeInstanceOf(ApiError)
  })

  it('V-G4 keeps an unreadable answer to a write distinguishable from a failed write', async () => {
    schemaAnswer = () => jsonResponse(200, schemaA)
    serve(() => packedResponse('Jube.Child', ['p'], 'B'))

    await expect(
      useApi('/api/Child', { method: 'POST', body: { label: 'x' } }),
    ).rejects.toBeInstanceOf(ApiError)
    expect(sends).toEqual(['POST /api/Child'])
  })

  it('V-G5 reports an expired session met while loading the named schema', async () => {
    schemaAnswer = () => jsonResponse(401, {})
    serve(() => packedResponse('Jube.Child', ['p'], 'B'))

    const error = await useApi('/api/Child').catch((caught: unknown) => caught)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(401)
    expect(onUnauthorized).toHaveBeenCalledTimes(1)
  })

  it('V-G6 reports a platform hold met while loading the named schema', async () => {
    schemaAnswer = () => jsonResponse(503, {}, { 'X-Platform-Hold': 'true' })
    serve(() => packedResponse('Jube.Child', ['p'], 'B'))

    const error = await useApi('/api/Child').catch((caught: unknown) => caught)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).kind).toBe('platformHold')
    expect(onPlatformHold).toHaveBeenCalledTimes(1)
  })

  it('V-G7 refuses a columnar JSON answer whose schema it cannot load', async () => {
    schemaAnswer = () => jsonResponse(200, schemaA)
    serve(() => columnar('B'))

    await expect(useApi('/api/Rows')).rejects.toThrow()
  })

  it('V-G8 rebuilds columnar rows once the named schema is loaded', async () => {
    serve(() => columnar('B'))

    await expect(useApi('/api/Rows')).resolves.toEqual([{ label: 'x' }])
    expect(schemaCalls).toBe(1)
  })

  it.each([false, true])(
    'V-G9 never decodes one answer with the layout of another (old answer late: %s)',
    async (late) => {
      const held = deferred<void>()

      serve(async (url) => {
        if (url === '/api/New') return packedResponse('Jube.Child', ['titleB', 'labelB'], 'B')

        if (late) await held.promise

        return packedResponse('Jube.Child', ['labelA', 'titleA'], 'A')
      })

      const old = Promise.allSettled([useApi('/api/Old')])
      const fresh = await useApi('/api/New')

      held.resolve()

      const [result] = await old

      expect(fresh).toEqual({ title: 'titleB', label: 'labelB' })

      if (result.status === 'fulfilled')
        expect(result.value).toEqual({ label: 'labelA', title: 'titleA' })
    },
  )

  it('V-G10 reads plain JSON without regard to a stale hash header', async () => {
    serve(() => jsonResponse(200, { a: 1 }, { 'X-Wire-Schema': 'Z' }))

    await expect(useApi('/api/Child')).resolves.toEqual({ a: 1 })
    expect(schemaCalls).toBe(0)
  })

  it('V-G11 never decodes an error body with a layout it was not written for', async () => {
    schemaAnswer = () => jsonResponse(200, schemaA)
    serve(() => packedResponse('Jube.Child', ['p'], 'Z', { status: 500 }))

    await expect(useApi('/api/Child')).rejects.toThrow()
  })

  it('V-G12 reads a 204 as no content whatever its wire headers say', async () => {
    serve(
      () =>
        new Response(null, {
          status: 204,
          headers: { 'Content-Type': messagePackType, 'X-Wire-Schema': 'Z' },
        }),
    )

    await expect(useApi('/api/Child')).resolves.toBeUndefined()
    expect(schemaCalls).toBe(0)
  })

  it('V-G13 refuses a compression it does not know', async () => {
    serve(() =>
      packedResponse('Jube.Child', ['p'], 'A', { headers: { 'X-Wire-Compression': 'zstd' } }),
    )

    await expect(useApi('/api/Child')).rejects.toThrow('Unknown wire compression')
  })

  it('V-G14 opens a sealed answer, reloads the schema it names and decodes it', async () => {
    restoreDecrypt = decryptIntoThisRealm()

    const { privateKey, publicKey } = await serverKeys()
    const sealing = (schema: WireSchema): WireSchema => ({
      ...schema,
      encryption: true,
      encryptionPublicKey: publicKey,
    })

    setWireSchema(sealing(schemaA))
    schemaAnswer = () => jsonResponse(200, sealing(schemaB))
    serve(async (url, init) => {
      const opened = await openRequest(privateKey, 'GET', url, init)
      const reply = await sealReply(
        opened.key,
        opened.time,
        new Uint8Array(bytes(['p', 'q'])),
        messagePackType,
      )

      return sealedResponse(reply, messagePackType, 200, {
        'X-Wire-Shape': 'Jube.Child',
        'X-Wire-Schema': 'B',
      })
    })

    await expect(useApi('/api/Child')).resolves.toEqual({ title: 'p', label: 'q' })
    expect(schemaCalls).toBe(1)
  })
})
