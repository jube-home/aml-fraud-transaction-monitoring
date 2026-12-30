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

import { useApi } from '../api/useApi'
import { directInvoke } from '../api/directInvoke'
import type { Credentials, Failure, Header, InvokeExample, Received } from './model'

interface RelayResponse {
  url: string
  statusCode: number
  reasonPhrase: string
  failureId: number
  elapsedMilliseconds: number
  sizeBytes: number
  truncated: boolean
  headers: { name: string; value: string }[]
  body: string
}

const base = '/api/EntityAnalysisModelInvokeExample'

function relayHeaders(credentials: Credentials): Record<string, string> {
  if (credentials.mode === 'session') return { 'X-Relay-Authentication': 'Session' }

  return credentials.apiKey === '' ? {} : { 'X-Relay-Api-Key': credentials.apiKey }
}

function failureOf(failureId: number): Failure | null {
  if (failureId === 1) return 'timeout'

  return failureId === 2 ? 'unreachable' : null
}

function relayed(response: RelayResponse): Received {
  return {
    statusCode: response.statusCode,
    reason: response.reasonPhrase,
    failure: failureOf(response.failureId),
    milliseconds: response.elapsedMilliseconds,
    bytes: response.sizeBytes,
    truncated: response.truncated,
    headers: response.headers.map((header): Header => [header.name, header.value]),
    body: response.body,
  }
}

export const testRequestApi = {
  example: (modelId: number) => useApi<InvokeExample>(`${base}/${modelId}`),
  direct: directInvoke,
  relay: async (
    modelId: number,
    draft: { body: string; async: boolean; idempotencyKey: string },
    credentials: Credentials,
  ): Promise<Received> =>
    relayed(
      await useApi<RelayResponse>(`${base}/${modelId}/Relay`, {
        method: 'POST',
        headers: relayHeaders(credentials),
        body: {
          body: draft.body,
          async: draft.async,
          idempotencyKey: draft.idempotencyKey === '' ? null : draft.idempotencyKey,
        },
      }),
    ),
  relayCallback: async (
    modelId: number,
    entryGuid: string,
    credentials: Credentials,
  ): Promise<Received> =>
    relayed(
      await useApi<RelayResponse>(`${base}/${modelId}/Relay/Callback/${entryGuid}`, {
        headers: relayHeaders(credentials),
      }),
    ),
}
