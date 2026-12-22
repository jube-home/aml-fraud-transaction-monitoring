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
import ProcessStatusPage from '../ProcessStatusPage.vue'
import { duration, engineHealthy, keepingUp } from '../statusApi'

const me = vi.fn()

vi.mock('vue-router', () => ({
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (props, { slots }) =>
      () =>
        h('a', { 'data-to': JSON.stringify(props.to) }, slots.default?.()),
  }),
  useRouter: () => ({
    resolve: (to: unknown) => ({ href: JSON.stringify(to) }),
    push: vi.fn(),
  }),
}))

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-status-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `${action}-${row.id}`,
  ),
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

const emissionRoute: StubRoute = [
  'POST',
  /\/Emissions\/Search$/,
  () => ({
    status: 200,
    body: [
      {
        id: 5,
        eventKind: 1,
        businessKey: '42',
        status: 3,
        outboxId: null,
        reasonCode: 'TenantUnresolved',
        eventJson: '{}',
        createdDate: '2026-11-17T09:00:00Z',
      },
    ],
  }),
]

function status(patch: Record<string, unknown> = {}): Record<string, unknown> {
  return {
    engine: {
      reachable: true,
      authenticated: true,
      version: '3.2.0',
      roundTripMilliseconds: 12,
      problem: null,
    },
    load: { activeInstances: 4, completedLastDay: 9, openIncidents: 2 },
    backlog: [
      {
        topic: 'jube.step.a',
        waiting: 3,
        locked: 1,
        oldestWaiting: '2026-11-17T09:00:00Z',
        oldestWaitingSeconds: 90,
      },
      {
        topic: 'jube.step.b',
        waiting: 0,
        locked: 0,
        oldestWaiting: null,
        oldestWaitingSeconds: null,
      },
    ],
    outbox: { pending: 1, processing: 0, done: 8, dead: 2, oldestPendingSeconds: 30 },
    steps: { completed: 5, modelledErrors: 1, failed: 2, running: 1, unacknowledged: 0 },
    emissions: { recorded: 11, failed: 1, skipped: 2 },
    enabledHooks: 3,
    definitions: [
      {
        definitionKey: 'review',
        approvedVersion: 2,
        instancesStarted: 7,
        lastStarted: '2026-11-17T09:00:00Z',
      },
    ],
    metrics: {
      since: '2026-11-17T08:00:00Z',
      instancesStarted: 7,
      stepsCompleted: 5,
      stepsModelledError: 1,
      stepsFailed: 2,
      eventsDone: 8,
      eventsDeferred: 1,
      eventsRetried: 0,
      eventsDead: 2,
    },
    ...patch,
  }
}

