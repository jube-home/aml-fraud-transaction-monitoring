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
