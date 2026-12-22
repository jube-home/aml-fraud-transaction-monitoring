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
import { defineComponent, h } from 'vue'
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ProcessTasksPage from '../ProcessTasksPage.vue'
import { needsForm, submissionFor, type ProcessTask } from '../taskApi'
import { useConfirmStore } from '../../stores/confirm'

const me = vi.fn()

const pushed = vi.hoisted(() => [] as unknown[])

vi.mock('vue-router', () => ({
  onBeforeRouteLeave: () => undefined,
  onBeforeRouteUpdate: () => undefined,
  useRouter: () => ({
    push: (to: unknown) => {
      pushed.push(to)

      return Promise.resolve()
    },
    resolve: (to: unknown) => ({ href: `#${JSON.stringify(to)}` }),
  }),
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (_props, { slots }) =>
      () =>
        h('a', slots.default?.()),
  }),
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `task-${action}-${row.taskId}`,
  ),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-tasks-test'], queryFn: () => me() },
}))

vi.mock('../BpmnPreview.vue', () => ({
  default: defineComponent({
    props: { xml: { type: String, default: '' }, markers: { type: Object, default: undefined } },
    setup: (props) => () =>
      h('div', { 'data-testid': 'preview-stub', 'data-markers': JSON.stringify(props.markers) }),
  }),
}))

