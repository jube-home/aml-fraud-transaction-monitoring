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
import { createMemoryHistory, createRouter } from 'vue-router'
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import {
  buildTree,
  duration,
  filterQuery,
  emptyFilter,
  flattenTree,
  filterableHealthFlags,
  healthFlagIds,
  layoutPath,
  pollInterval,
  stopReasonIds,
  stopReasons,
  tokens,
  type RunDetail,
  type RunList,
  type RunNode,
  type RunPath,
  type RunRow,
} from '../askJoobyRunMonitorApi'
import RunDetailPage from '../RunDetailPage.vue'
import RunMonitorPage from '../RunMonitorPage.vue'
import RunPathView from '../RunPathView.vue'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-askjooby-runs-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `runs-${action}-action-${row.rootRunId}`,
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

function row(patch: Partial<RunRow> = {}): RunRow {
  return {
    rootRunId: 11,
    tenantRegistryId: 1,
    tenantName: null,
    createdUser: 'analyst',
    createdDate: '2026-11-19T10:00:00Z',
    lastActivityDate: '2026-11-19T10:00:30Z',
    ask: 'How many cases are open?',
    agent: 'general',
    routingStage: 'Embedding',
    stateId: 2,
    stopReasonId: 1,
    stopReason: 'Completed',
    durationMs: 12_500,
    inputTokens: 3500,
    outputTokens: 250,
    cachedInputTokens: 1400,
    cost: 0.25,
    agents: 2,
    toolCalls: 4,
    modelCalls: 5,
    planSteps: 3,
    planStepsDelegated: 2,
    offPlan: 0,
    health: [],
    settingsStamp: 'ab12cd34',
    stopRequestedDate: null,
    healthLevel: 'OnTrack',
    healthEffort: 'Proportionate',
    peakHealthLevel: 'OnTrack',
    peakHealthEffort: 'Proportionate',
    processInstanceId: null,
    ...patch,
  }
}

function list(rows: RunRow[], patch: Partial<RunList> = {}): RunList {
  return {
    canControl: false,
    landlord: false,
    liveCount: 0,
    hasMore: false,
    nextAfterId: null,
    rows,
    ...patch,
  }
}

const path: RunPath = {
  hasPlan: true,
  stepStatusFromEvents: false,
  revisions: [],
  steps: [
    {
      number: 1,
      step: 'Count the cases',
      specialist: 'case-analyst-summary-statistics',
      stable: 'case-analyst',
      check: 'n',
      statusId: 1,
      delegations: 1,
    },
    {
      number: 2,
      step: 'Look at the trend',
      specialist: 'case-analyst-trend',
      stable: 'case-analyst',
      check: 't',
      statusId: 2,
      delegations: 0,
    },
  ],
  items: [
    {
      sequence: 1,
      kindId: 1,
      name: '1',
      runId: null,
      toolCallId: null,
      statusId: 1,
      durationMs: null,
      startedDate: '2026-11-19T10:00:00Z',
      alignment: 'None',
      planStepNumber: null,
      descendants: 0,
    },
    {
      sequence: 2,
      kindId: 3,
      name: 'case-analyst',
      runId: 12,
      toolCallId: null,
      statusId: 1,
      durationMs: 4000,
      startedDate: '2026-11-19T10:00:05Z',
      alignment: 'OnPlan',
      planStepNumber: 1,
      descendants: 0,
    },
    {
      sequence: 3,
      kindId: 3,
      name: 'stray',
      runId: 13,
      toolCallId: null,
      statusId: 1,
      durationMs: 1000,
      startedDate: '2026-11-19T10:00:09Z',
      alignment: 'OffPlan',
      planStepNumber: null,
      descendants: 0,
    },
  ],
  marker: { sequence: 3, reason: 'UnplannedSpecialist', subject: 'stray', outcome: 'WallClock' },
}

function node(patch: Partial<RunNode>): RunNode {
  return {
    runId: 11,
    parentRunId: null,
    agent: 'general',
    depth: 0,
    stateId: 2,
    durationMs: 1000,
    createdDate: '2026-11-19T10:00:00Z',
    inputTokens: 10,
    outputTokens: 5,
    cachedInputTokens: 0,
    toolCalls: 1,
    modelCalls: 1,
    task: 'ask',
    result: 'answer',
    truncated: false,
    alignment: 'None',
    planStepNumber: null,
    ...patch,
  }
}

