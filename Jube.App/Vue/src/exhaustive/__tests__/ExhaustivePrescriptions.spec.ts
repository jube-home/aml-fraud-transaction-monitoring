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
import type { PrescriptionRow } from '../types'
import ExhaustivePrescriptions from '../ExhaustivePrescriptions.vue'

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

function row(patch: Partial<PrescriptionRow>): PrescriptionRow {
  return {
    id: 1,
    name: 'Amount',
    variableMean: 1,
    variableStandardDeviation: 2,
    variableMaximum: 9,
    variableMinimum: 0,
    prescriptionMean: 5,
    prescriptionStandardDeviation: 1,
    prescriptionMaximum: 7,
    prescriptionMinimum: 3,
    sensitivity: 0.5,
    positive: true,
    promotedTrialInstanceVariableId: 77,
    ...patch,
  }
}

function server(body: unknown, status = 200) {
  api = stubApi([
    ['GET', /PromotedTrialInstanceVariablePrescriptionQuery\/9$/, () => ({ status, body })],
  ])
}

describe('ExhaustivePrescriptions', () => {
  it('shows one row per variable with its positive and negative prescriptions side by side', async () => {
    server([
      row({}),
      row({ positive: false, prescriptionMean: -4, promotedTrialInstanceVariableId: 78 }),
    ])
    harness = await mountWith(ExhaustivePrescriptions, { promotedId: 9, version: 'v1' })

    expect(harness.byTestId('prescriptions-9')).not.toBeNull()
    expect(grids[0]!.rows).toHaveLength(1)
    expect(grids[0]!.rows[0]).toMatchObject({
      name: 'Amount',
      positivePrescriptionMean: 5,
      negativePrescriptionMean: -4,
    })
  })

  it('writes figures to three places and leaves a missing figure blank', async () => {
    server([])
    harness = await mountWith(ExhaustivePrescriptions, { promotedId: 9, version: 'v1' })

    const sensitivity = grids[0]!.columns.find((column) => column.field === 'sensitivity')!

    expect(sensitivity.format!(0.5)).toBe('0.500')
    expect(sensitivity.format!(undefined)).toBe('')
  })

  it('draws the histogram and the summary of a row from the chart ids of the promoted model when the row opens', async () => {
    server([row({})])
    harness = await mountWith(ExhaustivePrescriptions, { promotedId: 9, version: 'v1' })

    expect(harness.byTestId('chart-Prescription histogram')!.dataset.url).toBe(
      '/api/Chart/Exhaustive/PrescriptionHistogram/9/77',
    )
    expect(harness.byTestId('chart-Prescription summary')!.dataset.url).toBe(
      '/api/Chart/Exhaustive/PrescriptionSummary/9/77',
    )
  })

  it('says no prescription was recorded when there are none', async () => {
    server([])
    harness = await mountWith(ExhaustivePrescriptions, { promotedId: 9, version: 'v1' })

    expect(harness.root.textContent).toContain('No prescription was recorded for this model.')
  })

  it('shows an alert instead of the grid when the prescriptions cannot be read', async () => {
    server({}, 500)
    harness = await mountWith(ExhaustivePrescriptions, { promotedId: 9, version: 'v1' })
    await harness.settle()

    expect(harness.byTestId('prescriptions-9')!.textContent).toContain(
      'The prescription could not be loaded.',
    )
    expect(harness.root.querySelector('[data-testid="grid-Prescription by variable"]')).toBeNull()
  })
})
