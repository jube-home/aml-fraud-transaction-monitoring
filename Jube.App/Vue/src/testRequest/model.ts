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

export interface InvokeExample {
  entityAnalysisModelGuid: string
  name: string
  contentType: string
  path: string
  body: string
  couldNotPlace: string[] | null
  maximumRequestBytes: number
  enableProxy: boolean
  proxyStub: string | null
}

export type AuthenticationMode = 'key' | 'session'

export interface Credentials {
  mode: AuthenticationMode
  apiKey: string
}

export type Header = [name: string, value: string]

export interface SentRequest {
  method: 'GET' | 'POST'
  url: string
  headers: Header[]
  body: string | null
}

export type Failure = 'timeout' | 'unreachable'

export interface Received {
  statusCode: number
  reason: string
  failure: Failure | null
  milliseconds: number
  bytes: number
  truncated: boolean
  headers: Header[]
  body: string
}

export interface Exchange {
  request: SentRequest
  response: Received
}

export const callbackTimeoutSeconds = 10

const sessionPlaceholder = 'Bearer <your session token>'
const keyPlaceholder = '<your API key>'

export function invokePath(example: InvokeExample, async: boolean): string {
  return async ? `${example.path}/Async` : example.path
}

export function callbackPath(entryGuid: string): string {
  return `/api/Invoke/EntityAnalysisModel/Callback/${entryGuid}?timeout=${callbackTimeoutSeconds}`
}

export function baseAddress(example: InvokeExample, origin: string): string | null {
  return example.enableProxy ? example.proxyStub : origin
}

export function shownHeaders(
  credentials: Credentials,
  revealKey: boolean,
  contentType: string | null,
  idempotencyKey: string,
): Header[] {
  const headers: Header[] = []

  if (contentType !== null) headers.push(['Content-Type', contentType])

  if (credentials.mode === 'session') headers.push(['Authorization', sessionPlaceholder])
  else if (credentials.apiKey !== '')
    headers.push(['X-API-KEY', revealKey ? credentials.apiKey : keyPlaceholder])

  if (idempotencyKey !== '') headers.push(['Idempotency-Key', idempotencyKey])

  return headers
}

export type Unsendable = 'testRequest.unsendableApiKey' | 'testRequest.unsendableIdempotencyKey'

export function unsendableHeader(
  credentials: Credentials,
  idempotencyKey: string,
): Unsendable | null {
  if (credentials.mode === 'key' && !printableAscii(credentials.apiKey))
    return 'testRequest.unsendableApiKey'

  return printableAscii(idempotencyKey) ? null : 'testRequest.unsendableIdempotencyKey'
}

function printableAscii(value: string): boolean {
  return /^[\x20-\x7e]*$/.test(value)
}

export function rawHttp(request: SentRequest): string {
  const lines = [`${request.method} ${request.url} HTTP/1.1`, `Host: ${hostOf(request.url)}`]

  for (const [name, value] of request.headers) lines.push(`${name}: ${value}`)

  return request.body === null ? lines.join('\n') : `${lines.join('\n')}\n\n${request.body}`
}

function hostOf(url: string): string {
  try {
    return new URL(url).host
  } catch {
    return ''
  }
}

function quoted(value: string): string {
  return `'${value.replaceAll("'", `'\\''`)}'`
}

export function curlCommand(request: SentRequest): string {
  const lines = [`curl -i -X ${request.method} ${quoted(request.url)}`]

  for (const [name, value] of request.headers) lines.push(`-H ${quoted(`${name}: ${value}`)}`)

  if (request.body !== null) lines.push(`--data-binary ${quoted(request.body)}`)

  return lines.join(' \\\n  ')
}

export function responseHead(response: Received): string {
  const lines = response.headers.map(([name, value]) => `${name}: ${value}`)

  if (response.failure === null)
    lines.unshift(`HTTP/1.1 ${response.statusCode} ${response.reason}`.trim())

  return lines.join('\n')
}

export function byteCount(text: string): number {
  return new TextEncoder().encode(text).length
}

export function entryGuidOf(body: string): string | null {
  const found = /entityAnalysisModelInstanceEntryGuid(?:"\s*:\s*"|>)([0-9a-f-]{36})/i.exec(body)

  return found?.[1] ?? null
}

export function implicitlyTimedOut(body: string): boolean {
  return /ImplicitAsyncTimedOut(?:"\s*:\s*|>)true/i.test(body)
}

export function callbackEntry(exchange: Exchange, async: boolean): string | null {
  const { statusCode, body } = exchange.response

  if (statusCode < 200 || statusCode > 299) return null
  if (!async && !implicitlyTimedOut(body)) return null

  return entryGuidOf(body)
}

export function replayed(body: string): boolean {
  return /IdempotentReplayed(?:"\s*:\s*|>)true/i.test(body)
}

export function newIdempotencyKey(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(16))

  return [...bytes].map((byte) => byte.toString(16).padStart(2, '0')).join('')
}

export type StatusHint = '400' | '401' | '403' | '404' | '408' | '409' | '422' | '429' | '503'

const hinted: StatusHint[] = ['400', '401', '403', '404', '408', '409', '422', '429', '503']

export function statusHint(statusCode: number): StatusHint | null {
  return hinted.find((code) => code === String(statusCode)) ?? null
}

export function prettyBody(body: string): string {
  const text = body.trim()

  if (text.startsWith('<')) return prettyXml(text)

  try {
    return JSON.stringify(JSON.parse(text), null, 2)
  } catch {
    return body
  }
}

function prettyXml(text: string): string {
  const lines: string[] = []
  let depth = 0

  for (const part of text.replace(/>\s*</g, '>\n<').split('\n')) {
    const closing = part.startsWith('</')
    const opening = /^<[^!?/][^>]*>$/.test(part) && !part.endsWith('/>')

    if (closing) depth = Math.max(depth - 1, 0)

    lines.push('  '.repeat(depth) + part)

    if (opening) depth += 1
  }

  return lines.join('\n')
}
