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
import { createMemoryHistory, createRouter } from 'vue-router'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import type { ProcessTask } from '../../process/taskApi'
import {
  actionOf,
  cellOf,
  gridOrder,
  gridReady,
} from '../../components/__tests__/waitingGridSupport'
import ModelsWaitingPanel from '../ModelsWaitingPanel.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined
let router: ReturnType<typeof createRouter> | undefined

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
  { id: 1, name: 'Fraud' },
  { id: 2, name: 'AML' },
]

const pendingRows: Record<number, object[]> = {
  1: [
    {
      kind: 3,
      entityId: 7,
      name: 'amount',
      version: 2,
      deleted: false,
      makerUser: 'sam',
      modelId: 1,
      parentId: null,
    },
    {
      kind: 3,
      entityId: 8,
      name: 'mine',
      version: 1,
      deleted: false,
      makerUser: 'alex',
      modelId: 1,
      parentId: null,
    },
  ],
  2: [
    {
      kind: 3,
      entityId: 9,
      name: 'old',
      version: 4,
      deleted: true,
      makerUser: 'kim',
      modelId: 2,
      parentId: null,
    },
  ],
}

async function mount(
  tasks: ProcessTask[],
  permissions: number[] = [44, 45, 83],
  pending: Record<number, object[]> = pendingRows,
  extra: StubRoute[] = [],
): Promise<Harness> {
  stub = stubApi([
    [
      'GET',
      /^\/api\/Me$/,
      () => ({
        status: 200,
        body: { userName: 'alex', tenantRegistryId: 1, permissions, landlord: false },
      }),
    ],
    ['GET', /^\/api\/EntityAnalysisModel$/, () => ({ status: 200, body: models })],
    [
      'GET',
      /^\/api\/EntityApproval\/Pending\?modelId=\d+$/,
      (call) => ({ status: 200, body: pending[Number(call.path.split('=')[1])] ?? [] }),
    ],
    ['GET', /^\/api\/ProcessTask$/, () => ({ status: 200, body: tasks })],
    ...extra,
  ])

  const page = { template: '<div></div>' }

  router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: page },
      { path: '/models', name: 'models', component: page },
    ],
  })

  await router.push('/')
  await router.isReady()

  const mounted = await mountWith(ModelsWaitingPanel, {}, [], [router])

  await gridReady(mounted.settle)

  return mounted
}

const ids = gridOrder

