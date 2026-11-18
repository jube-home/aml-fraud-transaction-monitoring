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

  it('points at the tasks waiting for the person on this case even before any instance is listed', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [83], landlord: false})
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessTask$/,
        () => ({
          status: 200,
          body: [
            {taskId: 'a', name: 'n', created: null, instanceId: 1, definitionKey: 'review', businessKey: '4812',
              caseId: 4812, caseKey: null, caseKeyValue: null, caseWorkflowFormId: null, formName: null},
            {taskId: 'b', name: 'n', created: null, instanceId: 2, definitionKey: 'review', businessKey: '1',
              caseId: 1, caseKey: null, caseKeyValue: null, caseWorkflowFormId: null, formName: null},
          ],
        }),
      ],
    ])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    expect(harness.byTestId('case-process-next')).not.toBeNull()
    expect(harness.byTestId('case-process-do-it')).not.toBeNull()
    expect(harness.byTestId('case-process-tasks')).toBeNull()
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
  })

  it('offers the approved processes to start on the case and starts the chosen one keyed by the case id', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [82], landlord: false})
    api = stubApi([
      ['GET', /\/api\/ProcessInstance\?businessKey=4812$/, () => ({status: 200, body: []})],
      [
        'GET',
        /\/api\/ProcessDefinition$/,
        () => ({
          status: 200,
          body: [
            {id: 1, definitionKey: 'request-information', kind: 1, name: 'Request information', latestVersionNumber: 1, latestStatus: 2, approvedVersionNumber: 1, createdUser: 'a'},
            {id: 2, definitionKey: 'draft-one', kind: 1, name: 'Draft', latestVersionNumber: 1, latestStatus: 1, approvedVersionNumber: null, createdUser: 'a'},
            {id: 3, definitionKey: 'review_routing', kind: 2, name: 'Routing table', latestVersionNumber: 1, latestStatus: 2, approvedVersionNumber: 1, createdUser: 'a'},
          ],
        }),
      ],
      ['POST', /\/api\/ProcessInstance\/Start$/, () => ({status: 200, body: {instanceId: 9, alreadyStarted: false}})],
    ])
    harness = await mountWith(CaseProcesses, {caseId: 4812})

    const choice = harness.byTestId('case-process-choice') as HTMLSelectElement

    expect(Array.from(choice.options).map((o) => o.value)).toEqual(['', 'request-information'])

    choice.value = 'request-information'
    choice.dispatchEvent(new Event('change', {bubbles: true}))
    await harness.settle()
    ;(harness.byTestId('case-process-start-button') as HTMLButtonElement).click()
    await harness.settle()

    expect(api.calls.find((c) => c.path.endsWith('/Start'))?.body).toMatchObject({
      definitionKey: 'request-information',
      businessKey: '4812',
    })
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
