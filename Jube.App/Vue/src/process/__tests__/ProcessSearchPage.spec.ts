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
import ProcessInstancesPage from '../ProcessInstancesPage.vue'
import { defaultFilters, filtersFromQuery, queryFromFilters, requestOf } from '../searchApi'

const me = vi.fn()

const holder = vi.hoisted(() => ({
  route: { query: {} } as { query: Record<string, string> },
  replaced: [] as { query: Record<string, string> }[],
  pushed: [] as unknown[],
}))

vi.mock('vue-router', async () => {
  const vue = await import('vue')

  holder.route = vue.reactive({ query: {} }) as { query: Record<string, string> }

  return {
    useRoute: () => holder.route,
    useRouter: () => ({
      replace: (to: { query: Record<string, string> }) => {
        holder.route.query = to.query
        holder.replaced.push(to)

        return Promise.resolve()
      },
      push: (to: unknown) => {
        holder.pushed.push(to)

        return Promise.resolve()
      },
      resolve: (to: unknown) => ({ href: `#${JSON.stringify(to)}` }),
    }),
    RouterLink: vue.defineComponent({
      props: { to: { type: [Object, String], default: '' } },
      setup:
        (props, { slots }) =>
        () =>
          vue.h('a', { 'data-to': JSON.stringify(props.to) }, slots.default?.()),
    }),
  }
})

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `search-${action}-${row.instanceId}`,
  ),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-search-test'], queryFn: () => me() },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  holder.route.query = {}
  holder.replaced.length = 0
  holder.pushed.length = 0
  vi.clearAllMocks()
})

const running = {
  instanceId: 7,
  definitionKey: 'review',
  definitionName: 'Review',
  businessKey: '4812',
  caseId: 4812,
  caseKeyValue: 'ACC-9',
  stateId: 1,
  stepName: 'Approve payment',
  waitingOnKindId: 1,
  waitingOnName: 'fraud-analyst',
  waitingSince: '2026-11-18T09:00:00Z',
  dueDate: '2026-11-18T10:00:00Z',
  overdue: true,
  hasIncident: true,
  startedUser: 'svc',
  createdDate: '2026-11-18T08:00:00Z',
  endedDate: null,
  outcome: null,
  mirroredDate: '2026-11-18T09:30:00Z',
}

const ended = {
  ...running,
  instanceId: 8,
  caseId: null,
  caseKeyValue: null,
  businessKey: 'batch-1',
  stateId: 2,
  overdue: false,
  hasIncident: false,
  endedDate: '2026-11-18T08:30:00Z',
  outcome: 'approved',
}

