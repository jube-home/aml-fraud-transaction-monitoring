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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ModelTestRequest from '../ModelTestRequest.vue'
import type { InvokeExample } from '../model'

const entry = '22222222-2222-2222-2222-222222222222'
const edited = '{"edited":true}'

function example(patch: Partial<InvokeExample> = {}): InvokeExample {
  return {
    entityAnalysisModelGuid: '11111111-1111-1111-1111-111111111111',
    name: 'Model',
    contentType: 'application/json',
    path: '/api/Invoke/EntityAnalysisModel/11111111-1111-1111-1111-111111111111',
    body: '{"generated":1}',
    couldNotPlace: null,
    maximumRequestBytes: 1000,
    enableProxy: false,
    proxyStub: null,
    ...patch,
  }
}

function examples(value: InvokeExample = example()): StubRoute {
  return ['GET', /InvokeExample\/\d+$/, () => ({ status: 200, body: value })]
}

const accepted: StubRoute = [
  'POST',
  /^\/api\/Invoke\//,
  () => ({ status: 200, body: { entityAnalysisModelInstanceEntryGuid: entry } }),
]

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  api?.restore()
})

async function show(routes: StubRoute[]): Promise<Harness> {
  api = stubApi(routes)
  harness = await mountWith(ModelTestRequest, { modelId: 1 })

  return harness
}

async function click(id: string): Promise<void> {
  harness!.byTestId(id)!.click()
  await harness!.settle()
}

async function type(id: string, value: string): Promise<void> {
  const field = harness!.byTestId(id) as HTMLInputElement
  field.value = value
  field.dispatchEvent(new Event('input'))
  await harness!.settle()
}

function valueOf(id: string): string {
  return (harness!.byTestId(id) as HTMLInputElement).value
}

function editor(id: string): EditorView {
  return EditorView.findFromDOM(harness!.byTestId(id)!)!
}

async function write(id: string, value: string): Promise<void> {
  const view = editor(id)
  view.dispatch({ changes: { from: 0, to: view.state.doc.length, insert: value } })
  await harness!.settle()
}

async function enter(apiKey: string, idempotencyKey: string): Promise<void> {
  await click('test-request-mode-key')
  await type('test-request-api-key', apiKey)
  await click('tab-headers')
  await click('test-request-add-idempotency')
  await type('test-request-idempotency', idempotencyKey)
}

function invocations(): number {
  return api!.calls.filter((call) => call.method === 'POST').length
}

function collections(): number {
  return api!.calls.filter((call) => call.path.includes('/Callback/')).length
}

