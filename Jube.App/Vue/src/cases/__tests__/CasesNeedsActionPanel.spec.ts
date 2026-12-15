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

import { afterEach, describe, expect, it } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import { mountWith, stubApi, type Harness, type StubRoute } from '../checklist/__tests__/support'
import CasesNeedsActionPanel from '../CasesNeedsActionPanel.vue'
import {
  actionOf,
  cellOf,
  gridOrder,
  gridReady,
} from '../../components/__tests__/waitingGridSupport'
import { taskListKey, type ProcessTask } from '../../process/taskApi'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined
let router: ReturnType<typeof createRouter> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

function task(patch: Partial<ProcessTask>): ProcessTask {
  return {
    taskId: 't1',
    name: 'Review the case',
    created: '2026-11-10T09:00:00Z',
    instanceId: 1,
    definitionKey: 'review',
    businessKey: 'case:9041',
    caseId: 9041,
    caseKey: 'Account',
    caseKeyValue: 'ACC-9041',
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
    ...patch,
  }
}

async function mount(
  tasks: ProcessTask[],
  permissions: number[] = [83],
  processEngine = true,
): Promise<Harness> {
  const routes = [
    [
      'GET',
      /^\/api\/Me$/,
      () => ({
        status: 200,
        body: {
          userName: 'alex',
          tenantRegistryId: 1,
          permissions,
          landlord: false,
          processEngine,
        },
      }),
    ],
    ['GET', /^\/api\/ProcessTask$/, () => ({ status: 200, body: tasks })],
  ] satisfies StubRoute[]

  stub = stubApi(routes)

  router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: { template: '<div></div>' } },
      { path: '/cases/:caseId', name: 'caseDetail', component: { template: '<div></div>' } },
      { path: '/tasks', name: 'processTasks', component: { template: '<div></div>' } },
    ],
  })

  await router.push('/')
  await router.isReady()

  const mounted = await mountWith(CasesNeedsActionPanel, {}, [], [router])

  await gridReady(mounted.settle)

  return mounted
}

const ids = gridOrder

