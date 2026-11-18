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

import {afterEach, beforeEach, describe, expect, it} from 'vitest'
import {createMemoryHistory, createRouter} from 'vue-router'
import {installDialogStubs, mountWith, stubApi, type Harness, type StubRoute} from '../../cases/checklist/__tests__/support'
import type {ProcessTask} from '../../process/taskApi'
import ModelsWaitingPanel from '../ModelsWaitingPanel.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

function task(patch: Partial<ProcessTask>): ProcessTask {
  return {
    taskId: 't1',
    name: 'Approve the change',
    created: '2026-11-10T09:00:00Z',
    instanceId: 1,
    definitionKey: 'model-approval',
    businessKey: 'approval:3:7',
    caseId: null,
    caseKey: null,
    caseKeyValue: null,
    caseWorkflowFormId: null,
    formName: null,
    assignee: null,
    claimedByMe: false,
    decisionRequestId: null,
    decisionKind: null,
    dueDate: null,
    overdue: false,
    offersOutcome: true,
    subject: 'Request XPath: amount version 2',
    ...patch,
  }
}

const models = [
  {id: 1, name: 'Fraud'},
  {id: 2, name: 'AML'},
]

const pendingRows: Record<number, object[]> = {
  1: [
    {kind: 3, entityId: 7, name: 'amount', version: 2, deleted: false, makerUser: 'sam', modelId: 1, parentId: null},
    {kind: 3, entityId: 8, name: 'mine', version: 1, deleted: false, makerUser: 'alex', modelId: 1, parentId: null},
  ],
  2: [{kind: 3, entityId: 9, name: 'old', version: 4, deleted: true, makerUser: 'kim', modelId: 2, parentId: null}],
}

async function mount(
  tasks: ProcessTask[],
  permissions: number[] = [44, 45, 83],
  pending: Record<number, object[]> = pendingRows,
  extra: StubRoute[] = [],
): Promise<Harness> {
  stub = stubApi([
    ['GET', /^\/api\/Me$/, () => ({status: 200, body: {userName: 'alex', tenantRegistryId: 1, permissions, landlord: false}})],
    ['GET', /^\/api\/EntityAnalysisModel$/, () => ({status: 200, body: models})],
    [
      'GET',
      /^\/api\/EntityApproval\/Pending\?modelId=\d+$/,
      (call) => ({status: 200, body: pending[Number(call.path.split('=')[1])] ?? []}),
    ],
    ['GET', /^\/api\/ProcessTask$/, () => ({status: 200, body: tasks})],
    ...extra,
  ])

  const page = {template: '<div></div>'}

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      {path: '/', component: page},
      {path: '/models', name: 'models', component: page},
    ],
  })

  await router.push('/')
  await router.isReady()

  return mountWith(ModelsWaitingPanel, {}, [], [router])
}

function ids(): string[] {
  return [...harness!.root.querySelectorAll('[data-testid="models-waiting"] > li')].map((node) =>
    node.getAttribute('data-testid')!,
  )
}

