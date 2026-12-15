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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../../cases/checklist/__tests__/support'
import TriggersPanel from '../TriggersPanel.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const triggers = [
  {
    kindId: 1,
    id: 4,
    name: 'h',
    summary: 'Starts a new instance when: Case created.',
    eventKindId: 1,
    modeId: 1,
    messageName: null,
    scopeId: null,
    enabled: true,
  },
  {
    kindId: 2,
    id: 2,
    name: 'Binding',
    summary: 'Decides what happens when a case moves into a status.',
    eventKindId: 0,
    modeId: 1,
    messageName: null,
    scopeId: null,
    enabled: false,
  },
]

async function mount(
  props: { saved: boolean; canAdd: boolean },
  listed: object[] = triggers,
): Promise<void> {
  const routes = [
    ['GET', /^\/api\/CaseWorkflow$/, () => ({ status: 200, body: [{ id: 7, name: 'Alerts' }] })],
    ['GET', /^\/api\/ProcessTrigger\/ByDefinitionKey\//, () => ({ status: 200, body: listed })],
    [
      'GET',
      /^\/api\/ProcessHook\/Events$/,
      () => ({
        status: 200,
        body: [
          { kind: 1, name: 'Case created', variables: ['caseId', 'status'] },
          { kind: 4, name: 'Case note added', variables: ['caseId', 'noteId'] },
          { kind: 17, name: 'Activation rule matched', variables: ['payload'] },
        ],
      }),
    ],
    [
      'GET',
      /^\/api\/ProcessHook$/,
      () => ({
        status: 200,
        body: [
          {
            id: 1,
            name: 'x',
            eventKind: 4,
            scopeId: null,
            mode: 2,
            definitionKey: 'other',
            messageName: 'info-in',
            variableMapping: {},
            reEntrant: false,
            enabled: true,
            dedupePerBusinessKey: true,
            maxStartsPerMinute: 1,
            maxConcurrentInstances: 1,
            managedByBinding: false,
            completionPolicy: 0,
          },
        ],
      }),
    ],
    ['POST', /^\/api\/ProcessTrigger$/, () => ({ status: 200, body: { id: 9 } })],
  ] satisfies StubRoute[]

  api = stubApi(routes)
  harness = await mountWith(TriggersPanel, { definitionKey: 'review-alert', ...props })
}

async function set(testId: string, value: string): Promise<void> {
  const field = harness!.byTestId(testId) as HTMLInputElement | HTMLSelectElement

  expect(field, testId).not.toBeNull()
  field.value = value
  field.dispatchEvent(new Event('input', { bubbles: true }))
  field.dispatchEvent(new Event('change', { bubbles: true }))
  await harness!.settle()
}

describe('TriggersPanel', () => {
  it('asks for the triggers of the process and lists hooks and bindings in plain words', async () => {
    await mount({ saved: true, canAdd: true })

    expect(
      api!.calls.some((call) => call.path === '/api/ProcessTrigger/ByDefinitionKey/review-alert'),
    ).toBe(true)
    expect(harness!.byTestId('editor-trigger-hook-4')?.textContent).toContain(
      'Starts a new instance when: Case created.',
    )
    expect(harness!.byTestId('editor-trigger-binding-2')?.textContent).toContain('off')
  })

  it('says nothing starts the process yet, and does not ask before the process is saved', async () => {
    await mount({ saved: true, canAdd: false }, [])

    expect(harness!.byTestId('editor-triggers-none')).not.toBeNull()
    expect(harness!.byTestId('editor-triggers-denied')).not.toBeNull()
    expect(harness!.byTestId('editor-trigger-add')).toBeNull()

    harness!.unmount()
    api!.restore()

    await mount({ saved: false, canAdd: true })

    expect(harness!.byTestId('editor-triggers-unsaved')).not.toBeNull()
    expect(api!.calls.some((call) => call.path.startsWith('/api/ProcessTrigger'))).toBe(false)
  })

  it('adds a hook that starts the process on an event, with the variables the event exposes explained', async () => {
    await mount({ saved: true, canAdd: true })

    expect(harness!.root.textContent).toContain('The process receives: caseId, status.')

    await set('editor-trigger-event', '1')
    expect((harness!.byTestId('editor-trigger-add') as HTMLButtonElement).disabled).toBe(true)
    expect(
      [...harness!.byTestId('editor-trigger-event')!.querySelectorAll('option')].map(
        (option) => option.value,
      ),
    ).toEqual(['1', '4'])

    await set('editor-trigger-workflow', '7')
    await harness!.byTestId('editor-trigger-add')!.click()
    await harness!.settle()

    const post = api!.calls.find(
      (call) => call.method === 'POST' && call.path === '/api/ProcessTrigger',
    )!

    expect(post.body).toEqual({
      definitionKey: 'review-alert',
      eventKindId: 1,
      scopeId: 7,
      modeId: 1,
      messageName: null,
    })
  })

  it('adds a message hook with a name offered from the existing hooks and its case workflow', async () => {
    await mount({ saved: true, canAdd: true })

    await set('editor-trigger-event', '4')
    await set('editor-trigger-mode', '2')

    const offered = [...harness!.root.querySelectorAll('#editor-trigger-messages option')].map(
      (o) => (o as HTMLOptionElement).value,
    )

    expect(offered).toEqual(['info-in'])
    expect((harness!.byTestId('editor-trigger-add') as HTMLButtonElement).disabled).toBe(true)

    await set('editor-trigger-message', 'info-in')
    await set('editor-trigger-workflow', '7')
    await harness!.byTestId('editor-trigger-add')!.click()
    await harness!.settle()

    const post = api!.calls.find((call) => call.method === 'POST')!

    expect(post.body).toEqual({
      definitionKey: 'review-alert',
      eventKindId: 4,
      scopeId: 7,
      modeId: 2,
      messageName: 'info-in',
    })
  })
})

function unloadBlocked(): boolean {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

describe('TriggersPanel unsaved trigger', () => {
  it('counts a half built trigger as unsaved until it is added', async () => {
    await mount({ saved: true, canAdd: true })

    expect(unloadBlocked()).toBe(false)

    await set('editor-trigger-workflow', '7')

    expect(unloadBlocked()).toBe(true)

    harness!.byTestId('editor-trigger-add')!.click()
    await harness!.settle()

    expect(unloadBlocked()).toBe(false)
  })
})
