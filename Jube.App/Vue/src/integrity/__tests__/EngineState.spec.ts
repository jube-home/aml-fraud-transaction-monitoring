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
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import type { RecordedGrid } from '../../test-support/recordingGrid'
import EngineState from '../EngineState.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/recordingGrid')).recordingGrid(grids),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

beforeEach(() => {
  grids.length = 0
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

const state = {
  source: 'engine',
  nodes: [
    {
      instance: 'node-a',
      heartbeatDate: '2026-03-01T10:00:00Z',
      synchronisedDate: '2026-03-01T09:00:00Z',
    },
  ],
  instances: [
    {
      instance: 'node-a',
      started: true,
      capturedDate: '2026-03-01T10:00:00Z',
      loaded: [{ kind: 'ActivationRule', count: 3, entities: [] }],
    },
  ],
}

describe('EngineState', () => {
  it('reads the engine state of the model and lists an engine instance per row with what it loaded', async () => {
    api = stubApi([
      ['GET', /^\/api\/EntityAnalysisModelEngineState\/41$/, () => ({ status: 200, body: state })],
    ])
    harness = await mountWith(EngineState, { modelId: 41 })

    expect(api.calls.map((call) => call.path)).toContain('/api/EntityAnalysisModelEngineState/41')
    expect(grids[0]!.label).toBe('Engine instances')
    expect(grids[0]!.rows).toMatchObject([{ instance: 'node-a', started: true, loadedTotal: 3 }])
  })

  it('badges a started model as started, a loaded one as loaded and an absent one as not loaded', async () => {
    api = stubApi([['GET', /EngineState/, () => ({ status: 200, body: state })]])
    harness = await mountWith(EngineState, { modelId: 41 })

    const badge = grids[0]!.columns.find((column) => column.field === 'started')!.badge!

    expect(badge(true)).toEqual({ label: 'Started', tone: 'success' })
    expect(badge(false)).toEqual({ label: 'Loaded, not started', tone: 'warning' })
    expect(badge(null)).toEqual({ label: 'Not loaded', tone: 'neutral' })
  })

  it('leaves a missing date blank', async () => {
    api = stubApi([['GET', /EngineState/, () => ({ status: 200, body: state })]])
    harness = await mountWith(EngineState, { modelId: 41 })

    const reported = grids[0]!.columns.find((column) => column.field === 'heartbeatDate')!

    expect(reported.format!(null)).toBe('')
    expect(reported.format!('2026-03-01T10:00:00Z')).not.toBe('')
  })

  it('says no engine has synchronised when there are no instances', async () => {
    api = stubApi([
      [
        'GET',
        /EngineState/,
        () => ({ status: 200, body: { source: 'engine', nodes: [], instances: [] } }),
      ],
    ])
    harness = await mountWith(EngineState, { modelId: 41 })

    expect(harness.byTestId('engine-state')!.textContent).toContain(
      "No engine instance has synchronised this tenant's models.",
    )
  })

  it('shows an alert instead of the grid when the state cannot be read', async () => {
    api = stubApi([['GET', /EngineState/, () => ({ status: 500 })]])
    harness = await mountWith(EngineState, { modelId: 41 })
    await harness.settle()

    expect(harness.byTestId('engine-state')!.textContent).toContain(
      'The engine state could not be loaded.',
    )
    expect(harness.root.querySelector('[data-testid="grid-Engine instances"]')).toBeNull()
  })
})
