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
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest'
import { resetAntiforgeryToken, setApiHandlers, useApi } from '../useApi'
import { messagePackType, resetWire, setWireSchema, type WireSchema } from '../wire'
import { encryptedType, wireKeyHeader } from '../wireCrypto'
import {
  decryptIntoThisRealm,
  openRequest,
  sealedResponse,
  sealReply,
  serverKeys,
  unwrap,
} from '../../test-support/wireCryptoKit'
import {
  bytes,
  compressedSchema,
  compressedShape,
  headersOf,
  hexBytes,
  jsonResponse,
  packedResponse,
  refusal,
  schemaA,
  schemaB,
  serverCompressed,
} from '../../test-support/wireTestKit'

type Handler = (url: string, init: RequestInit) => Response | Promise<Response>

type Keys = Awaited<ReturnType<typeof serverKeys>>

const fetchMock = vi.fn<typeof fetch>()

let first: Keys
let second: Keys
let restoreDecrypt: () => void = () => undefined
let schemaAnswer: () => Response
let sends: { url: string; init: RequestInit }[] = []

function sealing(schema: WireSchema, keys: Keys): WireSchema {
  return { ...schema, encryption: true, encryptionPublicKey: keys.publicKey }
}

function serve(handler: Handler): void {
  fetchMock.mockImplementation(async (input, init) => {
    const url = String(input)

    if (url === '/api/WireSchema') return schemaAnswer()

    if (url === '/api/AntiforgeryToken') return jsonResponse(200, { token: 'tok' })

    sends.push({ url, init: init! })

    return handler(url, init!)
  })
}

function sentKey(index: number): string | undefined {
  return headersOf(sends[index]!.init)[wireKeyHeader]
}

async function sealedJson(
  keys: Keys,
  init: RequestInit,
  url: string,
  value: unknown,
): Promise<Response> {
  const opened = await openRequest(keys.privateKey, init.method!, url, init)
  const reply = await sealReply(
    opened.key,
    opened.time,
    new TextEncoder().encode(JSON.stringify(value)),
    'application/json',
  )

  return sealedResponse(reply, 'application/json')
}

