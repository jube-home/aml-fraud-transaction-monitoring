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
import WorkflowProcessOverview from '../WorkflowProcessOverview.vue'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-workflow-overview-test'], queryFn: () => me() },
}))

vi.mock('../ProcessMapGraph.vue', () => ({
  default: defineComponent({
    props: { path: { type: String, default: '' } },
    setup: () => () => h('div', { 'data-testid': 'map-stub' }),
  }),
}))

vi.mock('../ProcessMapHosts.vue', () => ({
  default: defineComponent({
    props: { hosts: { type: Array, default: () => [] } },
    setup: () => () => h('div', { 'data-testid': 'hosts-stub' }),
  }),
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

describe('WorkflowProcessOverview', () => {
  it('shows the map and the grid of one case workflow and nothing that changes it', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi([
      [
        'GET',
        /^\/api\/ProcessMap\/ByCaseWorkflowGuid\/g$/,
        () => ({ status: 200, body: { nodes: [{ id: 'a' }], edges: [], hosts: [{ id: 1 }] } }),
      ],
    ])
    harness = await mountWith(WorkflowProcessOverview, { guid: 'g' })
    await harness.settle()

    expect(harness.byTestId('map-stub')).not.toBeNull()
    expect(harness.byTestId('hosts-stub')).not.toBeNull()
    expect(
      [...harness.root.querySelectorAll('button')].filter((button) =>
        /save|add|edit/.test(button.dataset.testid ?? ''),
      ),
    ).toEqual([])
  })

  it('says processes are off and asks for no map while the process engine is off', async () => {
    me.mockResolvedValue({
      userName: 'x',
      permissions: [82],
      landlord: false,
      processEngine: false,
    })
    api = stubApi([])
    harness = await mountWith(WorkflowProcessOverview, { guid: 'g' })
    await harness.settle()

    expect(harness.byTestId('process-engine-off')).not.toBeNull()
    expect(harness.byTestId('map-stub')).toBeNull()
    expect(harness.byTestId('workflow-process-hosts')).toBeNull()
  })
})
