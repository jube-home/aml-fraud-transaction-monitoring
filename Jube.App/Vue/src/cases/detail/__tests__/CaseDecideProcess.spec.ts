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
import { defineComponent, h } from 'vue'
import { createMemoryHistory, createRouter } from 'vue-router'
import {
  installDialogStubs,
  mountWith,
  view,
  settle,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../checklist/__tests__/support'
import CaseDecide from '../CaseDecide.vue'
import { useToastStore } from '../../../stores/toasts'
import { startAppEvents, stopAppEvents } from '../../../events/appEvents'
import { FakeEventSource, serviceChange } from '../../../test-support/fakeEventSource'
import type { CaseDetail } from '../types'

vi.mock('../../../datasource/TemplateForm.vue', () => ({
  default: defineComponent({
    props: { html: { type: String, default: '' } },
    setup: (props) => () => h('div', { 'data-testid': 'template-form' }, props.html),
  }),
}))

const record = {
  id: 9041,
  caseWorkflowGuid: 'workflow',
  caseWorkflowStatusGuid: 'a',
  locked: true,
  lockedUser: 'alex',
  closedStatusId: 0,
  rating: 0,
  diary: false,
  diaryDate: null,
}

const task = {
  taskId: 'n1',
  name: 'Ask for the information',
  created: null,
  instanceId: 5,
  definitionKey: 'review',
  businessKey: '9041',
  caseId: 9041,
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

const offeredDefault = [
  { definitionKey: 'request-information', definitionName: 'Request information' },
]

let offered: object[] = offeredDefault

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  installDialogStubs()
  offered = offeredDefault
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(
  permissions: number[],
  tasks: object[],
  extra: StubRoute[] = [],
  layout: 'side' | 'story' = 'side',
): Promise<Harness> {
  stub = stubApi([
    ['GET', /^\/api\/CaseChecklist\/9041$/, () => ({ status: 200, body: view([]) })],
    [
      'GET',
      /^\/api\/Me$/,
      () => ({ status: 200, body: { userName: 'alex', permissions, landlord: false } }),
    ],
    ['GET', /^\/api\/ProcessTask$/, () => ({ status: 200, body: tasks })],
    ['GET', /^\/api\/ProcessOffer\/ForCase\/9041$/, () => ({ status: 200, body: offered })],
    ...extra,
  ])

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/', component: { template: '<div></div>' } }],
  })

  await router.push('/')
  await router.isReady()

  return mountWith(
    CaseDecide,
    { detail: record as unknown as CaseDetail, row: null, userName: 'alex', layout },
    [],
    [router],
  )
}

