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

import type { Credentials, Received, SentRequest } from '../testRequest/model'

export async function directInvoke(
  request: SentRequest,
  path: string,
  credentials: Credentials,
): Promise<Received> {
  const headers: Record<string, string> = {}

  for (const [name, value] of request.headers) {
    if (name !== 'Authorization' && name !== 'X-API-KEY') headers[name] = value
  }

  if (credentials.mode === 'key' && credentials.apiKey !== '')
    headers['X-API-KEY'] = credentials.apiKey

  const started = performance.now()

  try {
    const response = await fetch(path, {
      method: request.method,
      headers,
      body: request.body ?? undefined,
      credentials: credentials.mode === 'session' ? 'same-origin' : 'omit',
      redirect: 'manual',
      cache: 'no-store',
    })
    const buffer = await response.arrayBuffer()

    return {
      statusCode: response.status,
      reason: response.statusText,
      failure: null,
      milliseconds: Math.round(performance.now() - started),
      bytes: buffer.byteLength,
      truncated: false,
      headers: [...response.headers.entries()],
      body: new TextDecoder().decode(buffer),
    }
  } catch {
    return {
      statusCode: 0,
      reason: '',
      failure: 'unreachable',
      milliseconds: Math.round(performance.now() - started),
      bytes: 0,
      truncated: false,
      headers: [],
      body: '',
    }
  }
}