function detail(patch: Partial<RunDetail> = {}): RunDetail {
  return {
    summary: row({
      health: ['OffPlan', 'WrapUp'],
      offPlan: 1,
      stateId: 3,
      stopReason: 'WallClock',
      stopReasonId: 4,
    }),
    canControl: false,
    payloadLimit: 500,
    nodes: [
      node({}),
      node({
        runId: 12,
        parentRunId: 11,
        depth: 1,
        agent: 'case-analyst',
        alignment: 'OnPlan',
        planStepNumber: 1,
      }),
      node({ runId: 13, parentRunId: 11, depth: 1, agent: 'stray', alignment: 'OffPlan' }),
    ],
    toolCalls: [
      {
        id: 5,
        runId: 11,
        tool: 'RunSqlQuery',
        statusId: 1,
        durationMs: 20,
        createdDate: '2026-11-19T10:00:01Z',
        arguments: '{"sql":"SELECT 1"}',
        result: 'cut result',
        truncated: true,
      },
      {
        id: 6,
        runId: 12,
        tool: 'SearchRag',
        statusId: 2,
        durationMs: 30,
        createdDate: '2026-11-19T10:00:06Z',
        arguments: '{}',
        result: 'x',
        truncated: false,
      },
    ],
    modelCalls: [],
    findings: [{ flag: 'OffPlan', runId: 13, subject: 'stray', count: 1 }],
    guardRejections: [],
    path,
    events: [],
    turnHealth: {
      level: 'Watching',
      effort: 'Heavy',
      advice: 'StopDelegating',
      summary: 'Watching, effort Heavy.',
      reasons: [
        { code: 'OffPlanSpawns', severity: 'Watching', value: 1, limit: 0, text: '', subject: '' },
        {
          code: 'EffortRagSearches',
          severity: 'Watching',
          value: 7,
          limit: 6,
          text: '',
          subject: '',
        },
      ],
      meters: [{ key: 'RagSearches', used: 7, limit: 64, percent: 10 }],
      peakLevel: 'OffTrack',
      peakEffort: 'Heavy',
    },
    ...patch,
  }
}

async function routerAt(location: string) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      {
        path: '/administration/ask-jooby/runs',
        name: 'adminAskJoobyRuns',
        component: { template: '<div/>' },
      },
      {
        path: '/administration/ask-jooby/runs/:rootRunId',
        name: 'adminAskJoobyRun',
        component: { template: '<div/>' },
      },
      {
        path: '/administration/processes/instances/:id',
        name: 'adminProcessInstance',
        component: { template: '<div/>' },
      },
    ],
  })

  await router.push(location)
  await router.isReady()

  return router
}