describe('CasesNeedsActionPanel', () => {
  it('is hidden without permission 83 and does not ask for tasks', async () => {
    harness = await mount([task({})], [82])

    expect(harness.byTestId('cases-needs-action')).toBeNull()
    expect(harness.root.textContent).not.toContain('Needs your action')
    expect(stub!.calls.some((call) => call.path === '/api/ProcessTask')).toBe(false)
  })

  it('does not ask for tasks while the process engine is off', async () => {
    harness = await mount([task({})], [83], false)

    expect(harness.byTestId('cases-needs-action')).toBeNull()
    expect(stub!.calls.some((call) => call.path === '/api/ProcessTask')).toBe(false)
  })

  it('is hidden when nothing is waiting', async () => {
    harness = await mount([])

    expect(harness.root.textContent).not.toContain('Needs your action')
  })

  it('shows a header with the count', async () => {
    harness = await mount([task({}), task({ taskId: 't2' })])

    expect(harness.root.textContent).toContain('Needs your action')
    expect(harness.byTestId('cases-needs-action-count')!.textContent).toBe('2')
  })

  it('puts overdue first, then the earliest due, then the oldest', async () => {
    harness = await mount([
      task({ taskId: 't-new', created: '2026-11-12T09:00:00Z' }),
      task({ taskId: 't-old', created: '2026-11-01T09:00:00Z' }),
      task({ taskId: 't-late', dueDate: '2026-11-30T09:00:00Z' }),
      task({ taskId: 't-soon', dueDate: '2026-11-20T09:00:00Z' }),
      task({ taskId: 't-over', dueDate: '2026-11-25T09:00:00Z', overdue: true }),
    ])

    expect(ids()).toEqual(['t-over', 't-soon', 't-late', 't-old', 't-new'])
    expect(
      cellOf('t-over', 'dueIso').querySelector('[data-testid="waiting-overdue-t-over"]')!
        .textContent,
    ).toBe('Overdue')
    expect(
      cellOf('t-soon', 'dueIso').querySelector('[data-testid="waiting-overdue-t-soon"]'),
    ).toBeNull()
  })

  it('uses the instruction as the text and falls back to the task name', async () => {
    harness = await mount([
      task({ taskId: 't-a', description: 'Call the customer back' }),
      task({ taskId: 't-b', description: null, name: 'Review the case' }),
    ])

    expect(cellOf('t-a', 'what').textContent).toContain('Call the customer back')
    expect(cellOf('t-a', 'what').textContent).toContain('Review the case')
    expect(cellOf('t-b', 'what').textContent).toBe('Review the case')
  })

  it('shows the process, and when the task has been waiting', async () => {
    harness = await mount([task({ definitionName: 'Breach review' })])

    expect(cellOf('t1', 'process').textContent).toBe('Breach review')
    expect(cellOf('t1', 'sinceIso').textContent).toContain('ago')
  })

  it('links the case key value to the case page and opens the case from the row action', async () => {
    harness = await mount([task({})])

    const link = cellOf('t1', 'key').querySelector('a') as HTMLAnchorElement

    expect(link.textContent?.trim()).toBe('ACC-9041')
    expect(link.getAttribute('href')).toBe('/cases/9041?action=step&ref=t1')
    expect(actionOf('t1').textContent).toBe('Open')

    actionOf('t1').click()
    await harness.settle()

    expect(router!.currentRoute.value.path).toBe('/cases/9041')
    expect(router!.currentRoute.value.query).toEqual({ action: 'step', ref: 't1' })
  })

  it('leaves out tasks that belong to no case and counts only case tasks', async () => {
    harness = await mount([
      task({}),
      task({ taskId: 't-n', caseId: null, caseKeyValue: null, subject: 'Rule change 12' }),
    ])

    expect(ids()).toEqual(['t1'])
    expect(harness.byTestId('cases-needs-action-count')!.textContent).toBe('1')
    expect(harness.root.textContent).not.toContain('Rule change 12')
  })

  it('is hidden when the only tasks belong to no case', async () => {
    harness = await mount([
      task({ taskId: 't-n', caseId: null, caseKeyValue: null, subject: 'Rule change 12' }),
    ])

    expect(harness.byTestId('cases-needs-action')).toBeNull()
  })

  it('says who holds a task claimed by someone else but not one held by me', async () => {
    harness = await mount([
      task({ taskId: 't-o', assignee: 'sam', claimedByMe: false }),
      task({ taskId: 't-m', assignee: 'alex', claimedByMe: true }),
    ])

    expect(cellOf('t-o', 'who').textContent).toContain('Held by sam')
    expect(cellOf('t-m', 'who').textContent).toBe('')
  })

  it('collapses and expands the grid while keeping the count', async () => {
    harness = await mount([task({}), task({ taskId: 't2' })])

    harness.byTestId('cases-needs-action-toggle')!.click()
    await harness.settle()

    expect(harness.byTestId('cases-needs-action')).toBeNull()
    expect(harness.byTestId('cases-needs-action-count')!.textContent).toBe('2')
    expect(harness.byTestId('cases-needs-action-toggle')!.getAttribute('aria-expanded')).toBe(
      'false',
    )

    harness.byTestId('cases-needs-action-toggle')!.click()
    await harness.settle()

    expect(ids()).toHaveLength(2)
  })

  it('reloads when the task queries are invalidated', async () => {
    harness = await mount([task({})])

    const before = stub!.calls.filter((call) => call.path === '/api/ProcessTask').length

    await harness.client.invalidateQueries({ queryKey: taskListKey })
    await harness.settle()

    expect(stub!.calls.filter((call) => call.path === '/api/ProcessTask').length).toBeGreaterThan(
      before,
    )
  })

  it('has a Refresh button in the header that fetches the tasks again', async () => {
    harness = await mount([task({})])

    const before = stub!.calls.filter((call) => call.path === '/api/ProcessTask').length
    const button = harness.byTestId('cases-needs-action-refresh')!

    expect(button.getAttribute('aria-label')).toBe('Refresh')

    button.click()
    await harness.settle()

    expect(stub!.calls.filter((call) => call.path === '/api/ProcessTask').length).toBeGreaterThan(
      before,
    )
  })
})
