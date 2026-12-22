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
  gridTable,
} from '../../components/__tests__/waitingGridSupport'
import { queryKeys } from '../../api/queryKeys'
import ModelsWaitingPanel from '../ModelsWaitingPanel.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined
let router: ReturnType<typeof createRouter> | undefined

const sizes = ['offsetHeight', 'offsetWidth', 'clientHeight', 'clientWidth'] as const
const originals = sizes.map((name) => Object.getOwnPropertyDescriptor(HTMLElement.prototype, name))

beforeEach(() => {
  installDialogStubs()

  for (const name of sizes) {
    Object.defineProperty(HTMLElement.prototype, name, { configurable: true, value: 600 })
  }
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
  sizes.forEach((name, index) => {
    const original = originals[index]

    if (original) Object.defineProperty(HTMLElement.prototype, name, original)
    else delete (HTMLElement.prototype as unknown as Record<string, unknown>)[name]
  })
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
    ...extra,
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

async function expandRow(mounted: Harness, rowId: string): Promise<void> {
  const row = gridTable()
    .getRows()
    .find((candidate) => (candidate.getData() as { rowId: string }).rowId === rowId)!

  const cell = row.getCells()[0]!.getElement()

  ;(cell.querySelector('[data-testid="grid-expand"]') as HTMLButtonElement).click()
  await mounted.settle()
  await mounted.settle()
}

describe('ModelsWaitingPanel', () => {
  it('lists approvals with what, who and the model, my own changes after the others', async () => {
    harness = await mount([])

    expect(harness.root.textContent).toContain('Waiting for you')
    expect(cellOf('1-3-7', 'what').textContent).toContain('amount')
    expect(cellOf('1-3-7', 'what').textContent).toContain('version 2')
    expect(cellOf('1-3-7', 'key').textContent).toBe('Fraud')
    expect(cellOf('1-3-7', 'who').textContent).toContain('sam')
    expect(cellOf('1-3-7', 'process').textContent).toBe('Approval')
    expect(ids()).toEqual(['1-3-7', '2-3-9', '1-3-8'])
    expect(cellOf('2-3-9', 'what').textContent).toContain('deletion')
    expect(harness.byTestId('models-waiting-count')!.textContent).toBe('3')
  })

  it('shows the kind of each approval beside its model', async () => {
    harness = await mount([])

    expect(cellOf('1-3-7', 'kindLabel').textContent).not.toBe('')
  })

  it('links the model of an approval row and offers no Review button', async () => {
    harness = await mount([])

    const link = cellOf('1-3-7', 'key').querySelector('a') as HTMLAnchorElement

    expect(decodeURIComponent(link.getAttribute('href') ?? '')).toBe(
      '/models?path=EntityAnalysisModel:1',
    )
    expect(harness.root.textContent).not.toContain('Review')
    expect(document.querySelector('[data-testid="grid-action-open"]')).toBeNull()
    expect(document.querySelector('dialog')).toBeNull()
  })

  it('expands an approval in place, approves with the note and drops the row', async () => {
    const pending: Record<number, object[]> = { 1: [pendingRows[1]![0]!], 2: [] }

    harness = await mount([], [44, 45], pending, [
      [
        'POST',
        /\/api\/EntityApproval\/Approve$/,
        () => {
          pending[1] = []

          return { status: 204 }
        },
      ],
    ])

    await expandRow(harness, '1-3-7')

    const note = harness.byTestId('waiting-note-3-7') as HTMLInputElement

    note.value = 'Checked'
    note.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    harness.byTestId('waiting-approve-3-7')!.click()
    await harness.settle()
    await harness.settle()

    expect(stub!.calls.find((call) => call.path === '/api/EntityApproval/Approve')?.body).toEqual({
      kind: 3,
      entityId: 7,
      version: 2,
      note: 'Checked',
    })
    expect(harness.byTestId('models-waiting')).toBeNull()
  })

  it('answers what changed under the decision, and folds the full record away', async () => {
    const field = {
      name: 'name',
      label: 'Name',
      type: 'string',
      options: [],
      group: '',
      order: 1,
      visibleWhen: [],
      enabledWhen: [],
      otherOptions: [],
    }
    const rule = {
      area: 'Rule',
      endpoint: '/api/Rule',
      approval: { kind: 3, historyRoute: '/api/RuleVersionHistory' },
      operations: ['list', 'read'],
      keys: { id: 'id', parent: 'parentId', naturalKey: 'name' },
      groups: [],
      lockFields: [],
      listColumns: [],
      children: [],
      editors: [],
      fields: [field],
    }

    harness = await mount([], [44, 45], { 1: [pendingRows[1]![0]!], 2: [] }, [
      ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [rule] })],
      [
        'GET',
        /^\/api\/EntityApproval\/Status/,
        () => ({
          status: 200,
          body: { currentVersion: 2, effectiveVersion: 1, deleted: false, pending: true },
        }),
      ],
      [
        'GET',
        /^\/api\/EntityApproval\/Changes/,
        () => ({
          status: 200,
          body: {
            outcome: 'Changed',
            against: 1,
            changes: [
              { field: 'Name', before: 'Before', after: 'After', status: 'Changed', lines: [] },
            ],
          },
        }),
      ],
    ])

    await expandRow(harness, '1-3-7')

    const detail = harness.byTestId('waiting-approval-3-7')!
    const order = [...detail.children].map(
      (child) => child.getAttribute('data-testid') ?? child.tagName,
    )

    expect(order.indexOf('waiting-record-3-7')).toBeGreaterThan(order.indexOf('approval-changes-2'))
    expect(detail.firstElementChild!.textContent).toContain('Decision')
    expect(detail.children[1]!.getAttribute('data-testid')).toBe('approval-changes-2')
    expect(harness.byTestId('approval-change-name')!.textContent).toContain('Before')
    expect(harness.byTestId('approval-change-name')!.textContent).toContain('After')
    expect((harness.byTestId('waiting-record-3-7') as HTMLDetailsElement).open).toBe(false)
  })

  it('rejects in the expansion and says why the server refused', async () => {
    harness = await mount([], [44, 45], pendingRows, [
      [
        'POST',
        /\/api\/EntityApproval\/Reject$/,
        () => ({
          status: 400,
          body: { reasons: ['A maker cannot reject their own change.'] },
        }),
      ],
    ])

    await expandRow(harness, '1-3-8')
    harness.byTestId('waiting-reject-3-8')!.click()
    await harness.settle()

    expect(harness.byTestId('pending-problems')!.textContent).toContain(
      'A maker cannot reject their own change.',
    )
  })

  it('approves the values of a list in bulk from its expansion', async () => {
    const list = {
      kind: 2,
      entityId: 10,
      name: 'Watch list',
      version: 1,
      deleted: false,
      makerUser: 'sam',
      parentId: null,
    }
    const value = { ...list, kind: 3, entityId: 11, name: 'entry', parentId: 10 }

    harness = await mount([], [44, 45], { 1: [list, value], 2: [] }, [
      [
        'POST',
        /\/api\/EntityApproval\/ApproveValues$/,
        () => ({ status: 200, body: { approved: 1, refusals: ['One value was left.'] } }),
      ],
    ])

    await expandRow(harness, '1-2-10')
    harness.byTestId('waiting-values-2-10')!.click()
    await harness.settle()

    expect(
      stub!.calls.find((call) => call.path === '/api/EntityApproval/ApproveValues')?.body,
    ).toEqual({ kind: 2, entityId: 10 })
    expect(harness.byTestId('pending-note')!.textContent).toContain('Approved 1 value(s).')
    expect(harness.byTestId('pending-problems')!.textContent).toContain('One value was left.')
  })

  it('marks the record status and every pending list as stale after an approval', async () => {
    harness = await mount([], [44, 45], pendingRows, [
      ['POST', /\/api\/EntityApproval\/Approve$/, () => ({ status: 204 })],
    ])

    const invalidated: unknown[] = []
    const original = harness.client.invalidateQueries.bind(harness.client)

    harness.client.invalidateQueries = ((filters?: { queryKey?: unknown }) => {
      invalidated.push(filters?.queryKey)

      return original(filters as never)
    }) as typeof harness.client.invalidateQueries

    await expandRow(harness, '1-3-7')
    harness.byTestId('waiting-approve-3-7')!.click()
    await harness.settle()

    expect(invalidated).toContainEqual(queryKeys.approvalAll())
    expect(invalidated).toContainEqual(queryKeys.integrityPendingAll())
  })

  it('says so when the person may not see the pending approvals', async () => {
    harness = await mount([], [44, 45], {}, [
      ['GET', /^\/api\/EntityApproval\/Pending/, () => ({ status: 403, body: {} })],
    ])

    expect(harness.byTestId('pending-error')!.textContent).toContain(
      'do not have permission to view pending approvals',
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

    expect(ids()).toEqual(['over', '1-3-7', '2-3-9', '1-3-8', 'soon', 'later'])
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
    expect(harness.byTestId('models-waiting-count')!.textContent).toBe('3')
  })

  it('expands a task to approve and reject in place and sends the decision', async () => {
    harness = await mount([task({})], [83], {}, [
      [
        'POST',
        /\/api\/ProcessTask\/t1\/Complete$/,
        () => ({ status: 200, body: { alreadyCompleted: false, formEntryId: null } }),
      ],
    ])

    expect(harness.byTestId('task-reason')).toBeNull()
    await expandRow(harness, 't1')

    expect(document.querySelector('dialog')).toBeNull()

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
