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
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  ApiError,
  resetAntiforgeryToken,
  setApiHandlers,
  useApi,
  useApiDownload,
  useApiStream,
} from '../useApi'
import { messagePackType, resetWire, setWireSchema, type WireSchema } from '../wire'
import { wireKeyHeader } from '../wireCrypto'
import { headersOf, jsonResponse, packedResponse, schemaA } from '../../test-support/wireTestKit'

const encrypting: WireSchema = { ...schemaA, encryption: true, encryptionPublicKey: 'a2V5' }

const fetchMock = vi.fn<typeof fetch>()
const onUnauthorized = vi.fn()

function serve(handler: (url: string, init: RequestInit) => Response | Promise<Response>): void {
  fetchMock.mockImplementation(async (input, init) => {
    const url = String(input)

    if (url === '/api/WireSchema') return jsonResponse(200, schemaA)

    if (url === '/api/AntiforgeryToken') return jsonResponse(200, { token: 'tok' })

    if (init?.signal?.aborted) throw new DOMException('aborted', 'AbortError')

    return handler(url, init!)
  })
}

function requestsTo(path: string): RequestInit[] {
  return fetchMock.mock.calls.filter((call) => call[0] === path).map((call) => call[1]!)
}

describe('streams, downloads and uploads', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock)
    resetAntiforgeryToken()
    resetWire()
    onUnauthorized.mockReset()
    setApiHandlers({ onUnauthorized })
  })

  afterEach(() => {
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('V-S1 streams in clear even with encryption on', async () => {
    setWireSchema(encrypting)
    serve(() => new Response('data: 1\n\n'))

    await useApiStream('/api/Events', { body: { a: 1 } })

    const [init] = requestsTo('/api/Events')

    expect(headersOf(init)[wireKeyHeader]).toBeUndefined()
    expect(headersOf(init).Accept).toBe('text/event-stream')
    expect(init!.body).toBe('{"a":1}')
    expect(requestsTo('/api/WireSchema')).toEqual([])
  })

  it('V-S2 downloads with any media type and without loading the schema', async () => {
    serve(
      () =>
        new Response('a,b', { headers: { 'Content-Disposition': 'attachment; filename="a.csv"' } }),
    )

    const download = await useApiDownload('/api/Export')

    expect(await download.blob.text()).toBe('a,b')
    expect(download.disposition).toBe('attachment; filename="a.csv"')
    expect(headersOf(requestsTo('/api/Export')[0]).Accept).toBe('*/*')
    expect(requestsTo('/api/WireSchema')).toEqual([])
  })

  it('V-S3 uploads form data in clear', async () => {
    const form = new FormData()

    form.set('file', new Blob(['x']), 'x.csv')
    setWireSchema(encrypting)
    serve(() => jsonResponse(200, {}))

    await useApi('/api/Child', { method: 'POST', formData: form })

    const [init] = requestsTo('/api/Child')
    const headers = headersOf(init)

    expect(init!.body).toBe(form)
    expect(headers['Content-Type']).toBeUndefined()
    expect(headers[wireKeyHeader]).toBeUndefined()
    expect(headers['X-Wire-Schema']).toBeUndefined()
  })

  it('V-S4 asks plain JSON of an anonymous call without key or schema', async () => {
    serve(() => jsonResponse(200, {}))

    await useApi('/api/Open', { anonymous: true })

    const headers = headersOf(requestsTo('/api/Open')[0])

    expect(headers.Accept).toBe('application/json')
    expect(headers[wireKeyHeader]).toBeUndefined()
    expect(requestsTo('/api/WireSchema')).toEqual([])
  })

  it('V-S5 parses the problem body of a failed stream', async () => {
    serve(() => jsonResponse(500, { title: 'Broken' }))

    await expect(useApiStream('/api/Events')).rejects.toMatchObject({
      name: 'ApiError',
      status: 500,
      body: { title: 'Broken' },
    })
  })

  it('V-S6 reports a 401 and forgets the antiforgery token', async () => {
    serve(() => jsonResponse(401, {}))

    await expect(useApiStream('/api/Events')).rejects.toBeInstanceOf(ApiError)
    await expect(useApiStream('/api/Events')).rejects.toBeInstanceOf(ApiError)

    expect(onUnauthorized).toHaveBeenCalledTimes(2)
    expect(requestsTo('/api/AntiforgeryToken')).toHaveLength(2)
  })

  it('V-S7 decodes the MessagePack error of a download', async () => {
    setWireSchema(schemaA)
    serve(() => packedResponse('Jube.Child', ['l', 't'], 'A', { status: 400 }))

    await expect(useApiDownload('/api/Export')).rejects.toMatchObject({
      status: 400,
      body: { label: 'l', title: 't' },
    })
    expect(requestsTo('/api/WireSchema')).toEqual([])
  })

  it('V-S8 loads the schema once to decode a MessagePack error on a cold module', async () => {
    serve(
      () =>
        new Response(encode(['l', 't']) as BodyInit, {
          status: 400,
          headers: {
            'Content-Type': messagePackType,
            'X-Wire-Shape': 'Jube.Child',
            'X-Wire-Schema': 'A',
          },
        }),
    )

    await expect(useApiStream('/api/Events')).rejects.toMatchObject({
      body: { label: 'l', title: 't' },
    })
    expect(requestsTo('/api/WireSchema')).toHaveLength(1)
  })

  it('V-S9 sends bytes in a JSON body as base64', async () => {
    setWireSchema(schemaA)
    serve(() => jsonResponse(200, {}))

    await useApi('/api/Other', { method: 'POST', body: { data: new Uint8Array([1, 2, 3]) } })

    expect(requestsTo('/api/Other')[0]!.body).toBe('{"data":"AQID"}')
  })

  it('V-S10 passes an abort of a stream through', async () => {
    const controller = new AbortController()

    controller.abort()
    serve(() => new Response(''))

    await expect(useApiStream('/api/Events', { signal: controller.signal })).rejects.toMatchObject({
      name: 'AbortError',
    })
  })
})
