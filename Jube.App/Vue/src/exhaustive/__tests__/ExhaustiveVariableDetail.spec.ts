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
import type { RecordedGrid } from '../../test-support/recordingGrid'
import ExhaustiveVariableDetail from '../ExhaustiveVariableDetail.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/recordingGrid')).recordingGrid(grids),
}))

vi.mock('../../components/ServerChart.vue', async () => ({
  default: (await import('../../test-support/chartStub')).chartStub,
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  grids.length = 0
})

const variance = [
  { name: 'Weak', correlation: 0.2, correlationAbsRank: 3 },
  { name: 'Strong', correlation: -0.95, correlationAbsRank: 1 },
  { name: 'Medium', correlation: 0.8, correlationAbsRank: 2 },
]

async function mount(counts = true) {
  api = stubApi([['GET', /VarianceQuery\/55$/, () => ({ status: 200, body: variance })]])
  harness = await mountWith(ExhaustiveVariableDetail, {
    instanceId: 3,
    variableId: 55,
    counts,
    version: 'v2',
  })

  return harness
}

describe('ExhaustiveVariableDetail', () => {
  it('is labelled by its variable', async () => {
    expect(await mount()).toBeTruthy()
    expect(harness!.byTestId('variable-detail-55')).not.toBeNull()
  })

  it('draws the histogram, classes, monte carlo and monte carlo summary charts of the variable', async () => {
    await mount()

    const url = (label: string) => harness!.byTestId(`chart-${label}`)!.dataset.url

    expect(url('Histogram')).toBe('/api/Chart/Exhaustive/VariableHistogram/3/55')
    expect(url('Share of each class')).toBe(
      '/api/Chart/ExhaustiveStatistics/VariableClasses/3/55?large=true&counts=true',
    )
    expect(url('Monte Carlo')).toBe(
      '/api/Chart/ExhaustiveStatistics/MonteCarlo/3/55?large=true&counts=true',
    )
    expect(url('Monte Carlo summary')).toBe(
      '/api/Chart/ExhaustiveStatistics/MonteCarloSummary/3/55?large=true',
    )
  })

  it('asks for rates rather than counts when counts are off', async () => {
    await mount(false)

    expect(harness!.byTestId('chart-Share of each class')!.dataset.url).toContain('counts=false')
  })

  it('passes the version to every chart so a new run redraws them', async () => {
    await mount()

    expect(harness!.byTestId('chart-Histogram')!.dataset.version).toBe('v2')
  })

  it('lists the correlated variables strongest first', async () => {
    await mount()
    await harness!.settle()

    expect(grids[0]!.rows.map((row) => row.name)).toEqual(['Strong', 'Medium', 'Weak'])
  })

  it('badges each correlation with its value and a tone for how strong it is', async () => {
    await mount()

    const badge = grids[0]!.columns.find((column) => column.field === 'correlation')!.badge!

    expect(badge(-0.95)).toEqual({ label: '-0.950', tone: 'error' })
    expect(badge(0.8)).toEqual({ label: '0.800', tone: 'warning' })
    expect(badge(0.2)).toEqual({ label: '0.200', tone: 'success' })
  })
})