function listRoutes(body: RunList): StubRoute[] {
  return [['POST', /\/api\/AskJoobyRunMonitor$/, () => ({ status: 200, body })]]
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

describe('askJoobyRunMonitorApi helpers', () => {
  it('builds the request from only the filters that were filled in', () => {
    expect(filterQuery(emptyFilter, null)).toEqual({})
    expect(
      filterQuery(
        {
          ...emptyFilter,
          state: 1,
          stopReason: 4,
          health: 8,
          agent: ' general ',
          minTokens: '4000',
          minDurationSeconds: 'x',
          tenant: '5',
        },
        42,
      ),
    ).toEqual({
      stateId: 1,
      stopReasonId: 4,
      healthFlagId: 8,
      agent: 'general',
      minTokens: 4000,
      tenantRegistryId: 5,
      afterId: 42,
    })
  })

  it('polls only while a live filter or live row is present', () => {
    expect(pollInterval(undefined, emptyFilter)).toBe(false)
    expect(pollInterval(list([row()]), emptyFilter)).toBe(false)
    expect(pollInterval(list([row({ stateId: 1 })]), emptyFilter)).toBe(3000)
    expect(pollInterval(undefined, { ...emptyFilter, state: 1 })).toBe(3000)
  })

  it('does not poll for a state other than live', () => {
    expect(pollInterval(undefined, { ...emptyFilter, state: 2 })).toBe(false)
  })

  it('carries the identifier the server defines for every stop reason and filterable health badge', () => {
    expect(Object.values(stopReasonIds).sort((a, b) => a - b)).toEqual([
      2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17,
    ])
    expect(stopReasons.map((reason) => stopReasonIds[reason])).toEqual(
      stopReasons.map((_, index) => index + 2),
    )
    expect(healthFlagIds.RetryLoop).toBe(1)
    expect(healthFlagIds.NotWhatIAsked).toBe(8192)

    for (const flag of filterableHealthFlags) {
      const id = healthFlagIds[flag]

      expect(id > 0 && (id & (id - 1)) === 0).toBe(true)
    }
  })

  it('formats durations and token counts', () => {
    expect(duration(null)).toBe('')
    expect(duration(450)).toBe('450 ms')
    expect(duration(12_500)).toBe('12.5 s')
    expect(duration(125_000)).toBe('2 min 5 s')
    expect(tokens(950)).toBe('950')
    expect(tokens(3500)).toBe('3.5k')
    expect(tokens(2_400_000)).toBe('2.4M')
  })

  it('nests nodes under their parent in order', () => {
    const tree = buildTree([
      node({}),
      node({ runId: 12, parentRunId: 11, depth: 1 }),
      node({ runId: 14, parentRunId: 12, depth: 2 }),
    ])

    expect(tree).toHaveLength(1)
    expect(flattenTree(tree).map((n) => n.runId)).toEqual([11, 12, 14])
  })

  it('places an item under its plan step, puts off plan items in their own lane and finds the marker', () => {
    const layout = layoutPath(path)
    const under = layout.items.find((entry) => entry.item.sequence === 2)!
    const off = layout.items.find((entry) => entry.item.sequence === 3)!
    const first = layout.steps[0]!

    const flow = layout.items.find((entry) => entry.item.sequence === 1)!

    expect(under.lane).toBe('plan')
    expect(under.x).toBe(first.x + first.width / 2)
    expect(flow.lane).toBe('flow')
    expect(flow.y).toBeGreaterThan(under.y)
    expect(off.lane).toBe('off')
    expect(off.y).toBeGreaterThan(flow.y)
    expect(layout.markerX).toBe(off.x)
    expect(layout.offY).toBe(off.y)
  })

  it('has no marker for a turn that never left its plan', () => {
    expect(layoutPath({ ...path, marker: null }).markerX).toBeNull()
    expect(
      layoutPath({
        hasPlan: false,
        stepStatusFromEvents: false,
        revisions: [],
        steps: [],
        items: [],
        marker: null,
      }).steps,
    ).toEqual([])
  })

  it('widens the picture so that many tool calls never overlap', () => {
    const many = Array.from({ length: 20 }, (_, index) => ({
      ...path.items[0]!,
      sequence: index + 1,
      kindId: 2 as const,
    }))
    const layout = layoutPath({ ...path, items: many, marker: null })
    const xs = layout.items.map((entry) => entry.x)

    expect(layout.width).toBeGreaterThan(900)
    expect(new Set(xs).size).toBe(20)
    expect(Math.min(...xs.slice(1).map((x, index) => x - xs[index]!))).toBeGreaterThanOrEqual(100)
  })
})

describe('RunMonitorPage', () => {
  it('denies someone without permission 89 or 90 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi(listRoutes(list([])))
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    expect(harness.byTestId('runs-denied')).not.toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/AskJoobyRunMonitor'))).toEqual([])
  })

  it('lists each turn with its excerpt, state, plan progress and health badges', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi(
      listRoutes(
        list(
          [
            row({ health: ['OffPlan', 'RetryLoop'], offPlan: 1 }),
            row({ rootRunId: 12, stateId: 1, stopReason: null, stopReasonId: null }),
          ],
          { liveCount: 1 },
        ),
      ),
    )
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    expect(harness.byTestId('grid-row-11')?.textContent).toContain('How many cases are open?')
    expect(harness.byTestId('grid-row-11')?.textContent).toContain('2/3')
    expect(harness.byTestId('runs-state-12')?.textContent).toContain('Live')
    expect(harness.byTestId('runs-health-11-OffPlan')).not.toBeNull()
    expect(harness.byTestId('runs-health-11-RetryLoop')).not.toBeNull()
    expect(harness.byTestId('runs-live-count')?.textContent).toContain('1')
    expect(harness.byTestId('runs-open-11')?.getAttribute('href')).toBe(
      '/administration/ask-jooby/runs/11',
    )
  })

  it('links a turn started by a process step back to its process instance', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi(listRoutes(list([row({ processInstanceId: 44 }), row({ rootRunId: 12 })])))
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    expect(harness.byTestId('runs-process-11')?.getAttribute('href')).toBe(
      '/administration/processes/instances/44',
    )
    expect(harness.byTestId('runs-process-12')).toBeNull()
  })

  it('shows a tenant column and filter only to a landlord', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: true })
    api = stubApi(listRoutes(list([row({ tenantName: 'Acme' })], { landlord: true })))
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    expect(harness.byTestId('runs-filter-tenant')).not.toBeNull()
    expect(harness.byTestId('grid-row-11')?.textContent).toContain('Acme')
  })

  it('sends the chosen filters when applied and starts again from the newest page', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi(listRoutes(list([row()])))
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    const state = harness.byTestId('runs-filter-state') as HTMLSelectElement

    state.value = '3'
    state.dispatchEvent(new Event('change', { bubbles: true }))
    await harness.settle()
    await click('runs-apply')

    expect(api.calls.some((c) => (c.body as { stateId?: number } | undefined)?.stateId === 3)).toBe(
      true,
    )
  })

  it('pages to older turns with the cursor and back again', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([
      [
        'POST',
        /\/api\/AskJoobyRunMonitor$/,
        (call) =>
          (call.body as { afterId?: number }).afterId === 11
            ? { status: 200, body: list([row({ rootRunId: 10, ask: 'older question' })]) }
            : { status: 200, body: list([row()], { hasMore: true, nextAfterId: 11 }) },
      ],
    ])
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    await click('runs-older')
    expect(harness.byTestId('grid-row-10')?.textContent).toContain('older question')

    await click('runs-newer')
    expect(harness.byTestId('grid-row-11')).not.toBeNull()
  })

  it('opens a turn from its question as a run beat on the same page and keeps the address in the path', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([
      ['GET', /\/api\/AskJoobyRunMonitor\/11(\?.*)?$/, () => ({ status: 200, body: detail() })],
      ...listRoutes(list([row()])),
    ])

    const router = await routerAt('/administration/ask-jooby/runs?keep=1')

    harness = await mountWith(RunMonitorPage, {}, [], [router])

    expect(harness.byTestId('beat-runs')?.getAttribute('data-state')).toBe('working')
    expect(harness.byTestId('beat-run')).toBeNull()

    await click('runs-open-11')

    expect(router.currentRoute.value.name).toBe('adminAskJoobyRuns')
    expect(router.currentRoute.value.query).toEqual({ keep: '1', path: 'run:11' })
    expect(harness.byTestId('beat-run')?.getAttribute('data-state')).toBe('working')
    expect(harness.byTestId('beat-run')?.textContent).toContain('11')
    expect(harness.byTestId('beat-run')?.textContent).toContain('Wrapped up')
    expect(harness.byTestId('receipt-runs')?.textContent).toContain('1 in total')
    expect(harness.byTestId('run-summary')?.textContent).toContain('How many cases are open?')
    expect(harness.byTestId('run-back')).toBeNull()

    await click('run-story-back')

    expect(router.currentRoute.value.query).toEqual({ keep: '1' })
    expect(harness.byTestId('beat-run')).toBeNull()
    expect(harness.byTestId('grid-row-11')).not.toBeNull()
  })

  it('opens a turn from the row action and returns to the list from the receipt', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([
      ['GET', /\/api\/AskJoobyRunMonitor\/11(\?.*)?$/, () => ({ status: 200, body: detail() })],
      ...listRoutes(list([row()])),
    ])
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    await click('runs-open-action-11')

    expect(harness.byTestId('run-summary')).not.toBeNull()

    await click('receipt-runs')

    expect(harness.byTestId('beat-run')).toBeNull()
    expect(harness.byTestId('grid-row-11')).not.toBeNull()
  })

  it('goes straight to the run beat when the address names a run', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([
      ['GET', /\/api\/AskJoobyRunMonitor\/11(\?.*)?$/, () => ({ status: 200, body: detail() })],
      ...listRoutes(list([row()])),
    ])
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs?path=run:11')],
    )

    expect(harness.byTestId('beat-run')?.getAttribute('data-state')).toBe('working')
    expect(harness.byTestId('run-summary')).not.toBeNull()
    expect(harness.byTestId('grid-row-11')).toBeNull()
  })

  it('keeps the applied filter when a turn is opened and the list is shown again', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([
      ['GET', /\/api\/AskJoobyRunMonitor\/11(\?.*)?$/, () => ({ status: 200, body: detail() })],
      ...listRoutes(list([row()])),
    ])
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    const state = harness.byTestId('runs-filter-state') as HTMLSelectElement

    state.value = '3'
    state.dispatchEvent(new Event('change', { bubbles: true }))
    await harness.settle()
    await click('runs-apply')
    await click('runs-open-11')
    await click('run-story-back')

    expect((harness.byTestId('runs-filter-state') as HTMLSelectElement).value).toBe('3')
  })

  it('says so when nothing matches', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi(listRoutes(list([])))
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    expect(harness.byTestId('runs-empty')).not.toBeNull()
  })
})