const dead = {
  id: 41,
  eventKind: 1,
  businessKey: 'case-9',
  status: 4,
  attempts: 8,
  reasonCode: 'NotApproved',
  createdDate: '2026-11-17T09:00:00Z',
  nextAttemptDate: '2026-11-17T09:00:00Z',
  hooksMatched: null,
  hooksFired: null,
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('ProcessStatusPage', () => {
  it('denies someone without permission 86 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([])
    harness = await mountWith(ProcessStatusPage, {})

    expect(harness.byTestId('status-denied')).not.toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/ProcessMonitoring'))).toEqual([])
  })

  it('shows the engine, load, backlog, queue, steps, definitions and counters', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86], landlord: false })
    api = stubApi([
      ['GET', /\/Status$/, () => ({ status: 200, body: status() })],
      emissionRoute,
      ['GET', /\/Outbox\/ByStatusId\/4$/, () => ({ status: 200, body: [dead] })],
    ])
    harness = await mountWith(ProcessStatusPage, {})

    expect(harness.byTestId('status-engine')?.textContent).toContain('3.2.0')
    expect(harness.byTestId('status-load')?.textContent).toContain('9')
    expect(harness.byTestId('status-backlog')?.textContent).toContain('jube.step.a')
    expect(harness.byTestId('status-queue')?.textContent).toContain('30')
    expect(harness.byTestId('status-steps')?.textContent).toContain('5')
    expect(harness.byTestId('status-definitions')?.textContent).toContain('review')
    expect(harness.byTestId('status-metrics')?.textContent).toContain('7')
    expect(harness.byTestId('status-dead')?.textContent).toContain('NotApproved')
    expect(harness.byTestId('status-emissions')?.textContent).toContain('TenantUnresolved')
    expect(harness.byTestId('status-emissions')?.textContent).toContain('11')
  })

  it('lists the decisions waiting for approval for someone who can read cases and asks nothing without that', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86, 1], landlord: false })
    api = stubApi([
      ['GET', /\/Status$/, () => ({ status: 200, body: status() })],
      emissionRoute,
      ['GET', /\/api\/CaseDecisionRequest\/Waiting$/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(ProcessStatusPage, {})

    expect(harness.byTestId('decision-waiting-count')?.textContent).toBe('0')
    expect(api.calls.some((c) => c.path === '/api/CaseDecisionRequest/Waiting')).toBe(true)

    harness.unmount()
    harness = undefined
    api.restore()

    me.mockResolvedValue({ userName: 'x', permissions: [86], landlord: false })
    api = stubApi([['GET', /\/Status$/, () => ({ status: 200, body: status() })], emissionRoute])
    harness = await mountWith(ProcessStatusPage, {})

    expect(harness.byTestId('decision-waiting-count')).toBeNull()
    expect(api.calls.some((c) => c.path.includes('/Waiting'))).toBe(false)
  })

  it('moves to the instance search through the spine when there are open incidents', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86], landlord: false })
    api = stubApi([['GET', /\/Status$/, () => ({ status: 200, body: status() })], emissionRoute])

    const open = vi.fn()

    harness = await mountWith(ProcessStatusPage, {
      instances: { href: '/admin/processes?path=section%3Asearch', open },
    })

    const link = harness.byTestId('status-view-instances') as HTMLAnchorElement

    expect(link.getAttribute('href')).toBe('/admin/processes?path=section%3Asearch')

    await click('status-view-instances')

    expect(open).toHaveBeenCalledOnce()

    harness.unmount()
    harness = undefined
    api.restore()

    api = stubApi([
      [
        'GET',
        /\/Status$/,
        () => ({
          status: 200,
          body: status({ load: { activeInstances: 4, completedLastDay: 9, openIncidents: 0 } }),
        }),
      ],
      emissionRoute,
    ])
    harness = await mountWith(ProcessStatusPage, {
      instances: { href: '/admin/processes?path=section%3Asearch', open },
    })

    expect(harness.byTestId('status-view-instances')).toBeNull()
  })

  it('names each approved process by its display name in the definitions list and falls back to its key', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86], landlord: false })

    const named = status()

    named.definitions = [
      {
        definitionKey: 'review',
        definitionName: 'Approve a change',
        approvedVersion: 2,
        instancesStarted: 7,
        lastStarted: null,
      },
      { definitionKey: 'bare-key', approvedVersion: 1, instancesStarted: 1, lastStarted: null },
    ]
    api = stubApi([
      ['GET', /\/Status$/, () => ({ status: 200, body: named })],
      emissionRoute,
      ['GET', /\/Outbox\/ByStatusId\/4$/, () => ({ status: 200, body: [dead] })],
    ])
    harness = await mountWith(ProcessStatusPage, {})

    const text = harness.byTestId('status-definitions')?.textContent ?? ''

    expect(text).toContain('Approve a change')
    expect(text).toContain('bare-key')
  })

  it('lists each process with its steps and links the counts to the search page', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86, 82], landlord: false })
    api = stubApi([
      ['GET', /\/Status$/, () => ({ status: 200, body: status() })],
      emissionRoute,
      [
        'GET',
        /\/api\/ProcessSearch\/Statistics$/,
        () => ({
          status: 200,
          body: [
            {
              definitionKey: 'review',
              definitionName: 'Review',
              stepName: '',
              running: 3,
              completedLast24Hours: 4,
              overdue: 1,
              incidents: 0,
              averageMinutesInStep: null,
            },
            {
              definitionKey: 'review',
              definitionName: 'Review',
              stepName: 'Approve',
              running: 2,
              completedLast24Hours: 0,
              overdue: 1,
              incidents: 0,
              averageMinutesInStep: 12.4,
            },
          ],
        }),
      ],
    ])
    harness = await mountWith(ProcessStatusPage, {})

    const section = harness.byTestId('status-processes')!

    expect(section.textContent).toContain('Review')
    expect(section.textContent).toContain('Approve')
    expect(section.textContent).toContain('12 min')

    const links = [...section.querySelectorAll('a')].map((a) => JSON.parse(a.getAttribute('href')!))

    expect(links).toContainEqual({
      name: 'adminProcessInstances',
      query: { definitionKey: 'review', stepKey: 'Approve', overdue: 'true' },
    })
    expect(links).toContainEqual({
      name: 'adminProcessInstances',
      query: { definitionKey: 'review', stepKey: 'Approve' },
    })
    expect(section.querySelectorAll('a').length).toBe(4)
  })

  it('does not ask for the statistics without permission 82', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86], landlord: false })
    api = stubApi([['GET', /\/Status$/, () => ({ status: 200, body: status() })], emissionRoute])
    harness = await mountWith(ProcessStatusPage, {})

    expect(harness.byTestId('status-processes')).toBeNull()
    expect(api.calls.some((c) => c.path.includes('/ProcessSearch'))).toBe(false)
  })

  it('offers requeue only to someone who also holds permission 84', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86], landlord: false })
    api = stubApi([
      ['GET', /\/Status$/, () => ({ status: 200, body: status() })],
      emissionRoute,
      ['GET', /\/Outbox\/ByStatusId\/4$/, () => ({ status: 200, body: [dead] })],
    ])
    harness = await mountWith(ProcessStatusPage, {})

    expect(harness.byTestId('requeue-41')).toBeNull()
  })

  it('requeues a dead event for an administrator', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86, 84], landlord: false })
    api = stubApi([
      ['GET', /\/Status$/, () => ({ status: 200, body: status() })],
      emissionRoute,
      ['GET', /\/Outbox\/ByStatusId\/4$/, () => ({ status: 200, body: [dead] })],
      ['POST', /\/Outbox\/41\/Requeue$/, () => ({ status: 204 })],
    ])
    harness = await mountWith(ProcessStatusPage, {})
    await click('requeue-41')

    expect(
      api.calls.some((c) => c.method === 'POST' && c.path.endsWith('/Outbox/41/Requeue')),
    ).toBe(true)
  })

  it('says so in words when the engine is down and shows no load', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/Status$/,
        () => ({
          status: 200,
          body: status({
            engine: {
              reachable: false,
              authenticated: false,
              version: null,
              roundTripMilliseconds: 5,
              problem: 'The engine could not be reached.',
            },
            load: null,
            backlog: [],
          }),
        }),
      ],
      ['GET', /\/Outbox/, () => ({ status: 200, body: [] })],
    ])
    harness = await mountWith(ProcessStatusPage, {})

    expect(harness.byTestId('status-problem')?.textContent).toContain('could not be reached')
    expect(harness.byTestId('status-load')?.textContent).not.toContain('Running instances')
  })

  it('shows a plain failure when the status cannot be loaded', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [86], landlord: false })
    api = stubApi([['GET', /\/Status$/, () => ({ status: 500 })]])
    harness = await mountWith(ProcessStatusPage, {})

    expect(harness.byTestId('status-failed')).not.toBeNull()
  })
})

