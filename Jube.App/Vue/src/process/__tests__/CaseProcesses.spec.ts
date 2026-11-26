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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import CaseProcesses from '../../cases/detail/CaseProcesses.vue'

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
    setup: (props) => () => h('div', { 'data-testid': 'preview-stub', 'data-xml': props.xml }),
  }),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-case-processes-test'], queryFn: () => me() },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const task = {
  taskId: 'a',
  name: 'Ask for the information',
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

function tasksRoute(...tasks: object[]): [string, RegExp, () => { status: number; body: unknown }] {
  return ['GET', /\/api\/ProcessTask$/, () => ({ status: 200, body: tasks })]
}

const instance = {
  instanceId: 5,
  definitionKey: 'review',
  businessKey: '4812',
  startedUser: 'svc',
  hookId: 1,
  createdDate: '2026-11-17T09:00:00Z',
  state: 'ACTIVE',
  endTime: null,
}

const bpmn = `<?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" id="d" targetNamespace="x">
<bpmn:process id="review" name="Review" isExecutable="true">
<bpmn:startEvent id="Start" name="Requested"/>
<bpmn:userTask id="Task_prepare" name="Prepare the file" camunda:candidateGroups="Administrator"/>
<bpmn:userTask id="Task_ask" name="Ask for the information" camunda:candidateGroups="Administrator"><bpmn:documentation>Write to the customer and ask for the missing invoice.</bpmn:documentation></bpmn:userTask>
<bpmn:exclusiveGateway id="Gateway_route" name="Answered?"/>
<bpmn:userTask id="Task_review" name="Review the reply"/>
<bpmn:endEvent id="End_chased" name="Chased"/>
<bpmn:sequenceFlow id="f1" sourceRef="Start" targetRef="Task_prepare"/>
<bpmn:sequenceFlow id="f2" sourceRef="Task_prepare" targetRef="Task_ask"/>
<bpmn:sequenceFlow id="f3" sourceRef="Task_ask" targetRef="Gateway_route"/>
<bpmn:sequenceFlow id="f4" sourceRef="Gateway_route" targetRef="Task_review" name="Answered"/>
<bpmn:sequenceFlow id="f5" sourceRef="Gateway_route" targetRef="End_chased" name="No reply"/>
</bpmn:process>
</bpmn:definitions>`

const detailBody = {
  instance,
  versionNumber: 1,
  diagramXml: bpmn,
  activities: [
    {
      activityId: 'Start',
      name: 'Requested',
      type: 'startEvent',
      cancelled: false,
      startTime: '2026-11-17T09:00:00Z',
      endTime: '2026-11-17T09:00:00Z',
    },
    {
      activityId: 'Task_prepare',
      name: 'Prepare the file',
      type: 'userTask',
      cancelled: false,
      startTime: '2026-11-17T09:00:01Z',
      endTime: '2026-11-17T09:30:00Z',
    },
    {
      activityId: 'Task_ask',
      name: 'Ask for the information',
      type: 'userTask',
      cancelled: false,
      startTime: '2026-11-17T09:30:00Z',
      endTime: null,
    },
  ],
  incidents: [],
  steps: [],
  variables: [],
  engineReachable: true,
}

