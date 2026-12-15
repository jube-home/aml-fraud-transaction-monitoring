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
import { defineComponent, h, nextTick } from 'vue'
import { mountWith, settle, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import CaseProcesses from '../../cases/detail/CaseProcesses.vue'
import { eventStreamStatus, startAppEvents, stopAppEvents } from '../../events/appEvents'
import { FakeEventSource, serviceChange } from '../../test-support/fakeEventSource'

const me = vi.fn()

vi.mock('vue-router', () => ({
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (props, { slots }) =>
      () =>
        h('a', { 'data-to': JSON.stringify(props.to) }, slots.default?.()),
  }),
}))

vi.mock('../../process/BpmnPreview.vue', () => ({
  default: defineComponent({
    props: { xml: { type: String, default: '' }, markers: { type: Object, default: undefined } },
    setup: () => () => h('div'),
  }),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-live-refresh-test'], queryFn: () => me() },
}))

const task = {
  taskId: 'a',
  name: 'Review the reply',
  created: null,
  instanceId: 5,
  definitionKey: 'review',
  businessKey: '4812',
  caseId: 4812,
  caseKey: 'AccountId',
  caseKeyValue: 'PRC-1',
  caseWorkflowFormId: null,
  formName: null,
  assignee: null,
  claimedByMe: false,
  decisionRequestId: null,
  decisionKind: null,
  dueDate: null,
  overdue: false,
  offersOutcome: false,
  subject: null,
}

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined
let waiting: object[] = []
let release: (() => void) | undefined

function taskCalls(): number {
  return api!.calls.filter((call) => call.path === '/api/ProcessTask').length
}

async function mount(): Promise<FakeEventSource> {
  me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
  api = stubApi([['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: waiting })]])
  harness = await mountWith(CaseProcesses, { caseId: 4812 })

  startAppEvents({ client: harness.client, onNotification: vi.fn(), onRevoked: vi.fn() })

  const source = FakeEventSource.instances[0]!

  source.open()
  await settle()

  return source
}

beforeEach(() => {
  FakeEventSource.reset()
  vi.stubGlobal('EventSource', FakeEventSource)
  waiting = []
  release = undefined
})

afterEach(() => {
  stopAppEvents()
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.unstubAllGlobals()
  vi.clearAllMocks()
})

describe('case Processes panel stays current without a refresh', () => {
  it('shows a task the engine created the moment the push arrives, with no polling', async () => {
    const source = await mount()

    expect(harness!.byTestId('case-process-next')).toBeNull()

    waiting = [task]
    source.emit('serviceChange', serviceChange('ProcessTask', 4812))
    await settle()

    expect(harness!.byTestId('case-process-next-name')?.textContent).toContain('Review the reply')
  })

  it('ignores a push for an unrelated area', async () => {
    const source = await mount()
    const before = taskCalls()

    waiting = [task]
    source.emit('serviceChange', serviceChange('Case', 4812))
    await settle()

    expect(taskCalls()).toBe(before)
    expect(harness!.byTestId('case-process-next')).toBeNull()
  })

  it('catches up when the stream reconnects after a drop', async () => {
    const source = await mount()

    source.drop()
    waiting = [task]
    await settle()

    expect(harness!.byTestId('case-process-next')).toBeNull()

    source.open()
    await settle()

    expect(harness!.byTestId('case-process-next')).not.toBeNull()
  })

  it('catches up when the event stream reopens', async () => {
    await mount()

    eventStreamStatus.value = 'connecting'
    await nextTick()
    waiting = [task]
    eventStreamStatus.value = 'open'
    await settle()

    expect(harness!.byTestId('case-process-next')).not.toBeNull()
  })

  it('has a Refresh button with a label and tooltip that fetches again and shows a spinner while it does', async () => {
    waiting = [task]
    await mount()

    const original = globalThis.fetch
    const gate = new Promise<void>((resolve) => (release = resolve))

    globalThis.fetch = (async (input: RequestInfo | URL, init?: RequestInit) => {
      if (String(input) === '/api/ProcessTask') await gate

      return original(input, init)
    }) as typeof fetch

    const button = harness!.byTestId('case-processes-refresh') as HTMLButtonElement

    expect(button.getAttribute('aria-label')).toBe('Refresh')
    expect(button.parentElement?.getAttribute('data-tip')).toBeTruthy()
    expect(harness!.byTestId('case-processes-refresh-spinner')).toBeNull()

    const before = taskCalls()

    waiting = [{ ...task, name: 'Chase the reply' }]
    button.click()
    await nextTick()
    await nextTick()

    expect(harness!.byTestId('case-processes-refresh-spinner')).not.toBeNull()
    expect((harness!.byTestId('case-processes-refresh') as HTMLButtonElement).disabled).toBe(true)

    release!()
    await settle()
    globalThis.fetch = original

    expect(harness!.byTestId('case-processes-refresh-spinner')).toBeNull()
    expect(taskCalls()).toBeGreaterThan(before)
    expect(harness!.byTestId('case-process-next-name')?.textContent).toContain('Chase the reply')
  })
})
