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

import { EditorView } from '@codemirror/view'
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import ExchangeView from '../ExchangeView.vue'
import type { Exchange, Received } from '../model'

function exchange(patch: Partial<Received> = {}): Exchange {
  return {
    request: {
      method: 'POST',
      url: 'http://host:5001/api/Invoke/EntityAnalysisModel/guid',
      headers: [['Content-Type', 'application/json']],
      body: '{"a":1}',
    },
    response: {
      statusCode: 200,
      reason: 'OK',
      failure: null,
      milliseconds: 12,
      bytes: 7,
      truncated: false,
      headers: [['content-type', 'application/json']],
      body: '{"b":2}',
      ...patch,
    },
  }
}

let harness: Harness | undefined

afterEach(() => harness?.unmount())

async function show(patch: Partial<Received> = {}): Promise<Harness> {
  harness = await mountWith(ExchangeView, { exchange: exchange(patch), number: 1 })

  return harness
}

function text(id: string): string | undefined {
  return harness!.byTestId(id)?.textContent?.trim()
}

function code(id: string): string | undefined {
  const host = harness!.byTestId(id)

  return host ? EditorView.findFromDOM(host)?.state.doc.toString() : undefined
}

async function choose(label: string): Promise<void> {
  const tab = [...harness!.root.querySelectorAll<HTMLElement>('[role="tab"]')].find(
    (candidate) => candidate.textContent?.trim() === label,
  )
  tab!.click()
  await harness!.settle()
}

describe('ExchangeView', () => {
  it('shows the status, the request line and the formatted body, coloured', async () => {
    await show()

    expect(text('status-1')).toBe('200 OK')
    expect(text('line-1')).toContain('POST')
    expect(text('line-1')).toContain('http://host:5001/api/Invoke/EntityAnalysisModel/guid')
    expect(code('response-1')).toBe('{\n  "b": 2\n}')
    expect(harness!.byTestId('response-1')!.querySelector('.cm-line span')).not.toBeNull()
    expect(harness!.byTestId('hint-1')).toBeNull()
  })

  it('switches to the unformatted body and the response headers, and offers no request views', async () => {
    await show()

    harness!.root.querySelector<HTMLInputElement>('input[type="checkbox"]')!.click()
    await harness!.settle()
    expect(code('response-1')).toBe('{"b":2}')

    await choose('Response headers')
    expect(code('response-1')).toBe('HTTP/1.1 200 OK\ncontent-type: application/json')
    expect(harness!.root.querySelectorAll('[role="tab"]')).toHaveLength(2)
  })

  it('says when the first answer was given again', async () => {
    await show({ body: '{"b":2,"IdempotentReplayed":true}' })

    expect(text('replayed-1')).toContain('the model did not run again')
  })

  it('starts long members folded, and expands and collapses them', async () => {
    const member = Object.fromEntries(Array.from({ length: 12 }, (_, i) => [`k${i}`, i]))
    await show({ body: JSON.stringify({ long: member, short: { a: 1 } }) })
    const folds = () =>
      harness!.byTestId('response-1')!.querySelectorAll('.cm-foldPlaceholder').length

    expect(folds()).toBe(1)

    harness!.byTestId('expand-1')!.click()
    await harness!.settle()
    expect(folds()).toBe(0)

    harness!.byTestId('collapse-1')!.click()
    await harness!.settle()
    expect(folds()).toBe(1)
  })

  it.each([
    [400, 'The body could not be read'],
    [401, 'The credential was missing'],
    [403, 'you may not invoke this model'],
    [404, 'Nothing was found'],
    [408, 'not ready in time'],
    [409, 'already been received'],
    [422, 'already been used with a different body'],
    [429, 'Too many requests'],
    [503, 'cannot take the request'],
  ])('explains a %i', async (statusCode, hint) => {
    await show({ statusCode, reason: '' })

    expect(text('hint-1')).toContain(hint)
  })

  it.each([
    ['timeout' as const, 'did not answer in time'],
    ['unreachable' as const, 'could not be reached'],
  ])('says there was no response after a %s', async (failure, message) => {
    await show({ statusCode: 0, reason: '', failure, headers: [], body: '' })

    expect(text('status-1')).toBe('No response')
    expect(harness!.root.textContent).toContain(message)
    expect(text('response-1')).toBe('The response has no body.')
  })

  it('says when the response was cut short', async () => {
    await show({ truncated: true })

    expect(harness!.root.textContent).toContain('too large to show in full')
  })
})