describe('RunPathView', () => {
  it('renders each plan step with its status, the delegations and the left the plan note', async () => {
    harness = await mountWith(RunPathView, { path })

    expect(harness.byTestId('path-step-1')?.textContent).toContain('handed over')
    expect(harness.byTestId('path-step-2')?.textContent).toContain('no evidence')
    expect(harness.byTestId('path-item-3')).not.toBeNull()
    expect(harness.byTestId('path-marker-line')).not.toBeNull()
    expect(harness.byTestId('path-marker')?.textContent).toContain('stray')
    expect(harness.byTestId('path-marker')?.textContent).toContain('the plan did not name it')
    expect(harness.byTestId('path-no-plan')).toBeNull()
  })

  it('shows the status the agent recorded, each plan revision with its reason, and a refusal', async () => {
    const recorded: RunPath = {
      ...path,
      stepStatusFromEvents: true,
      revisions: [
        { number: 1, createdDate: null, accepted: true, steps: [], reason: null, replan: false },
        {
          number: 2,
          createdDate: null,
          accepted: true,
          steps: [],
          reason: 'The source has nothing',
          replan: true,
        },
      ],
      steps: [
        {
          number: 1,
          step: 'Find it',
          specialist: null,
          stable: null,
          check: 'n',
          statusId: 5,
          delegations: 0,
        },
        {
          number: 2,
          step: 'Check it',
          specialist: null,
          stable: null,
          check: 'n',
          statusId: 4,
          delegations: 0,
        },
        {
          number: 3,
          step: 'Explain it',
          specialist: null,
          stable: null,
          check: 'n',
          statusId: 6,
          delegations: 0,
        },
      ],
      items: [
        ...path.items,
        {
          sequence: 4,
          kindId: 4,
          name: 'ReplanCap',
          runId: null,
          toolCallId: null,
          statusId: 5,
          durationMs: null,
          startedDate: '2026-11-19T10:00:10Z',
          alignment: 'None',
          planStepNumber: null,
          descendants: 0,
        },
      ],
    }

    harness = await mountWith(RunPathView, { path: recorded })

    expect(harness.byTestId('path-step-1')?.textContent).toContain('done')
    expect(harness.byTestId('path-step-2')?.textContent).toContain('in progress')
    expect(harness.byTestId('path-step-3')?.textContent).toContain('blocked')
    expect(harness.byTestId('path-revision-2')?.textContent).toContain('The source has nothing')
    expect(harness.byTestId('path-revision-2')?.textContent).toContain('steps changed')
    expect(harness.byTestId('path-revision-1')?.textContent).not.toContain('steps changed')
    expect(harness.byTestId('path-items')?.textContent).toContain('Plan change refused')
  })

  it('shows a returned step, and a refused repeat and a held back specialist named for the specialist with the reason', async () => {
    const recorded: RunPath = {
      ...path,
      stepStatusFromEvents: true,
      revisions: [],
      steps: [
        {
          number: 1,
          step: 'Find it',
          specialist: 'case-analyst',
          stable: null,
          check: 'n',
          statusId: 8,
          delegations: 1,
        },
      ],
      items: [
        {
          sequence: 1,
          kindId: 5,
          name: 'case-analyst',
          runId: null,
          toolCallId: null,
          statusId: 6,
          durationMs: null,
          startedDate: '2026-11-19T10:00:10Z',
          alignment: 'Repeat',
          planStepNumber: null,
          descendants: 0,
        },
        {
          sequence: 2,
          kindId: 5,
          name: 'web-researcher',
          runId: null,
          toolCallId: null,
          statusId: 8,
          durationMs: null,
          startedDate: '2026-11-19T10:00:20Z',
          alignment: 'OffPlan',
          planStepNumber: null,
          descendants: 0,
        },
      ],
    }

    harness = await mountWith(RunPathView, { path: recorded })

    expect(harness.byTestId('path-step-1')?.textContent).toContain('reported, to check')
    expect(harness.byTestId('path-items')?.textContent).toContain('case-analyst')
    expect(harness.byTestId('path-items')?.textContent).toContain('Repeat task, not sent again')
    expect(harness.byTestId('path-items')?.textContent).toContain('web-researcher')
    expect(harness.byTestId('path-items')?.textContent).toContain('Not in the plan, held back once')
  })

  it('shows no revision list when the steps were reconstructed rather than recorded', async () => {
    harness = await mountWith(RunPathView, { path })

    expect(harness.byTestId('path-revisions')).toBeNull()
  })

  it('says no plan was written and still lists delegations', async () => {
    harness = await mountWith(RunPathView, {
      path: { ...path, hasPlan: false, steps: [], marker: null, items: [path.items[1]!] },
    })

    expect(harness.byTestId('path-no-plan')).not.toBeNull()
    expect(harness.byTestId('path-items')?.textContent).toContain('case-analyst')
    expect(harness.byTestId('path-marker')).toBeNull()
  })
})

