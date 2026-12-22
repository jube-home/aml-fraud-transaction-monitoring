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
import { defineComponent, h } from 'vue'
import { mountWith, stubApi, type Harness } from '../../../cases/checklist/__tests__/support'
import type { RecordedGrid } from '../../../test-support/recordingGrid'
import type { ProcessDefinition } from '../../processApi'
import type { SearchResult, SearchRow } from '../../searchApi'
import ProcessInstancesBeat from '../ProcessInstancesBeat.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../../components/DataGrid.vue', async () => {
  const { defineComponent: define, h: render } = await import('vue')
  const { recordingGrid } = await import('../../../test-support/recordingGrid')
  const inner = recordingGrid(grids)

  return {
    default: define({
      props: ['columns', 'rows', 'rowKey', 'emptyText', 'label'],
      emits: ['action'],
      setup:
        (props, { emit }) =>
        () =>
          render('div', [
            render(inner, props as never),
            render('button', {
              'data-testid': 'act-open',
              onClick: () => emit('action', { id: 'open', row: props.rows[0] }),
            }),
          ]),
    }),
  }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  grids.length = 0
})

const definition = {
  id: 3,
  definitionKey: 'onboard',
  name: 'Onboarding',
  kind: 1,
} as ProcessDefinition

function row(instanceId: number, patch: Partial<SearchRow> = {}): SearchRow {
  return {
    instanceId,
    definitionKey: 'onboard',
    definitionName: 'Onboarding',
    businessKey: `BK-${instanceId}`,
    caseId: null,
    caseKeyValue: null,
    stateId: 1,
    stepName: 'Review',
    waitingOnKindId: null,
    waitingOnName: null,
    waitingSince: null,
    dueDate: null,
    overdue: false,
    hasIncident: false,
    startedUser: 'ada',
    createdDate: '2026-03-01T10:00:00Z',
    endedDate: null,
    outcome: null,
    mirroredDate: null,
    ...patch,
  }
}

function result(rows: SearchRow[], nextCursor: string | null = null): SearchResult {
  return {
    rows,
    total: rows.length,
    nextCursor,
    byState: [
      { name: 'RUNNING', count: 4 },
      { name: 'COMPLETED', count: 3 },
      { name: 'CANCELLED', count: 1 },
    ],
    byDefinition: [],
    byStep: [],
  }
}

async function mount(reply: (body: Record<string, unknown>) => { status: number; body?: unknown }) {
  api = stubApi([
    ['POST', /^\/api\/ProcessSearch$/, (call) => reply(call.body as Record<string, unknown>)],
  ])

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      {
        path: '/instances',
        name: 'adminProcessInstances',
        component: defineComponent({ render: () => h('div') }),
      },
    ],
  })

  harness = await mountWith(ProcessInstancesBeat, { definition }, ['open', 'back'], [router])
  await harness.settle()

  return harness
}

const bodies = () =>
  api!.calls
    .filter((call) => call.path === '/api/ProcessSearch')
    .map((call) => call.body as Record<string, unknown>)

describe('ProcessInstancesBeat', () => {
  it('searches the running instances of the definition first', async () => {
    await mount(() => ({ status: 200, body: result([row(1)]) }))

    expect(bodies()[0]).toMatchObject({ state: 'running', definitionKey: 'onboard' })
    expect(grids[0]!.rows.map((entry) => entry.instanceId)).toEqual([1])
  })

  it('counts running, completed and all instances from the facets, cancelled ones counting as completed', async () => {
    await mount(() => ({ status: 200, body: result([row(1)]) }))

    const text = (state: string) =>
      harness!
        .byTestId(`process-instances-state-${state}`)!
        .textContent!.replace(/\s+/g, ' ')
        .trim()

    expect(text('running')).toBe('Running 4')
    expect(text('completed')).toBe('Completed 4')
    expect(text('all')).toBe('All 8')
  })

  it('searches again for the state the user picks, which is pressed', async () => {
    await mount(() => ({ status: 200, body: result([row(1)]) }))

    harness!.byTestId('process-instances-state-completed')!.click()
    await harness!.settle()

    expect(bodies().at(-1)).toMatchObject({ state: 'completed', definitionKey: 'onboard' })
    expect(
      harness!.byTestId('process-instances-state-completed')!.getAttribute('aria-pressed'),
    ).toBe('true')
    expect(harness!.byTestId('process-instances-state-running')!.getAttribute('aria-pressed')).toBe(
      'false',
    )
  })

  it('links to the full search for the same definition and state', async () => {
    await mount(() => ({ status: 200, body: result([row(1)]) }))

    const href = harness!.byTestId('process-instances-search')!.getAttribute('href')!

    expect(href).toContain('definitionKey=onboard')
  })

  it('offers more only while the server has another page, and fetches it by cursor', async () => {
    await mount((body) => ({
      status: 200,
      body: body.cursor === 'next' ? result([row(2)]) : result([row(1)], 'next'),
    }))

    harness!.byTestId('process-instances-more')!.click()
    await harness!.settle()

    expect(bodies().at(-1)).toMatchObject({ cursor: 'next' })
    expect(grids[0]!.rows.map((entry) => entry.instanceId)).toEqual([1, 2])
    expect(harness!.byTestId('process-instances-more')).toBeNull()
  })

  it('opens the instance whose row action is pressed', async () => {
    await mount(() => ({ status: 200, body: result([row(7)]) }))

    harness!.byTestId('act-open')!.click()

    expect(harness!.mounted.emitted.open).toEqual([[7]])
  })

  it('says the processes could not be searched when the server refuses', async () => {
    await mount(() => ({ status: 500 }))

    expect(harness!.root.querySelector('[role="alert"]')!.textContent).toContain(
      'The processes could not be searched.',
    )
  })
})
