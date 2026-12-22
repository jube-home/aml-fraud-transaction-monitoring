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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import ModelProcessPanels from '../ModelProcessPanels.vue'
import ProcessMapPage from '../ProcessMapPage.vue'
import type { ProcessMap } from '../mapApi'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-map-test'], queryFn: () => me() },
}))

vi.mock('../../components/DataGrid.vue', async () => {
  const { defineComponent, h, onMounted, useTemplateRef } = await import('vue')

  return {
    default: defineComponent({
      props: {
        rows: { type: Array, default: () => [] },
        columns: { type: Array, default: () => [] },
      },
      setup: (props) => {
        const body = useTemplateRef<HTMLDivElement>('body')

        onMounted(() => {
          const draw = (props.columns as { draw?: (row: object) => Element }[]).find(
            (column) => column.draw,
          )?.draw

          if (draw && body.value)
            for (const row of props.rows as object[]) body.value.append(draw(row))
        })

        return () =>
          h('div', [
            ...(props.rows as { id: number; hostName: string; process: string }[]).map((row) =>
              h('p', { 'data-testid': `grid-row-${row.id}` }, `${row.hostName} ${row.process}`),
            ),
            h('div', { ref: 'body' }),
          ])
      },
    }),
  }
})

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const drawing = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"></svg>'

const drawn: StubRoute = ['GET', /\/api\/ProcessMap.*\/Svg/, () => ({ status: 200, body: drawing })]

const map: ProcessMap = {
  nodes: [
    {
      id: 'model:m',
      kindId: 1,
      name: 'Payments',
      detail: null,
      enabled: true,
      running: 0,
      runs24Hours: 0,
    },
    {
      id: 'workflow:1',
      kindId: 2,
      name: 'Cases',
      detail: null,
      enabled: true,
      running: 0,
      runs24Hours: 0,
    },
    {
      id: 'status:s',
      kindId: 3,
      name: 'Escalated',
      detail: null,
      enabled: true,
      running: 0,
      runs24Hours: 0,
    },
    {
      id: 'status:idle',
      kindId: 3,
      name: 'Parked',
      detail: null,
      enabled: true,
      running: 0,
      runs24Hours: 0,
    },
    {
      id: 'process:review',
      kindId: 8,
      name: 'review',
      detail: null,
      enabled: true,
      running: 2,
      runs24Hours: 9,
    },
  ],
  edges: [
    { from: 'model:m', to: 'workflow:1', label: null },
    { from: 'workflow:1', to: 'status:s', label: null },
    { from: 'status:s', to: 'process:review', label: 'Decides moving the status (off)' },
    { from: 'status:s', to: 'process:missing', label: null },
    { from: 'workflow:1', to: 'status:idle', label: null },
  ],
  hosts: [
    {
      hostKindId: 3,
      hostName: 'Escalated',
      workflowName: 'Cases',
      starts: 'Decides moving the status',
      processKey: 'review',
      enabled: false,
      running: 2,
      runs24Hours: 9,
    },
  ],
}