vi.mock('../../datasource/TemplateForm.vue', () => ({
  default: defineComponent({
    props: { html: { type: String, default: '' }, errors: { type: Object, default: () => ({}) } },
    setup: (props) => () =>
      h(
        'div',
        { 'data-testid': 'template-form', 'data-errors': JSON.stringify(props.errors) },
        props.html,
      ),
  }),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  pushed.length = 0
  vi.clearAllMocks()
})

const formTask: ProcessTask = {
  taskId: 't-form',
  name: 'Review the case',
  created: '2026-11-17T09:00:00Z',
  instanceId: 3,
  definitionKey: 'review',
  businessKey: '42',
  caseId: 42,
  caseKey: 'AccountId',
  caseKeyValue: 'A-1',
  caseWorkflowFormId: 9,
  formName: 'Review form',
  assignee: null,
  claimedByMe: false,
  decisionRequestId: null,
  decisionKind: null,
  dueDate: null,
  overdue: false,
  offersOutcome: false,
  subject: null,
}

const plainTask: ProcessTask = {
  ...formTask,
  taskId: 't-plain',
  name: 'Acknowledge',
  caseId: null,
  caseWorkflowFormId: null,
  formName: null,
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

const diagramRoute: StubRoute = [
  'GET',
  /\/Diagram$/,
  () => ({
    status: 200,
    body: { diagramXml: '<x/>', versionNumber: 2, activityId: 'Task_review' },
  }),
]

describe('ProcessTasksPage', () => {
  it('denies someone without permission 83 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([])
    harness = await mountWith(ProcessTasksPage, {})

    expect(harness.byTestId('tasks-denied')).not.toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessTask'))).toEqual([])
  })

  it('lists the tasks and says so when none are waiting', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [formTask] })]])
    harness = await mountWith(ProcessTasksPage, {})

    expect(harness.byTestId('tasks-table')?.textContent).toContain('Review the case')

    harness.unmount()
    api.restore()
    api = stubApi([['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [] })]])
    harness = await mountWith(ProcessTasksPage, {})

    expect(harness.byTestId('tasks-empty')).not.toBeNull()
  })

  it('makes the case the primary action of a task with a case, named by the task and the case key', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessTask$/,
        () => ({
          status: 200,
          body: [
            { ...formTask, name: 'Ask for the information', caseKeyValue: 'PRC-CLOSE-3' },
            plainTask,
          ],
        }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})

    expect(harness.byTestId('task-case-t-form')?.textContent?.trim()).toBe(
      'Ask for the information on PRC-CLOSE-3',
    )
    expect(harness.byTestId('task-case-t-plain')).toBeNull()

    await click('task-case-t-form')

    expect(pushed.at(-1)).toEqual({ name: 'caseDetail', params: { caseId: 42 } })
    expect(harness.byTestId('tasks-table')?.textContent).toContain('Acknowledge')
  })

  it('shows the display name of the process and falls back to its key', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessTask$/,
        () => ({
          status: 200,
          body: [
            { ...formTask, definitionName: 'Approve a change' },
            { ...plainTask, definitionKey: 'bare-key' },
          ],
        }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})

    const table = harness.byTestId('tasks-table')?.textContent ?? ''

    expect(table).toContain('Approve a change')
    expect(table).toContain('bare-key')
  })

  it('shows who holds a task and lets someone claim an unclaimed one and release it', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    const claimed = { ...formTask, assignee: 'x', claimedByMe: true }

    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [formTask] })],
      diagramRoute,
      ['POST', /\/api\/ProcessTask\/t-form\/Claim$/, () => ({ status: 200, body: claimed })],
      ['POST', /\/api\/ProcessTask\/t-form\/Release$/, () => ({ status: 200, body: formTask })],
      [
        'POST',
        /\/CaseWorkflowDisplayExecution\/Form$/,
        () => ({ status: 200, body: { html: '<input/>', visibleFields: [], fields: [] } }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-form')

    expect(harness.byTestId('task-holder')?.textContent).toContain('Unclaimed')

    await click('task-claim')

    expect(api.calls.some((c) => c.method === 'POST' && c.path.endsWith('/t-form/Claim'))).toBe(
      true,
    )
    expect(harness.byTestId('task-holder')?.textContent).toContain('You hold this task')
    expect(harness.byTestId('task-release')).not.toBeNull()

    await click('task-release')

    expect(api.calls.some((c) => c.method === 'POST' && c.path.endsWith('/t-form/Release'))).toBe(
      true,
    )
    expect(harness.byTestId('task-claim')).not.toBeNull()
  })

  it('keeps the task someone moved to when an earlier claim answers late', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    const claimed = { ...formTask, assignee: 'x', claimedByMe: true }

    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [formTask, plainTask] })],
      diagramRoute,
      ['POST', /\/api\/ProcessTask\/t-form\/Claim$/, () => ({ status: 200, body: claimed })],
      [
        'POST',
        /\/CaseWorkflowDisplayExecution\/Form$/,
        () => ({ status: 200, body: { html: '<input/>', visibleFields: [], fields: [] } }),
      ],
    ])

    const stubbed = globalThis.fetch
    let answer: (() => void) | undefined

    globalThis.fetch = ((input: RequestInfo | URL, init?: RequestInit) =>
      String(input).endsWith('/t-form/Claim')
        ? new Promise<Response>((resolve) => {
            answer = () => resolve(stubbed(input, init))
          })
        : stubbed(input, init)) as typeof fetch

    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-form')
    await click('task-claim')
    await click('task-open-t-plain')

    answer!()
    await harness.settle()

    expect(harness.byTestId('task-panel')?.textContent).toContain('Acknowledge')
    expect(harness.byTestId('task-holder')?.textContent).toContain('Unclaimed')
  })

  it('will not offer completion of a task someone else holds', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessTask$/,
        () => ({ status: 200, body: [{ ...plainTask, assignee: 'sam', claimedByMe: false }] }),
      ],
      diagramRoute,
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-plain')

    expect(harness.byTestId('task-holder')?.textContent).toContain('sam holds this task')
    expect((harness.byTestId('task-complete') as HTMLButtonElement).disabled).toBe(true)
  })

  it('draws the case form for a form task and submits it as the case form entry', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [formTask] })],
      [
        'POST',
        /\/CaseWorkflowDisplayExecution\/Form$/,
        () => ({ status: 200, body: { html: '<input/>', visibleFields: [], fields: [] } }),
      ],
      [
        'POST',
        /\/api\/ProcessTask\/t-form\/Complete$/,
        () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: 5 } }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-form')

    expect(harness.byTestId('template-form')).not.toBeNull()

    await click('task-submit')

    const call = api.calls.find((c) => c.path.endsWith('/t-form/Complete'))

    expect((call?.body as { entry: unknown }).entry).toMatchObject({
      caseWorkflowFormId: 9,
      caseId: 42,
      caseKey: 'AccountId',
      caseKeyValue: 'A-1',
    })
    expect(harness.byTestId('task-panel')).toBeNull()
  })

  it('starts the actions of a task afresh when another task is opened so nothing typed carries over', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    const second: ProcessTask = { ...formTask, taskId: 't-form-2', name: 'Review the other case' }

    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [formTask, second] })],
      [
        'POST',
        /\/CaseWorkflowDisplayExecution\/Form$/,
        () => ({ status: 200, body: { html: '<input/>', visibleFields: [], fields: [] } }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-form')

    const first = harness.byTestId('template-form')

    expect(first).not.toBeNull()

    await click('task-open-t-form-2')

    const next = harness.byTestId('template-form')

    expect(next).not.toBeNull()
    expect(next).not.toBe(first)
  })

  it('completes a task with no form without a submission', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [plainTask] })],
      diagramRoute,
      [
        'POST',
        /\/api\/ProcessTask\/t-plain\/Complete$/,
        () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-plain')

    expect(harness.byTestId('task-form')).toBeNull()
    expect(
      JSON.parse(harness.byTestId('preview-stub')?.getAttribute('data-markers') ?? '{}').active,
    ).toEqual(['Task_review'])

    await click('task-complete')

    expect(api.calls.find((c) => c.path.endsWith('/t-plain/Complete'))?.body).toEqual({
      entry: null,
      outcome: null,
      reason: null,
    })
  })

  it('offers a task of a decision request approve and reject with a reason and sends the outcome', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })

    const decisionTask: ProcessTask = {
      ...plainTask,
      taskId: 't-decide',
      caseId: 42,
      decisionRequestId: 7,
      decisionKind: 1,
      offersOutcome: true,
    }

    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [decisionTask] })],
      diagramRoute,
      [
        'POST',
        /\/api\/ProcessTask\/t-decide\/Complete$/,
        () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-decide')

    expect(harness.byTestId('task-complete')).toBeNull()
    expect(harness.byTestId('task-decision')).not.toBeNull()

    const reason = harness.byTestId('task-reason') as HTMLInputElement

    reason.value = '  Needs the invoice  '
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    await click('task-reject')

    expect(api.calls.find((c) => c.path.endsWith('/t-decide/Complete'))?.body).toEqual({
      entry: null,
      outcome: 'reject',
      reason: 'Needs the invoice',
    })
  })

  it('approves a decision with no reason and says nothing about one', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })

    const decisionTask: ProcessTask = {
      ...plainTask,
      taskId: 't-ok',
      caseId: 42,
      decisionRequestId: 7,
      decisionKind: 2,
      offersOutcome: true,
    }

    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [decisionTask] })],
      diagramRoute,
      [
        'POST',
        /\/api\/ProcessTask\/t-ok\/Complete$/,
        () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-ok')
    await click('task-approve')

    expect(api.calls.find((c) => c.path.endsWith('/t-ok/Complete'))?.body).toEqual({
      entry: null,
      outcome: 'approve',
      reason: null,
    })
  })

  it('offers approve and reject on the approval of a change and names the change', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })

    const approvalTask: ProcessTask = {
      ...plainTask,
      taskId: 't-approval',
      businessKey: 'approval:7:3:1',
      offersOutcome: true,
      subject: 'EntityAnalysisModelRequestXPath: amount version 1',
    }

    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [approvalTask] })],
      diagramRoute,
      [
        'POST',
        /\/api\/ProcessTask\/t-approval\/Complete$/,
        () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})

    expect(harness.byTestId('tasks-table')?.textContent).toContain('amount version 1')

    await click('task-open-t-approval')

    expect(harness.byTestId('task-approval-subject')).not.toBeNull()

    await click('task-approve')

    expect(api.calls.find((c) => c.path.endsWith('/t-approval/Complete'))?.body).toEqual({
      entry: null,
      outcome: 'approve',
      reason: null,
    })
  })

  it('marks an overdue task and lets someone with permission 84 hand it on with a reason', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83, 84], landlord: false })

    const lateTask: ProcessTask = {
      ...plainTask,
      taskId: 't-late',
      dueDate: '2026-11-17T09:00:00Z',
      overdue: true,
    }

    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [lateTask] })],
      diagramRoute,
      ['POST', /\/api\/ProcessTask\/t-late\/Reassign$/, () => ({ status: 200, body: lateTask })],
    ])
    harness = await mountWith(ProcessTasksPage, {})

    expect(harness.byTestId('task-due-t-late')).not.toBeNull()

    await click('task-open-t-late')

    const user = harness.byTestId('task-reassign-user') as HTMLInputElement
    const reason = harness.byTestId('task-reassign-reason') as HTMLInputElement

    user.value = ' colleague '
    user.dispatchEvent(new Event('input', { bubbles: true }))
    reason.value = 'On leave'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    await click('task-reassign-submit')

    expect(api.calls.find((c) => c.path.endsWith('/t-late/Reassign'))?.body).toEqual({
      user: 'colleague',
      reason: 'On leave',
    })
  })

  it('offers no reassign without permission 84', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })

    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [plainTask] })],
      diagramRoute,
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-plain')

    expect(harness.byTestId('task-reassign')).toBeNull()
  })

  it('shows the validators field errors on the form and keeps the task open', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: [formTask] })],
      [
        'POST',
        /\/CaseWorkflowDisplayExecution\/Form$/,
        () => ({ status: 200, body: { html: '<input/>', visibleFields: [], fields: [] } }),
      ],
      [
        'POST',
        /\/api\/ProcessTask\/t-form\/Complete$/,
        () => ({ status: 400, body: { errors: { 'Payload.note': ['A note is required.'] } } }),
      ],
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-form')
    await click('task-submit')

    expect(harness.byTestId('task-panel')).not.toBeNull()
    expect(harness.byTestId('template-form')?.getAttribute('data-errors')).toContain(
      'A note is required.',
    )
  })
})

