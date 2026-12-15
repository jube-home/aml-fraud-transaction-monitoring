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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../checklist/__tests__/support'
import DecideResearchDialog from '../DecideResearchDialog.vue'
import type { CaseDetail } from '../types'

const record = { id: 9041, caseKey: 'AccountId', caseKeyValue: 'A-1' }

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(routes: StubRoute[] = []): Promise<Harness> {
  stub = stubApi(routes)
  harness = await mountWith(
    DecideResearchDialog,
    { open: true, detail: record as unknown as CaseDetail },
    ['close'],
  )
  element('case-research-source-add').click()
  await harness.settle()

  return harness
}

function element<T extends HTMLElement>(testid: string): T {
  return harness!.byTestId(testid) as T
}

function type(target: HTMLInputElement | HTMLTextAreaElement, text: string): void {
  target.value = text
  target.dispatchEvent(new Event('input', { bubbles: true }))
}

function rows(testid: string): HTMLInputElement[] {
  return [...harness!.root.querySelectorAll<HTMLInputElement>(`[data-testid="${testid}"]`)]
}

async function fill(): Promise<void> {
  type(element('case-research-topic'), 'Who owns ACME?')
  type(element('case-research-findings'), 'A holding company.')
  await harness!.settle()
}

const add = () => element<HTMLButtonElement>('case-research-add')

const posted = () =>
  stub!.calls.filter((call) => call.method === 'POST' && call.path === '/api/CaseResearch')

const saved: StubRoute = [
  'POST',
  /^\/api\/CaseResearch$/,
  () => ({ status: 200, body: { id: 33 } }),
]

describe('DecideResearchDialog', () => {
  it('keeps Add in the footer, last, disabled with its reason until it can save', async () => {
    await mount()

    const buttons = [...add().closest('footer')!.querySelectorAll('button')]

    expect(buttons.at(-1)).toBe(add())
    expect(add().disabled).toBe(true)
    expect(add().title).toContain('Topic')

    await fill()

    expect(add().disabled).toBe(false)
    expect(add().title).toBe('')
  })

  it('allows fifty sources and then says the limit', async () => {
    await mount()

    expect(harness!.byTestId('case-research-sources-limit')).toBeNull()

    for (let count = 1; count < 50; count++) element('case-research-source-add').click()
    await harness!.settle()

    expect(rows('case-research-source-url')).toHaveLength(50)
    expect(element<HTMLButtonElement>('case-research-source-add').disabled).toBe(true)
    expect(element('case-research-sources-limit').textContent).toContain('50')
  })

  it('marks the row the server refused and stays open', async () => {
    await mount([
      [
        'POST',
        /^\/api\/CaseResearch$/,
        () => ({
          status: 400,
          body: { errors: [{ propertyName: 'Sources[1].Url', errorMessage: 'Not an address.' }] },
        }),
      ],
    ])
    await fill()
    element('case-research-source-add').click()
    await harness!.settle()
    type(rows('case-research-source-url')[0]!, 'https://example.org/a')
    type(rows('case-research-source-url')[1]!, 'https://example.org/b')
    await harness!.settle()
    add().click()
    await harness!.settle()

    const errors = rows('case-research-source-error')

    expect(errors).toHaveLength(1)
    expect(errors[0]!.textContent).toContain('Not an address.')
    expect(errors[0]!.closest('tr')!.querySelector<HTMLInputElement>('[type="url"]')!.value).toBe(
      'https://example.org/b',
    )
    expect(harness!.mounted.emitted.close).toBeUndefined()
  })

  it('keeps what was typed and shows a problem when the server fails', async () => {
    await mount([['POST', /^\/api\/CaseResearch$/, () => ({ status: 500 })]])
    await fill()
    add().click()
    await harness!.settle()

    expect(element('case-research-dialog').textContent).toContain('The research was not added.')
    expect(element<HTMLTextAreaElement>('case-research-findings').value).toBe('A holding company.')
    expect(harness!.mounted.emitted.close).toBeUndefined()
  })

  it('closes on success', async () => {
    await mount([saved])
    await fill()
    add().click()
    await harness!.settle()

    expect(posted()).toHaveLength(1)
    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })

  it('offers a retry for a failed file without posting the research again', async () => {
    let attempts = 0

    await mount([
      saved,
      [
        'POST',
        /^\/api\/CaseFile\/Upload$/,
        () => (++attempts === 1 ? { status: 500 } : { status: 200, body: {} }),
      ],
    ])
    await fill()

    const input = element<HTMLInputElement>('case-research-files-input')

    Object.defineProperty(input, 'files', {
      configurable: true,
      value: [new File(['x'], 'proof.txt', { type: 'text/plain' })],
    })
    input.dispatchEvent(new Event('change', { bubbles: true }))
    await harness!.settle()
    add().click()
    await harness!.settle()

    expect(element('case-research-partial').textContent).toContain('proof.txt')
    expect(harness!.mounted.emitted.close).toBeUndefined()

    element('case-research-retry').click()
    await harness!.settle()

    expect(posted()).toHaveLength(1)
    expect(attempts).toBe(2)
    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })
})