describe('RunDetailPage', () => {
  async function open(body: RunDetail, extra: StubRoute[] = []) {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([
      ...extra,
      ['GET', /\/api\/AskJoobyRunMonitor\/11(\?.*)?$/, () => ({ status: 200, body })],
    ])
    harness = await mountWith(
      RunDetailPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs/11')],
    )
  }

  it('shows the summary, the health explanations, the tree and the path', async () => {
    await open(detail())

    expect(harness!.byTestId('run-back')?.getAttribute('href')).toBe(
      '/administration/ask-jooby/runs',
    )

    expect(harness!.byTestId('run-stop-reason')?.textContent).toContain('Time limit')
    expect(harness!.byTestId('run-stamp')?.textContent).toContain('ab12cd34')
    expect(harness!.byTestId('run-health')?.textContent).toContain('Off plan')
    expect(harness!.byTestId('run-health')?.textContent).toContain('A specialist was sent out')
    expect(harness!.byTestId('run-node-12')).not.toBeNull()
    expect(harness!.byTestId('path-view')).not.toBeNull()
  })

  it('shows the prompt additions fingerprint only when the turn started under additions', async () => {
    await open(detail({ summary: row({ promptAdditionsHash: '0123456789abcdef' }) }))

    expect(harness!.byTestId('run-prompt-additions')?.textContent).toContain('0123456789abcdef')

    harness!.unmount()
    harness = undefined
    api?.restore()
    await open(detail({ summary: row({ promptAdditionsHash: null }) }))

    expect(harness!.byTestId('run-prompt-additions')).toBeNull()
  })

  it('says a turn with no flags is healthy', async () => {
    await open(detail({ summary: row() }))

    expect(harness!.byTestId('run-healthy')).not.toBeNull()
  })

  it('narrows the tool calls to the selected run and lets the tree select from the path', async () => {
    await open(detail())
    await click('run-tab-tools')

    expect(harness!.byTestId('run-tool-5')).not.toBeNull()
    expect(harness!.byTestId('run-tool-6')).not.toBeNull()

    await click('run-node-12')

    expect(harness!.byTestId('run-tool-5')).toBeNull()
    expect(harness!.byTestId('run-tool-6')).not.toBeNull()
  })

  it('offers the full payload only to someone who can control runs', async () => {
    await open(detail())
    await click('run-tab-tools')

    expect(harness!.byTestId('run-tool-full-5')).toBeNull()
  })

  it('fetches the full payload on request for a controller', async () => {
    await open(detail({ canControl: true }), [
      [
        'GET',
        /\/ToolCalls\/5$/,
        () => ({
          status: 200,
          body: {
            id: 5,
            runId: 11,
            tool: 'RunSqlQuery',
            statusId: 1,
            durationMs: 20,
            createdDate: null,
            arguments: '{"sql":"SELECT 1"}',
            result: 'the whole result',
            truncated: false,
          },
        }),
      ],
    ])
    await click('run-tab-tools')
    await click('run-tool-full-5')

    expect(harness!.byTestId('run-tool-5')?.textContent).toContain('the whole result')
    expect(harness!.byTestId('run-tool-full-5')).toBeNull()
  })

  it('shows the stop and steer controls only to a controller of a live turn', async () => {
    await open(detail({ canControl: false, summary: row({ stateId: 1 }) }))

    expect(harness!.byTestId('run-controls')).toBeNull()

    harness!.unmount()
    harness = undefined
    api?.restore()

    await open(detail({ canControl: true, summary: row({ stateId: 2 }) }))

    expect(harness!.byTestId('run-controls')).toBeNull()

    harness!.unmount()
    harness = undefined
    api?.restore()

    await open(detail({ canControl: true, summary: row({ stateId: 1 }) }))

    expect(harness!.byTestId('run-controls')).not.toBeNull()
  })

  it('asks for confirmation before it stops a live turn, then posts the stop', async () => {
    await open(detail({ canControl: true, summary: row({ stateId: 1 }) }), [
      [
        'POST',
        /\/AskJoobyRunMonitor\/11\/Stop$/,
        () => ({
          status: 200,
          body: { rootRunId: 11, outcome: 'Accepted', stateId: 1, stopReason: null },
        }),
      ],
    ])

    await click('run-stop')

    expect(api!.calls.some((call) => call.method === 'POST')).toBe(false)
    expect(harness!.byTestId('run-stop-confirm-text')?.textContent).toContain('Stop this turn?')

    await click('run-stop-confirm')

    expect(
      api!.calls.filter((call) => call.method === 'POST' && call.path.endsWith('/11/Stop')),
    ).toHaveLength(1)
    expect(harness!.byTestId('run-stop-confirm')).toBeNull()
  })

  it('cancelling the confirmation sends nothing', async () => {
    await open(detail({ canControl: true, summary: row({ stateId: 1 }) }))

    await click('run-stop')
    await click('run-stop-cancel')

    expect(api!.calls.some((call) => call.method === 'POST')).toBe(false)
    expect(harness!.byTestId('run-stop')).not.toBeNull()
  })

  it('offers a force stop once a stop has been requested', async () => {
    await open(
      detail({
        canControl: true,
        summary: row({ stateId: 1, stopRequestedDate: '2026-11-19T10:00:20Z' }),
      }),
    )

    expect(harness!.byTestId('run-stopping')).not.toBeNull()
    expect(harness!.byTestId('run-stop')?.textContent).toContain('Force stop')

    await click('run-stop')

    expect(harness!.byTestId('run-stop-confirm-text')?.textContent).toContain('Force this turn')
  })

  it('posts the guidance text to the steer endpoint and clears the box', async () => {
    await open(detail({ canControl: true, summary: row({ stateId: 1 }) }), [
      [
        'POST',
        /\/AskJoobyRunMonitor\/11\/Steer$/,
        () => ({
          status: 200,
          body: { rootRunId: 11, outcome: 'Accepted', stateId: 1, stopReason: null },
        }),
      ],
    ])

    const send = harness!.byTestId('run-steer-send') as HTMLButtonElement

    expect(send.disabled).toBe(true)

    const box = harness!.byTestId('run-steer-text') as HTMLTextAreaElement

    box.value = 'focus on the last 30 days'
    box.dispatchEvent(new Event('input'))
    await harness!.settle()
    await click('run-steer-send')

    const posted = api!.calls.find(
      (call) => call.method === 'POST' && call.path.endsWith('/11/Steer'),
    )

    expect(posted?.body).toEqual({ text: 'focus on the last 30 days' })
    expect((harness!.byTestId('run-steer-text') as HTMLTextAreaElement).value).toBe('')
  })

  it('lists what was done to the turn in the events tab', async () => {
    await open(
      detail({
        events: [
          {
            id: 1,
            kindId: 9,
            detail: null,
            createdUser: 'admin',
            createdDate: '2026-11-19T10:00:10Z',
          },
          {
            id: 2,
            kindId: 8,
            detail: '{"outcome":"graceful"}',
            createdUser: 'admin',
            createdDate: '2026-11-19T10:00:20Z',
          },
        ],
      }),
    )
    await click('run-tab-events')

    expect(harness!.byTestId('run-event-1')?.textContent).toContain('Guidance sent')
    expect(harness!.byTestId('run-event-2')?.textContent).toContain('Stop requested')
  })

  it('shows how the turn was routed and what a conversation summary did or failed to do', async () => {
    await open(
      detail({
        summary: row({ agent: 'model-risk', routingStage: 'Conversation' }),
        events: [
          {
            id: 3,
            kindId: 15,
            detail: '{"messages":64,"kept":6}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:05:00Z',
          },
          {
            id: 4,
            kindId: 14,
            detail: '{"reason":"Timeout","messages":64,"timeoutSeconds":60}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:06:00Z',
          },
          {
            id: 5,
            kindId: 14,
            detail: '{"reason":"EmptySummary","messages":64}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:07:00Z',
          },
        ],
      }),
    )

    expect(harness!.byTestId('run-routing')?.textContent).toContain(
      'Routed to model-risk as a follow up',
    )

    await click('run-tab-events')

    expect(harness!.byTestId('run-event-3')?.textContent).toContain('Conversation summarised')
    expect(harness!.byTestId('run-event-note-3')?.textContent).toContain(
      '64 messages summarised, the last 6 kept word for word',
    )
    expect(harness!.byTestId('run-event-4')?.textContent).toContain('Summary failed')
    expect(harness!.byTestId('run-event-note-4')?.textContent).toContain(
      'longer than the 60 seconds allowed',
    )
    expect(harness!.byTestId('run-event-note-5')?.textContent).toContain('returned no summary')
  })

  it('names the signals behind each drift detection, the reminder and the limit a soft steer was for', async () => {
    await open(
      detail({
        events: [
          {
            id: 6,
            kindId: 4,
            detail: '{"reason":"IterationCap"}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:05:00Z',
          },
          {
            id: 7,
            kindId: 5,
            detail: '{"signals":["OffPlanSpawns","PlanStalled"],"action":"Steer"}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:06:00Z',
          },
          {
            id: 8,
            kindId: 6,
            detail: '{"signals":["OffPlanSpawns","PlanStalled"],"window":4}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:06:00Z',
          },
          {
            id: 9,
            kindId: 5,
            detail: '{"signals":["NoNewEvidence"],"action":"Stop"}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:07:00Z',
          },
        ],
      }),
    )

    await click('run-tab-events')

    expect(harness!.byTestId('run-event-6')?.textContent).toContain('Told it was nearing a limit')
    expect(harness!.byTestId('run-event-note-6')?.textContent).toContain('Close to: call limit.')
    expect(harness!.byTestId('run-event-7')?.textContent).toContain('Moved away from the request')
    expect(harness!.byTestId('run-event-note-7')?.textContent).toContain(
      'a specialist the plan did not name, the plan not moving',
    )
    expect(harness!.byTestId('run-event-8')?.textContent).toContain('Reminded of the request')
    expect(harness!.byTestId('run-event-note-8')?.textContent).toContain(
      'The turn was reminded of the request.',
    )
    expect(harness!.byTestId('run-event-note-9')?.textContent).toContain(
      'The turn was ended and answered from the evidence it had.',
    )
  })

  it('describes the verdict on whether the answer addressed the request, the flag and the turn it continued', async () => {
    await open(
      detail({
        events: [
          {
            id: 10,
            kindId: 16,
            detail: '{"addresses":"Partial","unaddressedSteps":[2,3],"hadPlan":true}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:05:00Z',
          },
          {
            id: 11,
            kindId: 16,
            detail: '{"addresses":"Yes","unaddressedSteps":[],"hadPlan":false}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:06:00Z',
          },
          {
            id: 12,
            kindId: 13,
            detail: '{"messageId":57,"label":"NotWhatIAsked"}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:07:00Z',
          },
          {
            id: 13,
            kindId: 12,
            detail: '{"fromRunId":9,"stopReason":"WallClock","planSteps":3,"viaPhrase":false}',
            createdUser: 'analyst',
            createdDate: '2026-11-19T10:08:00Z',
          },
        ],
      }),
    )

    await click('run-tab-events')

    expect(harness!.byTestId('run-event-10')?.textContent).toContain(
      'Answer checked against the request',
    )
    expect(harness!.byTestId('run-event-note-10')?.textContent).toContain(
      'The answer addressed only part of the request.',
    )
    expect(harness!.byTestId('run-event-note-10')?.textContent).toContain(
      'Plan steps not addressed: 2, 3.',
    )
    expect(harness!.byTestId('run-event-note-11')?.textContent).toContain(
      'The answer addressed the request.',
    )
    expect(harness!.byTestId('run-event-note-11')?.textContent).not.toContain(
      'Plan steps not addressed',
    )
    expect(harness!.byTestId('run-event-12')?.textContent).toContain('Flagged: not what was asked')
    expect(harness!.byTestId('run-event-note-12')?.textContent).toContain('message 57')
    expect(harness!.byTestId('run-event-13')?.textContent).toContain('Continued an earlier turn')
    expect(harness!.byTestId('run-event-note-13')?.textContent).toContain('Continued turn 9')
    expect(harness!.byTestId('run-event-note-13')?.textContent).toContain('WallClock')
    expect(harness!.byTestId('run-event-note-13')?.textContent).toContain(
      '3 plan steps carried over',
    )
  })

  it('shows the Off ask and Not what I asked badges on a turn and offers them as filters', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi(listRoutes(list([row({ health: ['OffAsk', 'NotWhatIAsked'] })])))
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    expect(harness.byTestId('runs-health-11-OffAsk')?.textContent).toContain('Off ask')
    expect(harness.byTestId('runs-health-11-OffAsk')?.className).toContain('badge-warning')
    expect(harness.byTestId('runs-health-11-NotWhatIAsked')?.textContent).toContain(
      'Not what I asked',
    )

    const options = [...harness.byTestId('runs-filter-health')!.querySelectorAll('option')].map(
      (o) => o.textContent,
    )

    expect(options).toContain('Off ask')
    expect(options).toContain('Not what I asked')
  })

  it('says the turn could not be loaded when the server refuses', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([['GET', /\/api\/AskJoobyRunMonitor\/11/, () => ({ status: 404 })]])
    harness = await mountWith(
      RunDetailPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs/11')],
    )

    expect(harness.byTestId('run-failed')).not.toBeNull()
  })
})