describe('encryption changing under a running client', () => {
  beforeAll(async () => {
    first = await serverKeys()
    second = await serverKeys()
  })

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock)
    restoreDecrypt = decryptIntoThisRealm()
    resetAntiforgeryToken()
    resetWire()
    setApiHandlers({})
    schemaAnswer = () => jsonResponse(200, schemaB)
    sends = []
  })

  afterEach(() => {
    restoreDecrypt()
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('V-E1 sends no key while encryption is off', async () => {
    setWireSchema({ ...schemaA, encryption: false, encryptionPublicKey: first.publicKey })
    serve(() => jsonResponse(200, {}))

    await useApi('/api/Child')
    await useApi('/api/Child', { method: 'POST', body: { label: 'x' } })

    expect([sentKey(0), sentKey(1)]).toEqual([undefined, undefined])
  })

  it('V-E2 seals the next call once a response names a schema that encrypts', async () => {
    setWireSchema(schemaA)
    schemaAnswer = () => jsonResponse(200, sealing(schemaB, first))
    serve((url, init) =>
      sends.length === 1
        ? packedResponse('Jube.Child', ['p', 'q'], 'B')
        : sealedJson(first, init, url, { ok: true }),
    )

    await useApi('/api/Child')
    await expect(useApi('/api/Child')).resolves.toEqual({ ok: true })

    expect(sentKey(0)).toBeUndefined()
    await expect(unwrap(first.privateKey, sentKey(1)!)).resolves.toBeDefined()
  })

  it('V-E3 reads a plain answer once encryption is off and stops sealing', async () => {
    setWireSchema(sealing(schemaA, first))
    serve(() => packedResponse('Jube.Child', ['p', 'q'], 'B'))

    await expect(useApi('/api/Child')).resolves.toEqual({ title: 'p', label: 'q' })
    await useApi('/api/Child')

    expect(sentKey(0)).toBeDefined()
    expect(sentKey(1)).toBeUndefined()
  })

  it('V-E4 repeats a sealed write unsealed when the server no longer opens envelopes', async () => {
    setWireSchema(sealing(schemaA, first))
    serve((_url, init) =>
      headersOf(init)[wireKeyHeader] === undefined
        ? jsonResponse(200, { saved: true })
        : new Response(null, { status: 415 }),
    )

    await expect(useApi('/api/Child', { method: 'POST', body: { label: 'x' } })).resolves.toEqual({
      saved: true,
    })
    expect(sends).toHaveLength(2)
    expect(sentKey(1)).toBeUndefined()
  })

  it('V-E5 wraps with the new public key after a rotation', async () => {
    setWireSchema(sealing(schemaA, first))
    schemaAnswer = () => jsonResponse(200, sealing(schemaB, second))
    serve(async (url, init) => {
      if (sends.length > 1) return sealedJson(second, init, url, { ok: true })

      const opened = await openRequest(first.privateKey, 'GET', url, init)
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

    await useApi('/api/Child')
    await useApi('/api/Child')

    await expect(unwrap(second.privateKey, sentKey(1)!)).resolves.toBeDefined()
    await expect(unwrap(first.privateKey, sentKey(1)!)).rejects.toThrow()
  })

  it('V-E6 decodes nothing from a sealed answer that was altered', async () => {
    setWireSchema(sealing(schemaA, first))
    serve(async (url, init) => {
      const opened = await openRequest(first.privateKey, 'GET', url, init)
      const reply = new Uint8Array(
        await sealReply(
          opened.key,
          opened.time,
          new TextEncoder().encode('{"ok":true}'),
          'application/json',
        ),
      )

      reply[20] = reply[20]! ^ 1

      return sealedResponse(reply.slice().buffer, 'application/json')
    })

    await expect(useApi('/api/Child')).rejects.toThrow()
  })

  it('V-E7 reads a plain 412 to a sealed write and resends sealed', async () => {
    setWireSchema(sealing(schemaA, first))
    schemaAnswer = () => jsonResponse(200, sealing(schemaB, first))
    serve(async (url, init) => {
      if (sends.length === 1) return refusal('B')

      const opened = await openRequest(first.privateKey, 'POST', url, init)

      expect(decode(opened.plain!)).toEqual([null, 'x'])

      return sealedJson(first, init, url, { saved: true })
    })

    await expect(
      useApi('/api/Child', { method: 'POST', body: { label: 'x', title: null } }),
    ).resolves.toEqual({ saved: true })
    expect(headersOf(sends[1]!.init)['Content-Type']).toBe(encryptedType)
  })

  it('V-E8 sends nothing when there is no secure context for WebCrypto', async () => {
    setWireSchema({ ...schemaA, encryption: true, encryptionPublicKey: 'bm90LWltcG9ydGVk' })
    vi.stubGlobal('crypto', { getRandomValues: crypto.getRandomValues.bind(crypto) })
    serve(() => jsonResponse(200, {}))

    await expect(useApi('/api/Child')).rejects.toThrow('secure context')
    expect(sends).toEqual([])
  })

  it('V-E9 leaves conditional headers and the cache mode of a sealed read alone', async () => {
    setWireSchema(sealing(schemaA, first))
    serve((url, init) => sealedJson(first, init, url, {}))

    await useApi('/api/Child')

    expect(Object.keys(headersOf(sends[0]!.init)).map((name) => name.toLowerCase())).not.toContain(
      'if-none-match',
    )
    expect(sends[0]!.init).not.toHaveProperty('cache')
  })

  it('V-E10 opens, inflates and decodes a compressed body inside the envelope', async () => {
    setWireSchema(sealing(compressedSchema, first))
    serve(async (url, init) => {
      const opened = await openRequest(first.privateKey, 'GET', url, init)
      const reply = await sealReply(
        opened.key,
        opened.time,
        new Uint8Array(hexBytes(serverCompressed)),
        messagePackType,
      )

      return sealedResponse(reply, messagePackType, 200, {
        'X-Wire-Shape': compressedShape,
        'X-Wire-Schema': compressedSchema.hash,
        'X-Wire-Compression': 'lz4',
      })
    })

    const rows = await useApi<unknown[]>('/api/Routes')

    expect(rows).toHaveLength(40)
    expect(sends.map((send) => send.url)).toEqual(['/api/Routes'])
  })
})