describe('ModelsWaitingPanel', () => {
  it('lists ordinary approvals with what, who and the model, and leaves out my own changes', async () => {
    harness = await mount([])

    expect(harness.root.textContent).toContain('Waiting for you')
    expect(harness.byTestId('waiting-approval-1-3-7')!.textContent).toContain('amount')
    expect(harness.byTestId('waiting-approval-1-3-7')!.textContent).toContain('version 2')
    expect(harness.byTestId('waiting-approval-1-3-7')!.textContent).toContain('Fraud')
    expect(harness.byTestId('waiting-approval-maker-1-3-7')!.textContent).toContain('sam')
    expect(harness.byTestId('waiting-approval-1-3-8')).toBeNull()
    expect(harness.byTestId('waiting-approval-2-3-9')!.textContent).toContain('deletion')
    expect(harness.byTestId('models-waiting-count')!.textContent).toBe('2')
  })

  it('links an approval to the integrity view of its model', async () => {
    harness = await mount([])

    const link = harness.byTestId('waiting-approval-open-1-3-7') as HTMLAnchorElement

    expect(decodeURIComponent(link.getAttribute('href') ?? '')).toBe('/models?path=EntityAnalysisModel:1,~integrity')
    expect(link.getAttribute('aria-label')).toContain('Review')
  })

  it('lists tasks with a subject and no case with subject, due time and an Overdue badge, and leaves out case tasks', async () => {
    harness = await mount(
      [
        task({taskId: 'late', dueDate: '2026-11-01T09:00:00Z', overdue: true, subject: 'Late change'}),
        task({taskId: 'case', caseId: 9, subject: null}),
      ],
      [83],
    )

    expect(harness.byTestId('waiting-task-late')!.textContent).toContain('Late change')
    expect(harness.byTestId('waiting-task-overdue-late')!.textContent).toBe('Overdue')
    expect(harness.byTestId('waiting-task-due-late')).not.toBeNull()
    expect(harness.byTestId('waiting-task-case')).toBeNull()
    expect(stub!.calls.some((call) => call.path.startsWith('/api/EntityApproval'))).toBe(false)
  })

  it('puts overdue tasks first, then approvals, then the other tasks by due time', async () => {
    harness = await mount([
      task({taskId: 'soon', dueDate: '2026-11-20T09:00:00Z', subject: 'Soon'}),
      task({taskId: 'over', dueDate: '2026-11-25T09:00:00Z', overdue: true, subject: 'Over'}),
      task({taskId: 'later', dueDate: '2026-11-30T09:00:00Z', subject: 'Later'}),
    ])

    expect(ids()).toEqual([
      'waiting-task-over',
      'waiting-approval-1-3-7',
      'waiting-approval-2-3-9',
      'waiting-task-soon',
      'waiting-task-later',
    ])
  })

  it('is hidden when both lists are empty', async () => {
    harness = await mount([], [44, 45, 83], {})

    expect(harness.byTestId('models-waiting')).toBeNull()
    expect(harness.root.textContent).not.toContain('Waiting for you')
  })

  it('is hidden and asks for nothing without the approval or task permissions', async () => {
    harness = await mount([task({})], [12])

    expect(harness.byTestId('models-waiting')).toBeNull()
    expect(stub!.calls.some((call) => call.path.startsWith('/api/EntityApproval'))).toBe(false)
    expect(stub!.calls.some((call) => call.path === '/api/ProcessTask')).toBe(false)
  })

  it('opens a dialog hosting approve and reject for a task and sends the decision', async () => {
    harness = await mount([task({})], [83], {}, [
      ['POST', /\/api\/ProcessTask\/t1\/Complete$/, () => ({status: 200, body: {alreadyCompleted: false, formEntryId: null}})],
    ])

    expect(harness.byTestId('models-waiting-dialog')?.hasAttribute('open')).toBe(false)
    harness.byTestId('waiting-task-open-t1')!.click()
    await harness.settle()

    expect(harness.byTestId('models-waiting-dialog')?.hasAttribute('open')).toBe(true)

    const reason = harness.byTestId('task-reason') as HTMLInputElement

    reason.value = 'Not needed'
    reason.dispatchEvent(new Event('input', {bubbles: true}))
    await harness.settle()
    harness.byTestId('task-reject')!.click()
    await harness.settle()

    expect(stub!.calls.find((call) => call.path.endsWith('/t1/Complete'))?.body).toEqual({
      entry: null,
      outcome: 'reject',
      reason: 'Not needed',
    })
  })

  it('reloads when the task queries are invalidated', async () => {
    harness = await mount([task({})], [83])

    const before = stub!.calls.filter((call) => call.path === '/api/ProcessTask').length

    await harness.client.invalidateQueries({queryKey: ['service', 'ProcessTask']})
    await harness.settle()

    expect(stub!.calls.filter((call) => call.path === '/api/ProcessTask').length).toBeGreaterThan(before)
  })
})