describe('turn health on the runs monitor', () => {
  it('shows the level and the effort of each turn in the list, and the peak when it was worse', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi(
      listRoutes(
        list([
          row({ rootRunId: 21 }),
          row({
            rootRunId: 22,
            healthLevel: 'Watching',
            healthEffort: 'Extreme',
            peakHealthLevel: 'OffTrack',
            peakHealthEffort: 'Extreme',
          }),
        ]),
      ),
    )
    harness = await mountWith(
      RunMonitorPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs')],
    )

    const quiet = harness.byTestId('runs-turn-health-21')?.textContent ?? ''
    const loud = harness.byTestId('runs-turn-health-22')?.textContent ?? ''

    expect(quiet).toContain('On track')
    expect(quiet).not.toContain('effort')
    expect(loud).toContain('Watching')
    expect(loud).toContain('Extreme effort')
    expect(harness.byTestId('grid-row-22')?.textContent).toContain('Peaked at Off track')
    expect(harness.byTestId('grid-row-21')?.textContent).not.toContain('Peaked')
  })

  it('shows the same grade with its reasons and meters on the turn detail', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [89], landlord: false })
    api = stubApi([
      ['GET', /\/api\/AskJoobyRunMonitor\/11(\?.*)?$/, () => ({ status: 200, body: detail() })],
    ])
    harness = await mountWith(
      RunDetailPage,
      {},
      [],
      [await routerAt('/administration/ask-jooby/runs/11')],
    )

    const panel = harness.byTestId('run-turn-health')?.textContent ?? ''

    expect(panel).toContain('Watching')
    expect(panel).toContain('Heavy effort')
    expect(panel).toContain('A specialist was sent out that the plan did not ask for.')
    expect(panel).toContain('7 documentation searches, where 6 is already heavy.')
    expect(panel).toContain('Worst so far: Off track, Heavy effort.')
    expect(harness.byTestId('turn-health-meters')?.textContent).toContain('Documentation searches')
  })
})