describe('status helpers', () => {
  it('expresses waits in the largest sensible unit', () => {
    expect(duration(45)).toEqual({ unit: 'seconds', value: 45 })
    expect(duration(600)).toEqual({ unit: 'minutes', value: 10 })
    expect(duration(7200)).toEqual({ unit: 'hours', value: 2 })
    expect(duration(400000)).toEqual({ unit: 'days', value: 5 })
    expect(duration(-3)).toEqual({ unit: 'seconds', value: 0 })
  })

  it('needs both reachability and accepted credentials to call the engine healthy', () => {
    const base = {
      reachable: true,
      authenticated: true,
      version: null,
      roundTripMilliseconds: 1,
      problem: null,
    }

    expect(engineHealthy(base)).toBe(true)
    expect(engineHealthy({ ...base, authenticated: false })).toBe(false)
    expect(engineHealthy({ ...base, reachable: false })).toBe(false)
  })

  it('judges whether the worker keeps up by the oldest wait', () => {
    const row = (oldestWaitingSeconds: number | null) => ({
      topic: 't',
      waiting: 1,
      locked: 0,
      oldestWaiting: null,
      oldestWaitingSeconds,
    })

    expect(keepingUp([row(10), row(null)], 60)).toBe(true)
    expect(keepingUp([row(10), row(90)], 60)).toBe(false)
  })
})
