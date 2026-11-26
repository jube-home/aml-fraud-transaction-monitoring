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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import ModelProcessPanels from '../ModelProcessPanels.vue'
import ProcessMapPage from '../ProcessMapPage.vue'
import { layoutMap, nodeWidth, type ProcessMap } from '../mapApi'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-map-test'], queryFn: () => me() },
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

describe('layoutMap', () => {
  it('puts models, workflows, hosts and processes in four columns and drops edges to nothing', () => {
    const layout = layoutMap(map)
    const at = (id: string) => layout.nodes.find((n) => n.id === id)!

    expect(at('model:m').x).toBe(0)
    expect(at('workflow:1').x).toBeGreaterThan(at('model:m').x)
    expect(at('status:s').x).toBeGreaterThan(at('workflow:1').x)
    expect(at('process:review').x).toBeGreaterThan(at('status:s').x + nodeWidth - 1)
    expect(layout.edges).toHaveLength(3)
    expect(layout.nodes.find((n) => n.id === 'status:idle')).toBeUndefined()
    expect(layoutMap(map, false).nodes.find((n) => n.id === 'status:idle')).toBeDefined()
  })
})

describe('ProcessMapPage', () => {
  it('denies someone without permission 82 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [1], landlord: false })
    api = stubApi([])
    harness = await mountWith(ProcessMapPage, {})

    expect(harness.byTestId('process-map-denied')).not.toBeNull()
    expect(api.calls).toHaveLength(0)
  })

  it('draws the connected nodes and lists every item with the process attached to it', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })]])
    harness = await mountWith(ProcessMapPage, {})

    expect(harness.byTestId('map-node-model:m')).not.toBeNull()
    expect(harness.byTestId('map-node-process:review')).not.toBeNull()
    expect(harness.byTestId('process-map-tree')?.textContent).toContain('Escalated')
    expect(harness.byTestId('tree-item-status:s')?.textContent).toContain('review')
  })

  it('lists a status with nothing attached and hides it when only attached items are asked for', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })]])
    harness = await mountWith(ProcessMapPage, {})

    expect(harness.byTestId('tree-item-status:idle')).not.toBeNull()
    ;(harness.byTestId('process-map-show-attached') as HTMLInputElement).click()
    await harness.settle()

    expect(harness.byTestId('tree-item-status:idle')).toBeNull()
    expect(harness.byTestId('tree-item-status:s')).not.toBeNull()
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
    api = stubApi([['GET', /\/api\/ProcessMap/, () => ({ status: 200, body: map })]])
    harness = await mountWith(ModelProcessPanels, { guid: '11111111-1111-1111-1111-111111111111' })

    expect(api.calls.find((c) => c.path.includes('/api/ProcessMap'))?.path).toBe(
      '/api/ProcessMap/ByModelGuid/11111111-1111-1111-1111-111111111111',
    )
    expect(harness.byTestId('model-workflows')).not.toBeNull()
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