describe('CaseDecide process tiles', () => {
  it.each(['side', 'story'] as const)(
    'puts a primary Next step tile first when a task waits for this person (%s layout)',
    async (layout) => {
      harness = await mount([83, 82], [task, { ...task, taskId: 'x', caseId: 1 }], [], layout)

      const tile = harness.byTestId('case-decide-tab-nextstep-n1')

      expect(tile?.textContent).toContain('Next step: Ask for the information')
      expect(tile?.className).toContain('text-primary')
      expect(harness.byTestId('case-decide-actions')?.querySelector('button')).toBe(tile)
      expect(harness.byTestId('case-decide-tab-nextstep-x')).toBeNull()
      expect(harness.byTestId('case-decide-tab-process')).not.toBeNull()
    },
  )

  it('shows a Next step tile the moment the push for a new task arrives, without a page refresh or a poll', async () => {
    FakeEventSource.reset()
    vi.stubGlobal('EventSource', FakeEventSource)

    try {
      const waiting: object[] = []

      harness = await mount([83, 82], waiting)
      startAppEvents({ client: harness.client, onNotification: vi.fn(), onRevoked: vi.fn() })
      FakeEventSource.instances[0]!.open()
      await settle()

      expect(harness.byTestId('case-decide-tab-nextstep-n1')).toBeNull()

      waiting.push(task)
      FakeEventSource.instances[0]!.emit('serviceChange', serviceChange('ProcessTask', 9041))
      await settle()

      expect(harness.byTestId('case-decide-tab-nextstep-n1')).not.toBeNull()
    } finally {
      stopAppEvents()
      vi.unstubAllGlobals()
    }
  })

  it('has a Refresh button in the panel header that fetches the steps again', async () => {
    const waiting: object[] = []

    harness = await mount([83, 82], waiting)

    const button = harness.byTestId('case-decide-refresh') as HTMLButtonElement

    expect(button.getAttribute('aria-label')).toBe('Refresh')
    expect(harness.byTestId('case-decide-tab-nextstep-n1')).toBeNull()

    waiting.push(task)
    button.click()
    await settle()

    expect(harness.byTestId('case-decide-tab-nextstep-n1')).not.toBeNull()
  })

  it('offers no Next step tile for a task held by someone else or without permission 83', async () => {
    harness = await mount([83], [{ ...task, assignee: 'sam' }])

    expect(harness.byTestId('case-decide-tab-nextstep-n1')).toBeNull()
    harness.unmount()
    stub!.restore()
    harness = await mount([82], [task])

    expect(harness.byTestId('case-decide-tab-nextstep-n1')).toBeNull()
  })

  it('offers no Start a process tile without permission 82 and does not ask what is offered', async () => {
    harness = await mount([83], [])

    expect(harness.byTestId('case-decide-tab-process')).toBeNull()
    expect(stub!.calls.some((call) => call.path.includes('/api/ProcessOffer'))).toBe(false)
  })

  it('offers no Start a process tile when nothing is offered for the status of the case', async () => {
    offered = []
    harness = await mount([82], [])

    expect(harness.byTestId('case-decide-tab-process')).toBeNull()
    expect(stub!.calls.some((call) => call.path === '/api/ProcessOffer/ForCase/9041')).toBe(true)
  })

  it('asks the server which processes are offered for the case instead of listing every definition', async () => {
    harness = await mount([82], [])

    expect(stub!.calls.some((call) => call.path === '/api/ProcessDefinition')).toBe(false)
    expect(harness.byTestId('case-decide-tab-process')).not.toBeNull()
  })

  it('shows the message of a refused start through the toast', async () => {
    harness = await mount(
      [82],
      [],
      [
        [
          'POST',
          /\/api\/ProcessInstance\/Start$/,
          () => ({
            status: 409,
            body: { message: 'Only these may be started from this status: Request information' },
          }),
        ],
      ],
    )
    harness.byTestId('case-decide-tab-process')!.click()
    await settle()

    const choice = harness.byTestId('case-process-choice') as HTMLSelectElement

    choice.value = 'request-information'
    choice.dispatchEvent(new Event('change', { bubbles: true }))
    await settle()
    ;(harness.byTestId('case-process-start-button') as HTMLButtonElement).click()
    await settle()

    expect(useToastStore(harness.pinia).items.map((toast) => toast.text)).toContain(
      'Only these may be started from this status: Request information',
    )
  })

  it('completes a plain step from a lightbox with no submission', async () => {
    harness = await mount(
      [83],
      [task],
      [
        [
          'POST',
          /\/api\/ProcessTask\/n1\/Complete$/,
          () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
        ],
      ],
    )
    harness.byTestId('case-decide-tab-nextstep-n1')!.click()
    await settle()

    expect(harness.byTestId('case-process-task-dialog')?.hasAttribute('open')).toBe(true)

    harness.byTestId('task-complete')!.click()
    await settle()

    expect(stub!.calls.find((c) => c.path.endsWith('/n1/Complete'))?.body).toEqual({
      entry: null,
      outcome: null,
      reason: null,
    })
    expect(harness.byTestId('case-process-task-dialog')?.hasAttribute('open')).toBe(false)
  })

  it('approves or rejects a step that offers an outcome with a reason', async () => {
    harness = await mount(
      [83],
      [{ ...task, offersOutcome: true, subject: 'A change' }],
      [
        [
          'POST',
          /\/api\/ProcessTask\/n1\/Complete$/,
          () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
        ],
      ],
    )
    harness.byTestId('case-decide-tab-nextstep-n1')!.click()
    await settle()

    const reason = harness.byTestId('task-reason') as HTMLInputElement

    reason.value = 'Not enough evidence'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await settle()
    harness.byTestId('task-reject')!.click()
    await settle()

    expect(stub!.calls.find((c) => c.path.endsWith('/n1/Complete'))?.body).toEqual({
      entry: null,
      outcome: 'reject',
      reason: 'Not enough evidence',
    })
  })

  it('offers a step that has outcomes as a choice and completes it with the chosen key', async () => {
    const outcomes = [
      { key: 'cleared', label: 'Cleared', needsReason: false },
      { key: 'escalate', label: 'Escalate', needsReason: true },
    ]

    harness = await mount(
      [83],
      [{ ...task, offersOutcome: true, outcomes }],
      [
        [
          'POST',
          /\/api\/ProcessTask\/n1\/Complete$/,
          () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
        ],
      ],
    )
    harness.byTestId('case-decide-tab-nextstep-n1')!.click()
    await settle()

    expect(harness.byTestId('task-reject')).toBeNull()
    expect((harness.byTestId('task-done') as HTMLButtonElement).disabled).toBe(true)

    const radio = harness.byTestId('task-outcome-cleared') as HTMLInputElement

    radio.checked = true
    radio.dispatchEvent(new Event('change', { bubbles: true }))
    await settle()
    harness.byTestId('task-done')!.click()
    await settle()

    expect(stub!.calls.find((c) => c.path.endsWith('/n1/Complete'))?.body).toEqual({
      entry: null,
      outcome: 'cleared',
      reason: null,
    })
  })

  it('starts the chosen process keyed by the case id with a request id', async () => {
    harness = await mount(
      [82],
      [],
      [
        [
          'POST',
          /\/api\/ProcessInstance\/Start$/,
          () => ({ status: 200, body: { instanceId: 9, alreadyStarted: false } }),
        ],
      ],
    )
    harness.byTestId('case-decide-tab-process')!.click()
    await settle()

    const choice = harness.byTestId('case-process-choice') as HTMLSelectElement

    expect(Array.from(choice.options).map((o) => o.value)).toEqual(['', 'request-information'])
    expect(choice.options[1]?.textContent?.trim()).toBe('Request information')

    choice.value = 'request-information'
    choice.dispatchEvent(new Event('change', { bubbles: true }))
    await settle()
    ;(harness.byTestId('case-process-start-button') as HTMLButtonElement).click()
    await settle()

    const body = stub!.calls.find((c) => c.path.endsWith('/Start'))?.body as Record<string, unknown>

    expect(body).toMatchObject({ definitionKey: 'request-information', businessKey: '9041' })
    expect(typeof body.requestId).toBe('string')
  })

  it('asks for the waiting steps again once a process is started so its next step appears', async () => {
    harness = await mount(
      [82, 83],
      [],
      [
        [
          'POST',
          /\/api\/ProcessInstance\/Start$/,
          () => ({ status: 200, body: { instanceId: 9, alreadyStarted: false } }),
        ],
      ],
    )
    harness.byTestId('case-decide-tab-process')!.click()
    await settle()

    const listed = () =>
      stub!.calls.filter((c) => c.method === 'GET' && /\/api\/ProcessTask$/.test(c.path)).length
    const before = listed()

    const choice = harness.byTestId('case-process-choice') as HTMLSelectElement

    choice.value = 'request-information'
    choice.dispatchEvent(new Event('change', { bubbles: true }))
    await settle()
    ;(harness.byTestId('case-process-start-button') as HTMLButtonElement).click()
    await settle()

    expect(listed()).toBeGreaterThan(before)
  })

  const withForm = [
    {
      definitionKey: 'platform-health-review',
      definitionName: 'Platform health review',
      startFormGuid: '7d2f6b3e-4c19-4f0a-9a52-3b8e1d6c5a47',
      startFormId: 61,
      startFormName: 'Request',
      startFormVariables: 'to=to',
    },
  ]

  async function chooseHealth(extra: StubRoute[]): Promise<void> {
    offered = withForm
    harness = await mount(
      [82],
      [],
      [
        [
          'POST',
          /\/api\/CaseWorkflowDisplayExecution\/Form$/,
          () => ({ status: 200, body: { html: '<input name="to">', visibleFields: ['to'] } }),
        ],
        ...extra,
      ],
    )
    harness.byTestId('case-decide-tab-process')!.click()
    await settle()

    const choice = harness.byTestId('case-process-choice') as HTMLSelectElement

    choice.value = 'platform-health-review'
    choice.dispatchEvent(new Event('change', { bubbles: true }))
    await settle()
  }

  it('draws the start form of the chosen process and starts it with the submitted form entry', async () => {
    await chooseHealth([
      [
        'POST',
        /\/api\/ProcessInstance\/Start$/,
        () => ({ status: 200, body: { instanceId: 9, alreadyStarted: false } }),
      ],
    ])

    expect(harness!.byTestId('template-form')?.textContent).toContain('name="to"')
    expect(
      stub!.calls.find((c) => c.path.endsWith('/CaseWorkflowDisplayExecution/Form'))?.body,
    ).toMatchObject({
      caseId: 9041,
      caseWorkflowFormId: 61,
    })
    ;(harness!.byTestId('case-process-start-button') as HTMLButtonElement).click()
    await settle()

    const body = stub!.calls.find((c) => c.path.endsWith('/Start'))?.body as Record<string, unknown>

    expect(body).toMatchObject({ definitionKey: 'platform-health-review', businessKey: '9041' })
    expect(body.entry).toMatchObject({ caseWorkflowFormId: 61, caseId: 9041 })
  })

  it('shows a refused start form value on the form and not as a toast', async () => {
    await chooseHealth([
      [
        'POST',
        /\/api\/ProcessInstance\/Start$/,
        () => ({ status: 400, body: { errors: { 'Payload.to': ['The to is required.'] } } }),
      ],
    ])
    ;(harness!.byTestId('case-process-start-button') as HTMLButtonElement).click()
    await settle()

    expect(useToastStore(harness!.pinia).items).toEqual([])
  })

  it('refuses to start a process whose start form the case workflow does not have', async () => {
    offered = [{ ...withForm[0], startFormId: null, startFormName: null }]
    harness = await mount([82], [])
    harness.byTestId('case-decide-tab-process')!.click()
    await settle()

    const choice = harness.byTestId('case-process-choice') as HTMLSelectElement

    choice.value = 'platform-health-review'
    choice.dispatchEvent(new Event('change', { bubbles: true }))
    await settle()

    expect(harness.byTestId('case-process-start-form-missing')).not.toBeNull()
    expect((harness.byTestId('case-process-start-button') as HTMLButtonElement).disabled).toBe(true)
  })
})
