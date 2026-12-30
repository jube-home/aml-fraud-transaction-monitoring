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

import { describe, expect, it } from 'vitest'
import {
  baseAddress,
  byteCount,
  callbackEntry,
  callbackPath,
  curlCommand,
  entryGuidOf,
  implicitlyTimedOut,
  invokePath,
  prettyBody,
  rawHttp,
  responseHead,
  shownHeaders,
  statusHint,
  type Exchange,
  type InvokeExample,
  type SentRequest,
  newIdempotencyKey,
  replayed,
} from '../model'

const guid = 'c830a238-301c-4666-8615-ae03d945f96c'

const example: InvokeExample = {
  entityAnalysisModelGuid: guid,
  name: 'Payments',
  contentType: 'application/json',
  path: `/api/Invoke/EntityAnalysisModel/${guid}`,
  body: '{}',
  couldNotPlace: [],
  maximumRequestBytes: 4000,
  enableProxy: false,
  proxyStub: null,
}

const request: SentRequest = {
  method: 'POST',
  url: `http://host:5001/api/Invoke/EntityAnalysisModel/${guid}`,
  headers: [['Content-Type', 'application/json']],
  body: `{"name":"O'Brien"}`,
}

function exchange(statusCode: number, body: string): Exchange {
  return {
    request,
    response: {
      statusCode,
      reason: '',
      failure: null,
      milliseconds: 1,
      bytes: body.length,
      truncated: false,
      headers: [],
      body,
    },
  }
}

describe('test request addresses', () => {
  it('adds Async to the path only when asked', () => {
    expect(invokePath(example, false)).toBe(example.path)
    expect(invokePath(example, true)).toBe(`${example.path}/Async`)
  })

  it('uses this site when direct and the stub, or nothing, when relayed', () => {
    expect(baseAddress(example, 'https://ui')).toBe('https://ui')
    expect(
      baseAddress({ ...example, enableProxy: true, proxyStub: 'http://api' }, 'https://ui'),
    ).toBe('http://api')
    expect(baseAddress({ ...example, enableProxy: true }, 'https://ui')).toBeNull()
  })

  it('always asks the callback to wait ten seconds', () => {
    expect(callbackPath(guid)).toBe(`/api/Invoke/EntityAnalysisModel/Callback/${guid}?timeout=10`)
  })
})

describe('the headers shown', () => {
  it('hides the API key unless it is revealed', () => {
    const credentials = { mode: 'key' as const, apiKey: 'secret' }

    expect(shownHeaders(credentials, false, 'application/xml', 'abc')).toEqual([
      ['Content-Type', 'application/xml'],
      ['X-API-KEY', '<your API key>'],
      ['Idempotency-Key', 'abc'],
    ])
    expect(shownHeaders(credentials, true, null, '')).toEqual([['X-API-KEY', 'secret']])
  })

  it('sends no credential header for an empty key', () => {
    expect(shownHeaders({ mode: 'key', apiKey: '' }, false, null, '')).toEqual([])
  })

  it('shows a session as a bearer token it does not hold', () => {
    expect(shownHeaders({ mode: 'session', apiKey: '' }, true, null, '')).toEqual([
      ['Authorization', 'Bearer <your session token>'],
    ])
  })
})

describe('the request views', () => {
  it('writes raw HTTP with a blank line before the body', () => {
    expect(rawHttp(request)).toBe(
      `POST ${request.url} HTTP/1.1\nHost: host:5001\nContent-Type: application/json\n\n${request.body}`,
    )
    expect(rawHttp({ ...request, method: 'GET', body: null }).endsWith('application/json')).toBe(
      true,
    )
  })

  it('quotes a curl command so an apostrophe survives the shell', () => {
    expect(curlCommand(request)).toContain(`--data-binary '{"name":"O'\\''Brien"}'`)
    expect(curlCommand(request)).toContain(`-H 'Content-Type: application/json'`)
    expect(curlCommand({ ...request, body: null })).not.toContain('--data-binary')
  })

  it('counts bytes rather than characters', () => {
    expect(byteCount('é€')).toBe(5)
  })
})

describe('the second step', () => {
  const token = `{"entityAnalysisModelInstanceEntryGuid":"${guid}"}`
  const late = `{"EntityAnalysisModelInstanceEntryGuid":"${guid}","ImplicitAsyncTimedOut":true}`
  const lateXml = `<Response><EntityAnalysisModelInstanceEntryGuid>${guid}</EntityAnalysisModelInstanceEntryGuid><ImplicitAsyncTimedOut>true</ImplicitAsyncTimedOut></Response>`

  it('reads the entry GUID from JSON and XML', () => {
    expect(entryGuidOf(token)).toBe(guid)
    expect(entryGuidOf(lateXml)).toBe(guid)
    expect(entryGuidOf('{}')).toBeNull()
  })

  it('recognises an implicit asynchronous time out', () => {
    expect(implicitlyTimedOut(late)).toBe(true)
    expect(implicitlyTimedOut(lateXml)).toBe(true)
    expect(implicitlyTimedOut('{"ImplicitAsyncTimedOut": false}')).toBe(false)
  })

  it('is offered for Async and for a time out, not for an ordinary or refused response', () => {
    expect(callbackEntry(exchange(200, token), true)).toBe(guid)
    expect(callbackEntry(exchange(200, late), false)).toBe(guid)
    expect(callbackEntry(exchange(200, token), false)).toBeNull()
    expect(callbackEntry(exchange(400, token), true)).toBeNull()
  })
})

describe('reading a response', () => {
  it('has a hint only for the statuses a trainee meets', () => {
    expect(statusHint(403)).toBe('403')
    expect(statusHint(409)).toBe('409')
    expect(statusHint(422)).toBe('422')
    expect(statusHint(200)).toBeNull()
    expect(statusHint(500)).toBeNull()
  })

  it('recognises an answer that was given again, in JSON and XML', () => {
    expect(replayed('{"IdempotentReplayed":true}')).toBe(true)
    expect(replayed('<IdempotentReplayed>true</IdempotentReplayed>')).toBe(true)
    expect(replayed('{"IdempotentReplayed":false}')).toBe(false)
  })

  it('makes a new key each time', () => {
    expect(newIdempotencyKey()).not.toBe(newIdempotencyKey())
  })

  it('formats JSON and XML and leaves anything else alone', () => {
    expect(prettyBody('{"a":1}')).toBe('{\n  "a": 1\n}')
    expect(prettyBody('<a><b>1</b><c/></a>')).toBe('<a>\n  <b>1</b>\n  <c/>\n</a>')
    expect(prettyBody('plain text')).toBe('plain text')
  })

  it('heads the response headers with the status line, and with nothing when no response came', () => {
    const answered = exchange(200, '').response

    expect(
      responseHead({ ...answered, reason: 'OK', headers: [['content-type', 'application/json']] }),
    ).toBe('HTTP/1.1 200 OK\ncontent-type: application/json')
    expect(responseHead({ ...answered, statusCode: 0, failure: 'unreachable' })).toBe('')
  })
})
