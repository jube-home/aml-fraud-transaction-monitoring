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

import {afterEach, describe, expect, it, vi} from 'vitest'
import {defineComponent, h} from 'vue'
import {mountWith, stubApi, type Harness} from '../../cases/checklist/__tests__/support'
import CaseProcesses from '../../cases/detail/CaseProcesses.vue'

const me = vi.fn()

vi.mock('vue-router', () => ({
  RouterLink: defineComponent({
    props: {to: {type: [Object, String], default: ''}},
    setup: (_props, {slots}) => () => h('a', slots.default?.()),
  }),
}))

vi.mock('../../process/BpmnPreview.vue', () => ({
  default: defineComponent({
    props: {xml: {type: String, default: ''}, markers: {type: Object, default: undefined}},
    setup: (props) => () => h('div', {'data-testid': 'preview-stub', 'data-xml': props.xml}),
  }),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: {queryKey: ['me-case-processes-test'], queryFn: () => me()},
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

function tasksRoute(...tasks: object[]): [string, RegExp, () => {status: number; body: unknown}] {
  return ['GET', /\/api\/ProcessTask$/, () => ({status: 200, body: tasks})]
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

describe('CaseProcesses', () => {
  it('shows the processes started for the case and asks by its id', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})
    api = stubApi([['GET', /\/api\/ProcessInstance\?businessKey=4812$/, () => ({status: 200, body: [instance]})]])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-processes')?.textContent).toContain('review')
    expect(harness.byTestId('case-process-5')).not.toBeNull()
  })

  it('puts the task waiting for the person on this case first, with its instruction, due time and an overdue badge', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [83], landlord: false})
    api = stubApi([
      tasksRoute(
        {...task, description: 'Write to the customer and ask for the missing invoice.', dueDate: '2026-11-17T09:00:00Z', overdue: true},
        {...task, taskId: 'b', name: 'Elsewhere', caseId: 1, businessKey: '1'},
      ),
    ])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    const block = harness.byTestId('case-process-next')

    expect(block?.textContent).toContain('Your next step')
    expect(block?.textContent).toContain('Ask for the information')
    expect(harness.byTestId('case-process-description')?.textContent).toContain('missing invoice')
    expect(harness.byTestId('case-process-due')).not.toBeNull()
    expect(harness.byTestId('case-process-overdue')).not.toBeNull()
    expect(block?.textContent).not.toContain('Elsewhere')
  })

  it('shows no instruction line when the task carries no description', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [83], landlord: false})
    api = stubApi([tasksRoute(task)])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-process-next')).not.toBeNull()
    expect(harness.byTestId('case-process-description')).toBeNull()
    expect(harness.byTestId('case-process-due')).toBeNull()
  })

  it('carries no action controls on the canvas and points at Decide when it is the person’s step', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [83, 82], landlord: false})
    api = stubApi([
      tasksRoute({...task, offersOutcome: true, caseWorkflowFormId: 9}),
      ['GET', /\/api\/ProcessInstance\?businessKey=4812$/, () => ({status: 200, body: [instance]})],
      ['GET', /\/api\/ProcessDefinition$/, () => ({status: 200, body: [{id: 1, definitionKey: 'a', kind: 1, name: 'A', latestVersionNumber: 1, latestStatus: 3, approvedVersionNumber: 1, createdUser: 'a'}]})],
    ])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-process-do-from-decide')?.textContent).toContain('Decide')
    expect(harness.root.querySelectorAll('button, form, input, select, textarea')).toHaveLength(0)
    expect(harness.byTestId('case-process-start')).toBeNull()
  })

  it('does not point at Decide for a task held by someone else', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [83], landlord: false})
    api = stubApi([tasksRoute({...task, assignee: 'sam'})])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-process-held')).not.toBeNull()
    expect(harness.byTestId('case-process-do-from-decide')).toBeNull()
  })

  it('lists further tasks of the case as plain text under the first', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [83], landlord: false})
    api = stubApi([tasksRoute(task, {...task, taskId: 'c', name: 'Second job'})])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-process-more-c')?.tagName).toBe('LI')
    expect(harness.byTestId('case-process-more-c')?.textContent).toContain('Second job')
  })

  it('names who the case is waiting for from the search data when nothing waits for this person', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})

    const since = new Date(Date.now() - 3 * 3_600_000).toISOString()

    api = stubApi([
      ['GET', /\/api\/ProcessInstance\?businessKey=4812$/, () => ({status: 200, body: [instance]})],
      [
        'GET',
        /\/api\/ProcessSearch\?/,
        () => ({
          status: 200,
          body: {
            rows: [
              {instanceId: 5, definitionKey: 'review', definitionName: null, businessKey: '4812', caseId: 4812,
                caseKeyValue: 'PRC-1', state: 'RUNNING', stepName: 'Review the reply', waitingOnKind: 1,
                waitingOnName: 'Reviewer', waitingSince: since, dueDate: null, overdue: true, hasIncident: false,
                startedUser: 'svc', createdDate: since, endedDate: null, outcome: null, mirroredDate: null},
            ],
            total: 1, nextCursor: null, byState: [], byDefinition: [], byStep: [],
          },
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    const text = harness.byTestId('case-process-waiting-on')?.textContent ?? ''

    expect(text).toContain('Waiting for the Reviewer role: Review the reply, for 3 hours')
    expect(text).toContain('Overdue')
    expect(harness.byTestId('case-process-others')).toBeNull()
    expect(api.calls.find((c) => c.path.startsWith('/api/ProcessSearch'))?.path).toContain('businessKey=4812')
    expect(api.calls.find((c) => c.path.startsWith('/api/ProcessSearch'))?.path).toContain('state=running')
  })

  it('names a person, a timer and a reply as what the case is waiting for', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})

    const row = (kind: number, name: string | null) => ({
      instanceId: kind, definitionKey: 'review', definitionName: null, businessKey: '4812', caseId: 4812,
      caseKeyValue: null, state: 'RUNNING', stepName: null, waitingOnKind: kind, waitingOnName: name,
      waitingSince: null, dueDate: null, overdue: false, hasIncident: false, startedUser: 'svc',
      createdDate: '2026-11-17T09:00:00Z', endedDate: null, outcome: null, mirroredDate: null,
    })

    api = stubApi([
      ['GET', /\/api\/ProcessInstance\?businessKey=4812$/, () => ({status: 200, body: [instance]})],
      [
        'GET',
        /\/api\/ProcessSearch\?/,
        () => ({status: 200, body: {rows: [row(2, 'Sam'), row(3, null), row(4, null)], total: 3, nextCursor: null, byState: [], byDefinition: [], byStep: []}}),
      ],
    ])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    const text = harness.byTestId('case-process-waiting-on')?.textContent ?? ''

    expect(text).toContain('Waiting for Sam')
    expect(text).toContain('Waiting for a timer')
    expect(text).toContain('Waiting for a reply')
  })

  it('shows the display name of a process and falls back to its key when the backend sends none', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessInstance\?businessKey=4812$/,
        () => ({
          status: 200,
          body: [{...instance, definitionName: 'Approve a change'}, {...instance, instanceId: 6, definitionKey: 'bare-key'}],
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-process-5')?.textContent).toContain('Approve a change')
    expect(harness.byTestId('case-process-6')?.textContent).toContain('bare-key')
  })

  it('draws the diagram of the running process under the case with the step it is at', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\?businessKey=4812$/, () => ({status: 200, body: [instance]})],
      [
        'GET',
        /\/api\/ProcessInstance\/5$/,
        () => ({
          status: 200,
          body: {
            instance,
            versionNumber: 2,
            diagramXml: '<definitions/>',
            activities: [{activityId: 'Task_ask', activityName: 'Ask', activityType: 'userTask', canceled: false, endTime: null}],
            incidents: [],
            steps: [],
            variables: [],
          },
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-process-diagram')).not.toBeNull()
    expect(harness.byTestId('preview-stub')?.getAttribute('data-xml')).toBe('<definitions/>')
  })

  it('says a process is waiting on someone else when it runs and nothing is waiting for this person', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})
    api = stubApi([['GET', /\/api\/ProcessInstance\?businessKey=4812$/, () => ({status: 200, body: [instance]})]])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-process-others')).not.toBeNull()
    expect(harness.byTestId('case-process-waiting-on')).toBeNull()
  })

  it('renders nothing when the case has no process', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})
    api = stubApi([['GET', /\/api\/ProcessInstance/, () => ({status: 200, body: []})]])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-processes')).toBeNull()
  })

  it('asks for nothing and renders nothing without the permission', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [1], landlord: false})
    api = stubApi([['GET', /\/api\/ProcessInstance/, () => ({status: 200, body: [instance]})]])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-processes')).toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessInstance'))).toEqual([])
  })

  it('survives a user record that carries no permissions', async () => {
    me.mockResolvedValue([])
    api = stubApi([])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-processes')).toBeNull()
  })
})
