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
import { filenameFromDisposition } from '../../../download/file'
import { fileApi } from '../fileApi'

function stubServer(disposition: string | null) {
  const requests: { url: string; method: string }[] = []

  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: string, init?: RequestInit) => {
      if (!input.includes('/api/CaseFile'))
        return new Response(JSON.stringify({ token: 'token' }), { status: 200 })

      requests.push({ url: input, method: init?.method ?? 'GET' })

      return new Response('bytes', {
        status: 200,
        headers: disposition ? { 'Content-Disposition': disposition } : {},
      })
    }),
  )

  return requests
}

afterEach(() => vi.unstubAllGlobals())

describe('fileApi.fetch', () => {
  it('reads a case file with one GET, the only method the route answers', async () => {
    const requests = stubServer(null)

    await fileApi.fetch(70)

    expect(requests).toHaveLength(1)
    expect(requests[0]!.method).toBe('GET')
    expect(requests[0]!.url.endsWith('/api/CaseFile?id=70')).toBe(true)
  })

  it('names the saved file from the disposition the server sends', async () => {
    stubServer("attachment; filename=x.pdf; filename*=UTF-8''statement%20June.pdf")

    const result = await fileApi.fetch(70)

    expect(filenameFromDisposition(result.disposition, 'listed.pdf')).toBe('statement June.pdf')
  })

  it('falls back to the listed name when the server sends no disposition', async () => {
    stubServer(null)

    const result = await fileApi.fetch(70)

    expect(filenameFromDisposition(result.disposition, 'listed.pdf')).toBe('listed.pdf')
  })
})