describe('task helpers', () => {
  it('needs a form only when both the case and the form are known', () => {
    expect(needsForm(formTask)).toBe(true)
    expect(needsForm(plainTask)).toBe(false)
    expect(needsForm({ ...formTask, caseId: null })).toBe(false)
  })

  it('builds the case form submission from the task and sends none for a plain task', () => {
    expect(submissionFor(formTask, { note: 'ok' })).toEqual({
      caseWorkflowFormId: 9,
      caseId: 42,
      caseKey: 'AccountId',
      caseKeyValue: 'A-1',
      payload: { note: 'ok' },
    })
    expect(submissionFor(plainTask, {})).toBeNull()
  })
})

function unloadBlocked(): boolean {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

describe('ProcessTasksPage unsaved input', () => {
  const second: ProcessTask = { ...plainTask, taskId: 't-second', name: 'Second' }

  async function open(): Promise<void> {
    me.mockResolvedValue({ userName: 'x', permissions: [83, 84], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessTask$/,
        () => ({ status: 200, body: [{ ...plainTask, offersOutcome: true }, second] }),
      ],
      diagramRoute,
    ])
    harness = await mountWith(ProcessTasksPage, {})
    await click('task-open-t-plain')

    const reason = harness.byTestId('task-reason') as HTMLInputElement

    reason.value = 'Half typed'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
  }

  it('asks before another task replaces a typed reason', async () => {
    await open()

    const confirm = useConfirmStore(harness!.pinia)

    expect(unloadBlocked()).toBe(true)

    await click('task-open-t-second')
    confirm.answer(false)
    await harness!.settle()

    expect((harness!.byTestId('task-reason') as HTMLInputElement).value).toBe('Half typed')

    await click('task-open-t-second')
    confirm.answer(true)
    await harness!.settle()

    expect(harness!.byTestId('task-panel')?.textContent).toContain('Second')
    expect(unloadBlocked()).toBe(false)
  })

  it('asks before Cancel closes a typed reason', async () => {
    await open()

    const confirm = useConfirmStore(harness!.pinia)
    const cancel = (): HTMLButtonElement =>
      [...harness!.root.querySelectorAll('button')].find(
        (button) => button.textContent?.trim() === 'Cancel',
      )!

    cancel().click()
    await harness!.settle()
    confirm.answer(false)
    await harness!.settle()

    expect(harness!.byTestId('task-panel')).not.toBeNull()

    cancel().click()
    await harness!.settle()
    confirm.answer(true)
    await harness!.settle()

    expect(harness!.byTestId('task-panel')).toBeNull()
  })
})