describe('ModelsWaitingPanel', () => {
  it('lists ordinary approvals with what, who and the model, and leaves out my own changes', async () => {
    harness = await mount([])

    expect(harness.root.textContent).toContain('Waiting for you')
    expect(cellOf('1-3-7', 'what').textContent).toContain('amount')
    expect(cellOf('1-3-7', 'what').textContent).toContain('version 2')
    expect(cellOf('1-3-7', 'key').textContent).toBe('Fraud')
    expect(cellOf('1-3-7', 'who').textContent).toContain('sam')
    expect(cellOf('1-3-7', 'process').textContent).toBe('Approval')
    expect(ids()).not.toContain('1-3-8')
    expect(cellOf('2-3-9', 'what').textContent).toContain('deletion')
    expect(harness.byTestId('models-waiting-count')!.textContent).toBe('2')
  })

  it('shows the kind of each approval beside its model', async () => {
    harness = await mount([])

    expect(cellOf('1-3-7', 'kindLabel').textContent).not.toBe('')
  })

  it('opens the integrity view of the model from an approval row', async () => {
    harness = await mount([])

    const link = cellOf('1-3-7', 'key').querySelector('a') as HTMLAnchorElement

    expect(decodeURIComponent(link.getAttribute('href') ?? '')).toBe(
      '/models?path=EntityAnalysisModel:1,~integrity',
    )
    expect(actionOf('1-3-7').textContent).toBe('Review')

    actionOf('1-3-7').click()
    await harness.settle()

    expect(decodeURIComponent(router!.currentRoute.value.fullPath)).toBe(
      '/models?path=EntityAnalysisModel:1,~integrity',
    )
  })

  it('lists tasks with a subject and no case with subject, due time and an Overdue badge, and leaves out case tasks', async () => {
    harness = await mount(
      [
        task({
          taskId: 'late',
          dueDate: '2026-11-01T09:00:00Z',
          overdue: true,
          subject: 'Late change',
        }),
        task({ taskId: 'case', caseId: 9, subject: null }),
      ],
      [83],
    )

    expect(cellOf('late', 'what').textContent).toContain('Late change')
    expect(
      cellOf('late', 'dueIso').querySelector('[data-testid="waiting-overdue-late"]')!.textContent,
    ).toBe('Overdue')
    expect(
      cellOf('late', 'dueIso').querySelector('[data-testid="waiting-due-late"]'),
    ).not.toBeNull()
    expect(ids()).toEqual(['late'])
    expect(stub!.calls.some((call) => call.path.startsWith('/api/EntityApproval'))).toBe(false)
  })

  it('puts overdue tasks first, then approvals, then the other tasks by due time', async () => {
    harness = await mount([
      task({ taskId: 'soon', dueDate: '2026-11-20T09:00:00Z', subject: 'Soon' }),
      task({ taskId: 'over', dueDate: '2026-11-25T09:00:00Z', overdue: true, subject: 'Over' }),
      task({ taskId: 'later', dueDate: '2026-11-30T09:00:00Z', subject: 'Later' }),
    ])

    expect(ids()).toEqual(['over', '1-3-7', '2-3-9', 'soon', 'later'])
  })

  it('says who holds a task claimed by someone else', async () => {
    harness = await mount([task({ assignee: 'sam', claimedByMe: false })], [83])

    expect(cellOf('t1', 'who').textContent).toContain('Held by sam')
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

  it('collapses and expands the grid while keeping the count', async () => {
    harness = await mount([])

    harness.byTestId('models-waiting-toggle')!.click()
    await harness.settle()

    expect(harness.byTestId('models-waiting')).toBeNull()
    expect(harness.byTestId('models-waiting-count')!.textContent).toBe('2')
  })

  it('opens a dialog hosting approve and reject for a task and sends the decision', async () => {
    harness = await mount([task({})], [83], {}, [
      [
        'POST',
        /\/api\/ProcessTask\/t1\/Complete$/,
        () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
      ],
    ])

    expect(harness.byTestId('models-waiting-dialog')?.hasAttribute('open')).toBe(false)
    actionOf('t1').click()
    await harness.settle()

    expect(harness.byTestId('models-waiting-dialog')?.hasAttribute('open')).toBe(true)

    const reason = harness.byTestId('task-reason') as HTMLInputElement

    reason.value = 'Not needed'
    reason.dispatchEvent(new Event('input', { bubbles: true }))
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

    await harness.client.invalidateQueries({ queryKey: ['service', 'ProcessTask'] })
    await harness.settle()

    expect(stub!.calls.filter((call) => call.path === '/api/ProcessTask').length).toBeGreaterThan(
      before,
    )
  })

  it('has a Refresh button in the header that fetches the tasks and the pending approvals again', async () => {
    harness = await mount([task({})])

    const count = (fragment: string) =>
      stub!.calls.filter((call) => call.path.includes(fragment)).length
    const tasksBefore = count('/api/ProcessTask')
    const approvalsBefore = count('/api/EntityApproval/Pending')
    const button = harness.byTestId('models-waiting-refresh')!

    expect(button.getAttribute('aria-label')).toBe('Refresh')

    button.click()
    await harness.settle()

    expect(count('/api/ProcessTask')).toBeGreaterThan(tasksBefore)
    expect(count('/api/EntityApproval/Pending')).toBeGreaterThan(approvalsBefore)
  })
})