describe('ProcessMapPage', () => {
  it('denies someone without permission 82 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [1], landlord: false })
    api = stubApi([])
    harness = await mountWith(ProcessMapPage, {})

    expect(harness.byTestId('process-map-denied')).not.toBeNull()
    expect(api.calls).toHaveLength(0)
  })

  it('draws the diagram the server renders for the theme and lists the attachments in the shared grid', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([drawn, ['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })]])
    harness = await mountWith(ProcessMapPage, {})

    await harness.settle()

    expect(api.calls.some((call) => call.path.startsWith('/api/ProcessMap/Svg'))).toBe(true)
    expect(harness.byTestId('process-map-chart')?.querySelector('svg')).not.toBeNull()
    expect(harness.byTestId('process-map-hosts')?.textContent).toContain('Escalated')
    expect(harness.byTestId('process-map-hosts')?.textContent).toContain('review')
    expect(harness.byTestId('process-map-count')?.textContent).toBe('1')
    expect(harness.root.querySelector('details')).toBeNull()
  })

  it('adds the items with nothing attached when the coverage view is chosen', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([drawn, ['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })]])
    harness = await mountWith(ProcessMapPage, {})
    await harness.settle()

    expect(harness.byTestId('process-map-hosts')?.textContent).not.toContain('Parked')
    expect(harness.byTestId('process-map-show-attached')?.getAttribute('aria-pressed')).toBe('true')
    ;(harness.byTestId('process-map-show-all') as HTMLButtonElement).click()
    await harness.settle()

    expect(harness.byTestId('process-map-show-all')?.getAttribute('aria-pressed')).toBe('true')
    expect(harness.byTestId('process-map-hosts')?.textContent).toContain('Parked')
    expect(harness.byTestId('process-map-hosts')?.textContent).toContain('Nothing attached')
  })

  it('links a process to its definition when the hub can resolve it', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([drawn, ['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })]])
    const open = vi.fn()
    harness = await mountWith(ProcessMapPage, {
      link: (key: string) => (key === 'review' ? { href: '/x?path=definition:7', open } : null),
    })
    await harness.settle()

    const anchor = harness.byTestId('process-map-open-review') as HTMLAnchorElement

    expect(anchor.getAttribute('href')).toBe('/x?path=definition:7')
    anchor.click()
    expect(open).toHaveBeenCalledOnce()
  })

  it('says the diagram could not be loaded when the answer is not a drawing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      ['GET', /\/api\/ProcessMap.*\/Svg/, () => ({ status: 200, body: 'nope' })],
      ['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })],
    ])
    harness = await mountWith(ProcessMapPage, {})
    await harness.settle()

    expect(harness.byTestId('process-map-chart')).toBeNull()
    expect(harness.byTestId('process-map-graph')?.textContent).toContain('could not be loaded')
  })

  it('says so when nothing is attached', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessMap/,
        () => ({ status: 200, body: { nodes: [], edges: [], hosts: [] } }),
      ],
    ])
    harness = await mountWith(ProcessMapPage, {})

    expect(harness.byTestId('process-map-empty')).not.toBeNull()
  })
})

describe('ModelProcessPanels', () => {
  it('asks for the one model and shows its workflows', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82, 85], landlord: false })
    api = stubApi([drawn, ['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })]])
    harness = await mountWith(ModelProcessPanels, { guid: '11111111-1111-1111-1111-111111111111' })

    expect(api.calls.find((c) => c.path.includes('/api/ProcessMap'))?.path).toBe(
      '/api/ProcessMap/ByModelGuid/11111111-1111-1111-1111-111111111111',
    )
    expect(harness.byTestId('model-workflows')).not.toBeNull()
  })

  it('draws one zoomable diagram and a flat list of attachments, with nothing nested', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([drawn, ['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })]])
    harness = await mountWith(ModelProcessPanels, { guid: '11111111-1111-1111-1111-111111111111' })

    expect(harness.byTestId('map-zoom-in')).not.toBeNull()
    expect(harness.byTestId('map-zoom-fit')).not.toBeNull()
    expect(harness.byTestId('map-zoom-out')).not.toBeNull()
    expect(harness.byTestId('process-map-hosts')).not.toBeNull()
    expect(harness.root.querySelector('details, .card')).toBeNull()
    expect(harness.byTestId('process-map-chart')).not.toBeNull()
  })

  it('shows nothing of the workflows when the model has none', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'GET',
        /\/api\/ProcessMap/,
        () => ({ status: 200, body: { nodes: [], edges: [], hosts: [] } }),
      ],
    ])
    harness = await mountWith(ModelProcessPanels, { guid: '11111111-1111-1111-1111-111111111111' })

    expect(harness.byTestId('model-workflows')).toBeNull()
  })
})