describe('CaseProcesses', () => {
  it('shows the processes started for the case and asks by its id', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-processes')?.textContent).toContain('review')
    expect(harness.byTestId('case-process-5')).not.toBeNull()
  })

  it('puts the task waiting for the person on this case first, with its instruction, due time and an overdue badge', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([
      tasksRoute(
        {
          ...task,
          description: 'Write to the customer and ask for the missing invoice.',
          dueDate: '2026-11-17T09:00:00Z',
          overdue: true,
        },
        { ...task, taskId: 'b', name: 'Elsewhere', caseId: 1, businessKey: '1' },
      ),
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    const block = harness.byTestId('case-process-next')

    expect(block?.textContent).toContain('Your next step')
    expect(block?.textContent).toContain('Ask for the information')
    expect(harness.byTestId('case-process-description')?.textContent).toContain('missing invoice')
    expect(harness.byTestId('case-process-due')).not.toBeNull()
    expect(harness.byTestId('case-process-overdue')).not.toBeNull()
    expect(block?.textContent).not.toContain('Elsewhere')
  })

  it('shows no instruction line when the task carries no description', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([tasksRoute(task)])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-next')).not.toBeNull()
    expect(harness.byTestId('case-process-description')).toBeNull()
    expect(harness.byTestId('case-process-due')).toBeNull()
  })

  it('carries no action controls on the canvas and points at Decide when it is the person’s step', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83, 82], landlord: false })
    api = stubApi([
      tasksRoute({ ...task, offersOutcome: true, caseWorkflowFormId: 9 }),
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
      [
        'GET',
        /\/api\/ProcessDefinition$/,
        () => ({
          status: 200,
          body: [
            {
              id: 1,
              definitionKey: 'a',
              kind: 1,
              name: 'A',
              latestVersionNumber: 1,
              latestStatus: 3,
              approvedVersionNumber: 1,
              createdUser: 'a',
            },
          ],
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-do-from-decide')?.textContent).toContain('Decide')
    expect(harness.root.querySelectorAll('form, input, select, textarea')).toHaveLength(0)
    expect(
      Array.from(
        harness.root.querySelectorAll('button:not([data-testid="case-processes-refresh"])'),
      ).every((button) => button.hasAttribute('aria-expanded')),
    ).toBe(true)
    expect(harness.byTestId('case-process-start')).toBeNull()
  })

  it('does not point at Decide for a task held by someone else', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([tasksRoute({ ...task, assignee: 'sam' })])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-held')).not.toBeNull()
    expect(harness.byTestId('case-process-do-from-decide')).toBeNull()
  })

  it('lists further tasks of the case as plain text under the first', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [83], landlord: false })
    api = stubApi([tasksRoute(task, { ...task, taskId: 'c', name: 'Second job' })])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-more-c')?.tagName).toBe('LI')
    expect(harness.byTestId('case-process-more-c')?.textContent).toContain('Second job')
  })

  it('names who the case is waiting for from the search data when nothing waits for this person', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })

    const since = new Date(Date.now() - 3 * 3_600_000).toISOString()

    api = stubApi([
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
      [
        'POST',
        /\/api\/ProcessSearch$/,
        () => ({
          status: 200,
          body: {
            rows: [
              {
                instanceId: 5,
                definitionKey: 'review',
                definitionName: null,
                businessKey: '4812',
                caseId: 4812,
                caseKeyValue: 'PRC-1',
                stateId: 1,
                stepName: 'Review the reply',
                waitingOnKindId: 1,
                waitingOnName: 'Reviewer',
                waitingSince: since,
                dueDate: null,
                overdue: true,
                hasIncident: false,
                startedUser: 'svc',
                createdDate: since,
                endedDate: null,
                outcome: null,
                mirroredDate: null,
              },
            ],
            total: 1,
            nextCursor: null,
            byState: [],
            byDefinition: [],
            byStep: [],
          },
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    const text = harness.byTestId('case-process-summary-5')?.textContent ?? ''

    expect(text).toContain('Waiting for the Reviewer role: Review the reply, for 3 hours')
    expect(harness.byTestId('case-process-card-5')?.textContent).toContain('Overdue')
    expect(api.calls.find((c) => c.path.startsWith('/api/ProcessSearch'))?.body).toMatchObject({
      businessKey: '4812',
      state: 'running',
    })
  })

  it('names a person, a timer and a reply as what the case is waiting for', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })

    const row = (kind: number, name: string | null) => ({
      instanceId: kind,
      definitionKey: 'review',
      definitionName: null,
      businessKey: '4812',
      caseId: 4812,
      caseKeyValue: null,
      stateId: 1,
      stepName: null,
      waitingOnKindId: kind,
      waitingOnName: name,
      waitingSince: null,
      dueDate: null,
      overdue: false,
      hasIncident: false,
      startedUser: 'svc',
      createdDate: '2026-11-17T09:00:00Z',
      endedDate: null,
      outcome: null,
      mirroredDate: null,
    })

    api = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Search$/,
        () => ({ status: 200, body: [2, 3, 4].map((id) => ({ ...instance, instanceId: id })) }),
      ],
      [
        'POST',
        /\/api\/ProcessSearch$/,
        () => ({
          status: 200,
          body: {
            rows: [row(2, 'Sam'), row(3, null), row(4, null)],
            total: 3,
            nextCursor: null,
            byState: [],
            byDefinition: [],
            byStep: [],
          },
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })
    harness.byTestId('case-process-group-toggle-review')?.click()
    await harness.settle()

    expect(harness.byTestId('case-process-summary-2')?.textContent).toContain('Waiting for Sam')
    expect(harness.byTestId('case-process-summary-3')?.textContent).toContain('Waiting for a timer')
    expect(harness.byTestId('case-process-summary-4')?.textContent).toContain('Waiting for a reply')
    expect(harness.byTestId('case-process-reply-hint-4')?.textContent).toContain(
      'Add a note to the case',
    )
    expect(harness.byTestId('case-process-reply-hint-2')).toBeNull()
    expect(harness.byTestId('case-process-reply-hint-3')).toBeNull()
  })

  it('shows the display name of a process and falls back to its key when the backend sends none', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Search$/,
        () => ({
          status: 200,
          body: [
            { ...instance, definitionName: 'Approve a change' },
            { ...instance, instanceId: 6, definitionKey: 'bare-key' },
          ],
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-5')?.textContent).toContain('Approve a change')
    expect(harness.byTestId('case-process-6')?.textContent).toContain('bare-key')
  })

  it('shows an active process as one compact card and keeps its steps closed when a next step is waiting', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82, 83], landlord: false })
    api = stubApi([
      tasksRoute(task),
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-active')?.querySelectorAll('li')).toHaveLength(1)
    expect(harness.byTestId('case-process-5')?.getAttribute('aria-expanded')).toBe('false')
    expect(harness.byTestId('case-process-body-5')).toBeNull()
    expect(api.calls.some((c) => /\/api\/ProcessInstance\/5$/.test(c.path))).toBe(false)
  })

  it('opens the only active process in place when nothing waits for this person and shows where it is up to', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
      ['GET', /\/api\/ProcessInstance\/5$/, () => ({ status: 200, body: detailBody })],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    const names = Array.from(
      harness.byTestId('case-process-path')?.querySelectorAll('li[data-state]') ?? [],
    ).map((li) => `${li.getAttribute('data-state')}:${li.getAttribute('data-testid')}`)

    expect(names).toEqual([
      'done:case-process-step-Task_prepare',
      'current:case-process-step-Task_ask',
      'next:case-process-step-Gateway_route',
    ])
    expect(harness.byTestId('case-process-branches-Gateway_route')?.textContent).toContain(
      'Answered: goes to Review the reply',
    )
  })

  it('shows what the process author wrote for the current step and mutes the generic sentence when nothing was written', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
      ['GET', /\/api\/ProcessInstance\/5$/, () => ({ status: 200, body: detailBody })],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    const current = harness.byTestId('case-process-step-explanation-Task_ask')

    expect(current?.textContent).toContain('Write to the customer and ask for the missing invoice.')
    expect(current?.textContent).not.toContain('A person does this step.')
    expect(harness.byTestId('case-process-step-fallback')).toBeNull()

    harness.byTestId('case-process-step-button-Task_prepare')?.click()
    await harness.settle()

    const fallback = harness
      .byTestId('case-process-step-explanation-Task_prepare')
      ?.querySelector('[data-testid="case-process-step-fallback"]')

    expect(fallback?.textContent).toContain('A person does this step.')
    expect(fallback?.className).toContain('text-base-content/60')
  })

  it('opens a card in place without leaving the case, and the full page link opens a new tab', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82, 83], landlord: false })
    api = stubApi([
      tasksRoute(task),
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
      ['GET', /\/api\/ProcessInstance\/5$/, () => ({ status: 200, body: detailBody })],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    const before = window.location.href

    harness.byTestId('case-process-5')?.click()
    await harness.settle()

    expect(harness.byTestId('case-process-body-5')).not.toBeNull()
    expect(window.location.href).toBe(before)
    expect(harness.byTestId('case-process-5')?.tagName).toBe('BUTTON')
    expect(harness.byTestId('case-process-open-5')?.getAttribute('target')).toBe('_blank')
    expect(harness.byTestId('case-process-open-5')?.textContent).toContain(
      'Open the full process page',
    )
  })

  it('keeps the diagram behind a Show diagram button', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
      ['GET', /\/api\/ProcessInstance\/5$/, () => ({ status: 200, body: detailBody })],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('preview-stub')).toBeNull()

    harness.byTestId('case-process-diagram-toggle-5')?.click()
    await harness.settle()

    expect(harness.byTestId('case-process-diagram')).not.toBeNull()
    expect(harness.byTestId('preview-stub')?.getAttribute('data-xml')).toBe(bpmn)

    harness.byTestId('case-process-diagram-toggle-5')?.click()
    await harness.settle()

    expect(harness.byTestId('preview-stub')).toBeNull()
  })

  it('collapses finished and stopped processes under one earlier line that expands in place', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })

    const ended = new Date(Date.now() - 3 * 86_400_000).toISOString()

    api = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Search$/,
        () => ({
          status: 200,
          body: [
            {
              ...instance,
              instanceId: 6,
              definitionName: 'Escalate on breach',
              state: 'COMPLETED',
              endTime: ended,
            },
            {
              ...instance,
              instanceId: 7,
              definitionName: 'Triage a new case',
              state: 'EXTERNALLY_TERMINATED',
              endTime: ended,
            },
            { ...instance, definitionName: 'Approve a change' },
          ],
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-active')?.textContent).toContain('Approve a change')
    expect(harness.byTestId('case-process-active')?.textContent).not.toContain('Escalate on breach')
    expect(harness.byTestId('case-process-earlier-toggle')?.textContent).toContain(
      'Earlier processes (2)',
    )
    expect(harness.byTestId('case-process-earlier-list')).toBeNull()

    harness.byTestId('case-process-earlier-toggle')?.click()
    await harness.settle()

    const list = harness.byTestId('case-process-earlier-list')?.textContent ?? ''

    expect(list).toContain('Escalate on breach')
    expect(list).toContain('Triage a new case')
    expect(list).toContain('Stopped by a person, 3 days ago')
    expect(list).not.toContain('2026-')
    expect(harness.byTestId('case-process-earlier-toggle')?.textContent).toContain(
      'Hide earlier processes (2)',
    )
  })

  it('looks for the next step every few seconds while a process waits for a reply from outside', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82, 83], landlord: false })

    let taskCalls = 0

    api = stubApi([
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
      [
        'GET',
        /\/api\/ProcessTask$/,
        () => {
          taskCalls++

          return { status: 200, body: [] }
        },
      ],
      [
        'POST',
        /\/api\/ProcessSearch$/,
        () => ({
          status: 200,
          body: {
            rows: [
              {
                instanceId: 5,
                definitionKey: 'review',
                definitionName: null,
                businessKey: '4812',
                caseId: 4812,
                caseKeyValue: 'PRC-1',
                stateId: 1,
                stepName: 'Reply received',
                waitingOnKindId: 4,
                waitingOnName: null,
                waitingSince: null,
                dueDate: null,
                overdue: false,
                hasIncident: false,
                startedUser: 'svc',
                createdDate: '2026-11-17T09:00:00Z',
                endedDate: null,
                outcome: null,
                mirroredDate: null,
              },
            ],
            total: 1,
            nextCursor: null,
            byState: [],
            byDefinition: [],
            byStep: [],
          },
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    const before = taskCalls

    await new Promise((resolve) => setTimeout(resolve, 4600))
    await harness.settle()

    expect(taskCalls).toBeGreaterThan(before)
  })

  it('shows the process behind a pending decision as one line pointing at Decide, not as a card, and keeps the other processes as cards', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Search$/,
        () => ({
          status: 200,
          body: [instance, { ...instance, instanceId: 6, definitionKey: 'other' }],
        }),
      ],
      [
        'POST',
        /\/api\/CaseDecisionRequest\/Search$/,
        () => ({
          status: 200,
          body: [{ id: 9, caseId: 4812, kind: 1, state: 1, requester: 'x', processInstanceId: 5 }],
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-decided-5')?.textContent).toContain(
      'is the decision waiting in Decide',
    )
    expect(harness.byTestId('case-process-go-decide')).not.toBeNull()
    expect(harness.byTestId('case-process-card-5')).toBeNull()
    expect(harness.byTestId('case-process-card-6')).not.toBeNull()
  })

  it('folds several running processes of the same kind into one line with a count that opens in place', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Search$/,
        () => ({
          status: 200,
          body: [
            instance,
            { ...instance, instanceId: 8 },
            { ...instance, instanceId: 9, definitionKey: 'other' },
          ],
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-group-toggle-review')?.textContent).toContain('2 running')
    expect(harness.byTestId('case-process-card-5')).toBeNull()
    expect(harness.byTestId('case-process-card-9')).not.toBeNull()
    expect(harness.byTestId('case-process-group-toggle-other')).toBeNull()

    harness.byTestId('case-process-group-toggle-review')?.click()
    await harness.settle()

    expect(harness.byTestId('case-process-card-5')).not.toBeNull()
    expect(harness.byTestId('case-process-card-8')).not.toBeNull()
  })

  it('shows the decisions a process made inside its own opened card instead of in the case log', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })

    const made = {
      id: 1,
      caseId: 4812,
      processInstanceId: 5,
      stepKey: 'route',
      decisionKey: 'review_routing',
      definitionVersion: 2,
      inputs: [],
      outputs: [],
      matchedRuleIds: ['r1'],
      evaluatedUser: null,
      evaluatedDate: '2026-11-19T09:00:00Z',
      engineHistoryOutstanding: false,
    }

    api = stubApi([
      ['POST', /\/api\/ProcessInstance\/Search$/, () => ({ status: 200, body: [instance] })],
      ['GET', /\/api\/ProcessInstance\/5$/, () => ({ status: 200, body: detailBody })],
      ['POST', /\/api\/ProcessDecisionLog\/Search$/, () => ({ status: 200, body: [made] })],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-body-5')?.textContent).toContain('review_routing')
    expect(harness.byTestId('case-process-body-5')?.textContent).toContain(
      'Decisions this process made',
    )
  })

  it('shows no active list when every process has finished', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Search$/,
        () => ({
          status: 200,
          body: [{ ...instance, state: 'COMPLETED', endTime: '2026-11-17T10:00:00Z' }],
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-process-active')).toBeNull()
    expect(harness.byTestId('case-process-earlier-toggle')?.textContent).toContain(
      'Earlier processes (1)',
    )
  })

  it('says the first step is being prepared for a process the search copy has not caught up with yet', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessInstance\/Search$/,
        () => ({ status: 200, body: [instance, { ...instance, instanceId: 8 }] }),
      ],
    ])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })
    harness.byTestId('case-process-group-toggle-review')?.click()
    await harness.settle()

    expect(harness.byTestId('case-process-summary-5')?.textContent).toContain(
      'Started, preparing the first step',
    )
    expect(harness.byTestId('case-process-body-5')).toBeNull()
  })

  it('renders nothing when the case has no process', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([['GET', /\/api\/ProcessInstance/, () => ({ status: 200, body: [] })]])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-processes')).toBeNull()
  })

  it('asks for nothing and renders nothing without the permission', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [1], landlord: false })
    api = stubApi([['GET', /\/api\/ProcessInstance/, () => ({ status: 200, body: [instance] })]])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-processes')).toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessInstance'))).toEqual([])
  })

  it('survives a user record that carries no permissions', async () => {
    me.mockResolvedValue([])
    api = stubApi([])
    harness = await mountWith(CaseProcesses, { caseId: 4812 })

    expect(harness.byTestId('case-processes')).toBeNull()
  })
})