function result(rows: unknown[], nextCursor: string | null = null) {
  return {
    rows,
    total: 3,
    nextCursor,
    byState: [
      { name: 'RUNNING', count: 2 },
      { name: 'COMPLETED', count: 1 },
    ],
    byDefinition: [{ name: 'review', count: 3 }],
    byStep: [{ name: 'Approve payment', count: 2 }],
  }
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('ProcessInstancesPage search', () => {
  it('denies someone without permission 82 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [1], landlord: false })
    api = stubApi([])
    harness = await mountWith(ProcessInstancesPage, {})

    expect(harness.byTestId('search-denied')).not.toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessSearch'))).toEqual([])
  })

  it('shows the rows with step, waiting on, badges, outcome, facet counts and the as of note', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessSearch$/, () => ({ status: 200, body: result([running, ended]) })],
    ])
    harness = await mountWith(ProcessInstancesPage, {})

    const table = harness.byTestId('search-table')?.textContent ?? ''

    expect(table).toContain('Approve payment')
    expect(table).toContain('Role: fraud-analyst')
    expect(table).toContain('approved')
    expect(harness.byTestId('search-overdue-7')).not.toBeNull()
    expect(harness.byTestId('search-incident-7')).not.toBeNull()
    expect(harness.byTestId('search-overdue-8')).toBeNull()
    expect(harness.byTestId('search-count-running')?.textContent).toBe('2')
    expect(harness.byTestId('search-count-all')?.textContent).toBe('3')
    expect(harness.byTestId('search-as-of')).not.toBeNull()
    expect(harness.byTestId('instance-open-7')?.getAttribute('href')).toContain('"id":7')

    await click('instance-open-7')

    expect(holder.pushed.at(-1)).toEqual({ name: 'adminProcessInstance', params: { id: 7 } })

    await click('search-open-8')

    expect(holder.pushed.at(-1)).toEqual({ name: 'adminProcessInstance', params: { id: 8 } })
  })

  it('links to the case when there is one and shows the business key when there is not', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessSearch$/, () => ({ status: 200, body: result([running, ended]) })],
    ])
    harness = await mountWith(ProcessInstancesPage, {})

    const link = harness.byTestId('search-case-7')!

    expect(link.textContent).toContain('ACC-9')
    expect(JSON.parse(link.getAttribute('href')!.slice(1))).toEqual({
      name: 'caseDetail',
      params: { caseId: 4812 },
    })

    await click('search-case-7')

    expect(holder.pushed.at(-1)).toEqual({ name: 'caseDetail', params: { caseId: 4812 } })
    expect(harness.byTestId('search-case-8')).toBeNull()
    expect(harness.byTestId('search-table')?.textContent).toContain('batch-1')
  })

  it('asks for running processes first and a state chip changes the request and the URL', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessSearch$/, () => ({ status: 200, body: result([running]) })],
    ])
    harness = await mountWith(ProcessInstancesPage, {})

    expect(api.calls[0]!.body).toMatchObject({ state: 'running', limit: 50 })

    await click('search-state-completed')

    expect(holder.replaced.at(-1)!.query).toEqual({ state: 'completed' })
    expect(api.calls.at(-1)!.body).toMatchObject({ state: 'completed' })
  })

  it('reads the filters from the URL on arrival', async () => {
    holder.route.query = {
      state: 'all',
      definitionKey: 'review',
      overdue: 'true',
      waitingOn: 'role:fraud-analyst',
    }
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessSearch$/, () => ({ status: 200, body: result([running]) })],
    ])
    harness = await mountWith(ProcessInstancesPage, {})

    expect(api.calls[0]!.body).toMatchObject({
      state: 'all',
      definitionKey: 'review',
      overdue: true,
      waitingOn: 'role:fraud-analyst',
    })
    expect((harness.byTestId('search-overdue') as HTMLInputElement).checked).toBe(true)
    expect((harness.byTestId('search-waiting-name') as HTMLInputElement).value).toBe(
      'fraud-analyst',
    )
  })

  it('searching text fields writes them to the URL', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessSearch$/, () => ({ status: 200, body: result([running]) })],
    ])
    harness = await mountWith(ProcessInstancesPage, {})

    const input = harness.byTestId('search-business-key') as HTMLInputElement

    input.value = 'batch-1'
    input.dispatchEvent(new Event('input', { bubbles: true }))
    await click('search-submit')

    expect(holder.replaced.at(-1)!.query).toEqual({ businessKey: 'batch-1' })
    expect(api.calls.at(-1)!.body).toMatchObject({ businessKey: 'batch-1' })
  })

  it('asks the server again when Search is pressed with the filters unchanged', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessSearch$/, () => ({ status: 200, body: result([running]) })],
    ])
    harness = await mountWith(ProcessInstancesPage, {})

    const searches = () => api!.calls.filter((c) => c.path.startsWith('/api/ProcessSearch')).length
    const before = searches()

    await click('search-submit')
    await click('search-submit')

    expect(searches()).toBe(before + 2)
  })

  it('keeps a case key that was typed but not searched when a state button is chosen', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['POST', /\/api\/ProcessSearch$/, () => ({ status: 200, body: result([running]) })],
    ])
    harness = await mountWith(ProcessInstancesPage, {})

    const input = harness.byTestId('search-case-key') as HTMLInputElement

    input.value = 'PRC-SAR-1'
    input.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()

    await click('search-state-completed')

    expect(holder.replaced.at(-1)!.query).toEqual({ state: 'completed' })
    expect((harness.byTestId('search-case-key') as HTMLInputElement).value).toBe('PRC-SAR-1')
  })

  it('loads more by following the cursor', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/ProcessSearch$/,
        (call) =>
          (call.body as { cursor?: string }).cursor === 'abc'
            ? { status: 200, body: result([ended]) }
            : { status: 200, body: result([running], 'abc') },
      ],
    ])
    harness = await mountWith(ProcessInstancesPage, {})

    expect(harness.byTestId('instance-open-8')).toBeNull()

    await click('search-more')

    expect(api.calls.at(-1)!.body).toMatchObject({ cursor: 'abc' })
    expect(harness.byTestId('instance-open-7')).not.toBeNull()
    expect(harness.byTestId('instance-open-8')).not.toBeNull()
    expect(harness.byTestId('search-more')).toBeNull()
  })

  it('says so in words when nothing matches and when the search fails', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([['POST', /\/api\/ProcessSearch$/, () => ({ status: 200, body: result([]) })]])
    harness = await mountWith(ProcessInstancesPage, {})

    expect(harness.byTestId('search-empty')).not.toBeNull()
    harness.unmount()
    api.restore()

    api = stubApi([['POST', /\/api\/ProcessSearch$/, () => ({ status: 500 })]])
    harness = await mountWith(ProcessInstancesPage, {})

    expect(harness.byTestId('search-failed')).not.toBeNull()
  })
})

describe('search filters', () => {
  it('round trips every filter through the URL query and leaves defaults out', () => {
    const filters = {
      ...defaultFilters,
      state: 'all' as const,
      definitionKey: 'review',
      businessKey: '9',
      caseKeyValue: 'ACC-1',
      startedUser: 'svc',
      waitingOn: 'user:ann',
      stepKey: 'Approve',
      overdue: true,
      hasIncident: true,
      startedFrom: '2026-11-01',
      startedTo: '2026-11-18',
      endedFrom: '2026-11-02',
      endedTo: '2026-11-17',
      sort: 'due' as const,
      desc: false,
    }

    expect(filtersFromQuery(queryFromFilters(filters))).toEqual(filters)
    expect(queryFromFilters(defaultFilters)).toEqual({})
  })

  it('ignores unknown states and sorts and builds the request with the cursor', () => {
    const filters = filtersFromQuery({ state: 'bogus', sort: 'bogus', businessKey: ['a', 'b'] })

    expect(filters.state).toBe('running')
    expect(filters.sort).toBe('started')
    expect(filters.businessKey).toBe('a')
    expect(requestOf(filters, 'next')).toEqual({
      businessKey: 'a',
      state: 'running',
      sort: 'started',
      descending: true,
      limit: 50,
      cursor: 'next',
    })
  })
})
