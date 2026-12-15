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
import { defineComponent, h, ref } from 'vue'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import { useDirtyGuard } from '../../composables/useDirtyGuard'
import RecordBeat from '../RecordBeat.vue'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-record-beat-test'], queryFn: () => me() },
}))

vi.mock('../../components/CrudPanel.vue', () => ({
  default: defineComponent({ setup: () => () => h('div') }),
}))

const offerDirty = ref(false)

vi.mock('../../process/ProcessOfferPanel.vue', () => ({
  default: defineComponent({
    props: { kind: { type: Number, default: 0 }, guid: { type: String, default: '' } },
    setup: () => {
      useDirtyGuard(offerDirty, () => 'leave')

      return () => h('div', { 'data-testid': 'offer-panel' })
    },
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

async function mount(area: string, processEngine: boolean): Promise<Harness> {
  me.mockResolvedValue({ userName: 'x', permissions: [82, 85], landlord: false, processEngine })
  api = stubApi([])
  harness = await mountWith(
    RecordBeat,
    {
      record: { id: 7, guid: 'g', name: 'Alerts', values: {} },
      model: { area, children: [] },
      models: [],
      modelId: 1,
      root: false,
      backLabel: 'Back',
    },
    ['dirty'],
  )
  await harness.settle()

  return harness
}

describe('RecordBeat process cards', () => {
  it.each(['CaseWorkflow', 'CaseWorkflowStatus'])(
    'draws the offered processes on a %s only while the process engine is on',
    async (area) => {
      expect((await mount(area, true)).byTestId('offer-panel')).not.toBeNull()
      harness!.unmount()
      api!.restore()

      expect((await mount(area, false)).byTestId('offer-panel')).toBeNull()
    },
  )

  it('offers the Processes view on a case workflow only while the process engine is on', async () => {
    expect((await mount('CaseWorkflow', true)).byTestId('operate-hubs')).not.toBeNull()
    harness!.unmount()
    api!.restore()

    expect((await mount('CaseWorkflow', false)).byTestId('operate-hubs')).toBeNull()
  })
})

describe('RecordBeat unsaved offers', () => {
  it('reports the offered processes panel as unsaved to its story', async () => {
    const mounted = await mount('CaseWorkflow', true)

    offerDirty.value = true
    await mounted.settle()

    expect(mounted.mounted.emitted.dirty?.length).toBe(1)

    offerDirty.value = false
    await mounted.settle()

    expect(mounted.mounted.emitted.dirty?.length).toBe(2)
  })
})
