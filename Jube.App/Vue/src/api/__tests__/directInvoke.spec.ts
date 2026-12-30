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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { directInvoke } from '../directInvoke'
import type { SentRequest } from '../../testRequest/model'

const path = '/api/Invoke/EntityAnalysisModel/guid'

const request: SentRequest = {
  method: 'POST',
  url: `http://host${path}`,
  headers: [
    ['Content-Type', 'application/json'],
    ['Authorization', 'Bearer <your session token>'],
    ['X-API-KEY', '<your API key>'],
  ],
  body: '{}',
}

function answering(response: Response) {
  const fetched = vi.fn(async (_path: string, _init: RequestInit) => response)
  vi.stubGlobal('fetch', fetched)

  return fetched
}

describe('directInvoke', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('sends the real key, never a placeholder, and omits cookies', async () => {
    const fetched = answering(new Response('{}'))

    await directInvoke(request, path, { mode: 'key', apiKey: 'secret' })

    const [url, init] = fetched.mock.calls[0]!
    expect(url).toBe(path)
    expect(init.headers).toEqual({ 'Content-Type': 'application/json', 'X-API-KEY': 'secret' })
    expect(init.credentials).toBe('omit')
    expect(init.redirect).toBe('manual')
    expect(init.body).toBe('{}')
  })

  it('leaves a session to the cookie and sends no credential header', async () => {
    const fetched = answering(new Response('{}'))

    await directInvoke({ ...request, body: null }, path, { mode: 'session', apiKey: 'unused' })

    const init = fetched.mock.calls[0]![1]
    expect(init.headers).toEqual({ 'Content-Type': 'application/json' })
    expect(init.credentials).toBe('same-origin')
    expect(init.body).toBeUndefined()
  })

  it('returns a refusal as an answer, with its size in bytes and its headers', async () => {
    answering(
      new Response('é€', {
        status: 403,
        statusText: 'Forbidden',
        headers: { 'Retry-After': '1' },
      }),
    )

    const received = await directInvoke(request, path, { mode: 'key', apiKey: '' })

    expect(received).toMatchObject({
      statusCode: 403,
      reason: 'Forbidden',
      failure: null,
      bytes: 5,
      truncated: false,
      body: 'é€',
    })
    expect(received.headers).toContainEqual(['retry-after', '1'])
  })

  it('says the address could not be reached without the error text', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => {
        throw new TypeError('connect to 10.0.0.1 refused')
      }),
    )

    const received = await directInvoke(request, path, { mode: 'key', apiKey: '' })

    expect(received).toMatchObject({ statusCode: 0, failure: 'unreachable', body: '', headers: [] })
  })
})