function result(status: number, body?: unknown): StubRoute {
  return ['GET', /\/Callback\//, () => ({ status, body })]
}

function hold(fragment: string): () => Promise<void> {
  const stubbed = globalThis.fetch
  let release = () => {}
  const gate = new Promise<void>((resolve) => {
    release = resolve
  })
  let held = false

  globalThis.fetch = (async (input: RequestInfo | URL, init?: RequestInit) => {
    const response = await stubbed(input, init)

    if (!held && String(input).includes(fragment)) {
      held = true
      await gate
    }

    return response
  }) as typeof fetch

  return async () => {
    release()
    await harness!.settle()
  }
}

describe('ModelTestRequest', () => {
  describe.each([
    ['direct', example()],
    ['relayed', example({ enableProxy: true, proxyStub: 'https://proxy.example' })],
  ])('%s', (_mode, value) => {
    it.each([
      ['a smart quote in the API key', '\u2019secret', '', 'The API key contains a character'],
      ['a zero-width space in the API key', 'sec\u200Bret', '', 'The API key contains'],
      ['a control character in the API key', 'sec\u0001ret', '', 'The API key contains'],
      ['a non-ASCII Idempotency-Key', 'secret', 'one\u200Btwo', 'The Idempotency-Key contains'],
    ])('does not send %s and says why', async (_case, apiKey, idempotencyKey, message) => {
      await show([examples(value)])
      await enter(apiKey, idempotencyKey)

      await click('test-request-send')

      expect(harness!.byTestId('test-request-problems')?.textContent).toContain(message)
      expect(invocations()).toBe(0)
    })
  })

  it('ignores an unused API key when the session is sent', async () => {
    await show([examples(), accepted])
    await click('test-request-mode-key')
    await type('test-request-api-key', 'sec\u200Bret')
    await click('test-request-mode-session')

    await click('test-request-send')

    expect(harness!.byTestId('test-request-problems')).toBeNull()
    expect(invocations()).toBe(1)
  })

  it('does not collect a callback with an API key that cannot be sent', async () => {
    await show([examples(), accepted, result(408)])
    await click('test-request-async')
    await click('test-request-send')
    await click('test-request-mode-key')
    await type('test-request-api-key', 'sec\u200Bret')
    const before = api!.calls.length

    await click('test-request-callback')

    expect(harness!.byTestId('test-request-problems')?.textContent).toContain('The API key')
    expect(api!.calls).toHaveLength(before)
  })

  it('keeps the panel, the exchange and the edited body when Regenerate fails', async () => {
    let asked = 0
    await show([
      [
        'GET',
        /InvokeExample\/1$/,
        () => (++asked === 1 ? { status: 200, body: example() } : { status: 500 }),
      ],
      accepted,
    ])
    await write('test-request-body', edited)
    await click('test-request-send')

    await click('test-request-regenerate')

    expect(asked).toBe(2)
    expect(harness!.byTestId('model-test-request')).not.toBeNull()
    expect(harness!.byTestId('test-request-load-problems')?.textContent).toContain(
      'could not be built',
    )
    expect(harness!.byTestId('status-1')).not.toBeNull()
    expect(editor('test-request-body').state.doc.toString()).toBe(edited)
  })

  it('drops the exchange, the Idempotency-Key and the callback step when the model changes', async () => {
    await show([examples(), accepted])
    await click('test-request-async')
    await click('tab-headers')
    await click('test-request-add-idempotency')
    await type('test-request-idempotency', 'first-model')
    await click('test-request-send')
    expect(harness!.byTestId('status-2')).not.toBeNull()

    harness!.mounted.setProps({ modelId: 2 })
    await harness!.settle()

    expect(harness!.byTestId('model-test-request')).not.toBeNull()
    expect(harness!.byTestId('status-1')).toBeNull()
    expect(harness!.byTestId('status-2')).toBeNull()
    expect(harness!.byTestId('test-request-awaiting')).not.toBeNull()
    expect(harness!.byTestId('test-request-callback')).toBeNull()
    expect(harness!.byTestId('test-request-idempotency')).toBeNull()
  })

  it('collects an asynchronous result at once, and only once', async () => {
    await show([examples(), accepted, result(200, { collected: true })])
    await click('test-request-async')

    await click('test-request-send')
    await harness!.settle()

    expect(harness!.byTestId('exchange-2')).not.toBeNull()
    expect(harness!.byTestId('test-request-callback')).toBeNull()
    expect(collections()).toBe(1)
  })

  it('collects at once when an ordinary send times out into asynchronous', async () => {
    await show([
      examples(),
      [
        'POST',
        /^\/api\/Invoke\//,
        () => ({
          status: 200,
          body: { entityAnalysisModelInstanceEntryGuid: entry, ImplicitAsyncTimedOut: true },
        }),
      ],
      result(200, {}),
    ])

    await click('test-request-send')

    expect(harness!.byTestId('exchange-2')).not.toBeNull()
    expect(collections()).toBe(1)
  })

  it('sends the session by default and shows the key field only for an API key', async () => {
    await show([examples(), accepted])

    expect(harness!.byTestId('test-request-api-key')).toBeNull()
    expect(harness!.byTestId('test-request-missing-key')).toBeNull()
    expect(harness!.byTestId('test-request-awaiting')).not.toBeNull()

    await click('test-request-mode-key')

    expect(harness!.byTestId('test-request-missing-key')).not.toBeNull()

    await type('test-request-api-key', 'secret')

    expect(harness!.byTestId('test-request-missing-key')).toBeNull()
  })

  it('formats the body in the editor, which is coloured as JSON', async () => {
    await show([examples()])

    expect(editor('test-request-body').state.doc.toString()).toBe('{"generated":1}')
    expect(harness!.byTestId('test-request-body')!.querySelector('.cm-line span')).not.toBeNull()

    await click('test-request-format')

    expect(editor('test-request-body').state.doc.toString()).toBe('{\n  "generated": 1\n}')
    expect((harness!.byTestId('test-request-format') as HTMLButtonElement).disabled).toBe(true)
  })

  it('moves between the two exchanges of an asynchronous request', async () => {
    await show([examples(), accepted, result(200, { collected: true })])
    await click('test-request-async')
    await click('test-request-send')
    await harness!.settle()

    expect(harness!.byTestId('exchange-1')).toBeNull()
    expect(harness!.byTestId('line-2')?.textContent).toContain('/Callback/')

    await click('test-request-exchange-1')

    expect(harness!.byTestId('exchange-2')).toBeNull()
    expect(harness!.byTestId('line-1')?.textContent).toContain('/Async')
  })

  it('collects nothing when the response carries the result', async () => {
    await show([examples(), accepted])

    await click('test-request-send')

    expect(harness!.byTestId('test-request-callback')).toBeNull()
    expect(collections()).toBe(0)
  })

  it('does not poll after a 408, and collects again from the button', async () => {
    await show([examples(), accepted, result(408)])
    await click('test-request-async')
    await click('test-request-send')
    await harness!.settle()

    expect(harness!.byTestId('status-2')?.textContent).toContain('408')
    expect(collections()).toBe(1)

    await click('test-request-callback')

    expect(collections()).toBe(2)
  })

  it('discards a result still being collected when the model changes', async () => {
    await show([examples(), accepted, result(200, {})])
    const release = hold('/Callback/')
    await click('test-request-async')
    await click('test-request-send')
    expect(harness!.byTestId('test-request-callback')).toBeNull()

    harness!.mounted.setProps({ modelId: 2 })
    await harness!.settle()
    await release()

    expect(harness!.byTestId('exchange-2')).toBeNull()
  })

  it('discards a result still being collected when another request is sent', async () => {
    await show([examples(), accepted, result(200, {})])
    const release = hold('/Callback/')
    await click('test-request-async')
    await click('test-request-send')
    await click('test-request-sync')

    await click('test-request-send')
    await release()

    expect(harness!.byTestId('status-1')).not.toBeNull()
    expect(harness!.byTestId('exchange-2')).toBeNull()
    expect(invocations()).toBe(2)
  })

  it('discards a response still in flight when the model changes, and collects nothing', async () => {
    await show([examples(), accepted])
    const release = hold('/api/Invoke/')
    await click('test-request-async')
    await click('test-request-send')

    harness!.mounted.setProps({ modelId: 2 })
    await harness!.settle()
    await release()

    expect(harness!.byTestId('status-1')).toBeNull()
    expect(collections()).toBe(0)
    expect((harness!.byTestId('test-request-send') as HTMLButtonElement).disabled).toBe(false)
  })

  it('offers Synchronous and Asynchronous above the URL', async () => {
    await show([examples()])

    expect(valueOf('test-request-url')).not.toMatch(/\/Async$/)
    await click('test-request-async')
    expect(valueOf('test-request-url')).toMatch(/\/Async$/)
    await click('test-request-sync')
    expect(valueOf('test-request-url')).not.toMatch(/\/Async$/)
  })

  it('sends no key until the header is added, and none once it is removed', async () => {
    await show([examples(), accepted])
    await click('tab-headers')
    const rows = () =>
      harness!.byTestId('test-request-headers')!.querySelectorAll('tbody tr').length
    const tab = () => harness!.byTestId('tab-headers')!.textContent

    expect(harness!.byTestId('test-request-idempotency')).toBeNull()
    expect(rows()).toBe(2)
    expect(tab()).toContain('(2)')

    await click('test-request-add-idempotency')

    expect(rows()).toBe(3)
    expect(tab()).toContain('(3)')
    expect(harness!.byTestId('test-request-add-idempotency')).toBeNull()

    await click('test-request-remove-idempotency')

    expect(rows()).toBe(2)
    expect(tab()).toContain('(2)')
    expect(harness!.byTestId('test-request-add-idempotency')).not.toBeNull()
  })

  it('does not send a header that was emptied, and leaves it empty', async () => {
    await show([examples()])
    await click('tab-headers')
    await click('test-request-add-idempotency')
    await type('test-request-idempotency', '')

    expect(harness!.byTestId('tab-headers')!.textContent).toContain('(2)')

    await click('tab-body')
    await write('test-request-body', edited)
    await click('tab-headers')

    expect(valueOf('test-request-idempotency')).toBe('')
  })

  it('keeps a generated key until the body changes', async () => {
    await show([examples(), accepted])
    await click('tab-headers')
    await click('test-request-add-idempotency')
    const first = valueOf('test-request-idempotency')

    expect(first).toMatch(/^[0-9a-f]{32}$/)

    await click('test-request-send')
    await click('test-request-send')

    expect(valueOf('test-request-idempotency')).toBe(first)

    await click('tab-body')
    await write('test-request-body', edited)
    await click('tab-headers')

    expect(valueOf('test-request-idempotency')).toMatch(/^[0-9a-f]{32}$/)
    expect(valueOf('test-request-idempotency')).not.toBe(first)
  })

  it('keeps a key that was typed when the body changes', async () => {
    await show([examples()])
    await click('tab-headers')
    await click('test-request-add-idempotency')
    await type('test-request-idempotency', 'mine')
    await click('tab-body')
    await write('test-request-body', edited)
    await click('tab-headers')

    expect(valueOf('test-request-idempotency')).toBe('mine')
  })

  it('shows raw HTTP and curl for the draft before anything is sent', async () => {
    await show([examples()])
    await click('tab-http')

    expect(editor('request-1').state.doc.toString()).toContain('{"generated":1}')

    await click('test-request-async')

    expect(editor('request-1').state.doc.toString()).toContain('/Async HTTP/1.1')

    await click('tab-curl')

    expect(editor('request-1').state.doc.toString()).toContain('curl -i -X POST')
    expect(invocations()).toBe(0)
  })

  it('shows the callback request while the second exchange is chosen', async () => {
    await show([examples(), accepted, result(200, {})])
    await click('test-request-async')
    await click('test-request-send')
    await harness!.settle()
    await click('tab-http')

    expect(editor('request-2').state.doc.toString()).toContain('/Callback/')
    expect(harness!.byTestId('test-request-shown')?.textContent).toContain('callback GET')

    await click('test-request-exchange-1')

    expect(editor('request-1').state.doc.toString()).toContain('POST ')
    expect(harness!.byTestId('test-request-shown')?.textContent).toContain('POST')
  })

  it('hides the key in the callback request again once it is no longer revealed', async () => {
    await show([examples(), accepted, result(200, {})])
    await click('test-request-mode-key')
    await type('test-request-api-key', 'secret-key')
    await click('test-request-reveal')
    await click('test-request-async')
    await click('test-request-send')
    await harness!.settle()
    await click('tab-http')

    expect(editor('request-2').state.doc.toString()).toContain('secret-key')

    await click('test-request-reveal')

    expect(editor('request-2').state.doc.toString()).not.toContain('secret-key')
    expect(editor('request-2').state.doc.toString()).toContain('X-API-KEY: <your API key>')
  })

  it('offers to try again only when the automatic collect did not come back', async () => {
    let asked = 0
    await show([
      examples(),
      accepted,
      ['GET', /\/Callback\//, () => (++asked === 1 ? { status: 408 } : { status: 200, body: {} })],
    ])
    await click('test-request-async')
    await click('test-request-send')
    await harness!.settle()

    expect(harness!.byTestId('test-request-callback')?.textContent).toContain(
      'Try collecting again',
    )

    await click('test-request-callback')

    expect(harness!.byTestId('status-2')?.textContent).toContain('200')
    expect(harness!.byTestId('test-request-callback')).toBeNull()
  })
})
