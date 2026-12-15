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
import { shouldRetryRead } from '../queryClient'
import { ApiError, resetAntiforgeryToken, setApiHandlers, useApi, useApiStream } from '../useApi'
import { resetWire, setWireSchema } from '../wire'

function held(body: unknown = { code: 'PlatformHold', message: 'held' }): Response {
  return new Response(JSON.stringify(body), {
    status: 503,
    headers: { 'X-Platform-Hold': 'true', 'Retry-After': '5', 'Cache-Control': 'no-store' },
  })
}

describe('the platform hold kind of API error', () => {
  const fetchMock = vi.fn<typeof fetch>()
  const onPlatformHold = vi.fn<() => void>()
  const onUnauthorized = vi.fn<() => void>()

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock)
    resetAntiforgeryToken()
    resetWire()
    setWireSchema({ hash: 'h', types: {}, routes: [] })
    setApiHandlers({ onPlatformHold, onUnauthorized })
  })

  afterEach(() => {
    fetchMock.mockReset()
    onPlatformHold.mockReset()
    onUnauthorized.mockReset()
    vi.unstubAllGlobals()
  })

  it('is a 503 that carries the hold header, and keeps its body', async () => {
    fetchMock.mockResolvedValueOnce(held())

    const error = await useApi('/api/Thing').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).kind).toBe('platformHold')
    expect((error as ApiError).status).toBe(503)
    expect((error as ApiError).body).toEqual({ code: 'PlatformHold', message: 'held' })
  })

  it('stays a server error when the 503 has no hold header', async () => {
    fetchMock.mockResolvedValueOnce(new Response(null, { status: 503 }))

    const error = await useApi('/api/Thing').catch((e: unknown) => e)

    expect((error as ApiError).kind).toBe('server')
    expect(onPlatformHold).not.toHaveBeenCalled()
  })

  it('ignores the hold header on any status but 503', () => {
    expect(new ApiError(500, undefined, true).kind).toBe('server')
    expect(new ApiError(401, undefined, true).kind).toBe('unauthorized')
  })

  it('calls the hold handler and not the unauthorized handler', async () => {
    fetchMock.mockResolvedValueOnce(held())

    await useApi('/api/Thing').catch(() => undefined)

    expect(onPlatformHold).toHaveBeenCalledTimes(1)
    expect(onUnauthorized).not.toHaveBeenCalled()
  })

  it('is raised when the body is empty as well, so the header alone decides', async () => {
    fetchMock.mockResolvedValueOnce(
      new Response(null, { status: 503, headers: { 'X-Platform-Hold': 'true' } }),
    )

    const error = await useApi('/api/Thing').catch((e: unknown) => e)

    expect((error as ApiError).kind).toBe('platformHold')
  })

  it('is raised from a stream request', async () => {
    fetchMock.mockResolvedValueOnce(held())

    const error = await useApiStream('/api/Thing', { anonymous: true }).catch((e: unknown) => e)

    expect((error as ApiError).kind).toBe('platformHold')
    expect(onPlatformHold).toHaveBeenCalledTimes(1)
  })

  it('is raised when the wire schema itself is answered with the hold', async () => {
    resetWire()
    fetchMock.mockResolvedValueOnce(held())

    const error = await useApi('/api/Thing').catch((e: unknown) => e)

    expect((error as ApiError).kind).toBe('platformHold')
    expect(onPlatformHold).toHaveBeenCalledTimes(1)
  })

  it('is never retried by the query client, while an ordinary server error is', () => {
    expect(shouldRetryRead(0, new ApiError(503, undefined, true))).toBe(false)
    expect(shouldRetryRead(0, new ApiError(503, undefined))).toBe(true)
  })
})
