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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { StatisticsRow } from '../model'
import StatisticsChartCard from '../StatisticsChartCard.vue'

vi.mock('../../components/ServerChart.vue', async () => ({
  default: (await import('../../test-support/chartStub')).chartStub,
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const row: StatisticsRow = {
  column: 'Amount',
  label: 'Amount',
  min: 1,
  max: 9,
  mean: 4,
  median: 3,
  standardDeviation: 2,
  histogram: [{ bin: 1, frequency: 5 }],
  hasData: true,
}

describe('StatisticsChartCard', () => {
  it('draws the payload histogram chart labelled with the column', async () => {
    harness = await mountWith(StatisticsChartCard, { row })

    expect(harness.byTestId('statistics-chart-card')).not.toBeNull()
    expect(harness.byTestId('chart-Amount')!.dataset.url).toBe(
      '/api/Chart/PayloadStatistics/Histogram',
    )
  })

  it('sends the statistics of the row and the theme in the chart request', async () => {
    harness = await mountWith(StatisticsChartCard, { row })

    const body = JSON.parse(harness.byTestId('chart-Amount')!.dataset.body!)

    expect(body).toMatchObject({
      title: 'Amount',
      unit: null,
      dark: false,
      statistics: {
        min: 1,
        max: 9,
        mean: 4,
        median: 3,
        standardDeviation: 2,
        histogram: [{ bin: 1, frequency: 5 }],
      },
    })
  })

  it('sends zero for a statistic the row does not have', async () => {
    harness = await mountWith(StatisticsChartCard, {
      row: {
        ...row,
        min: null,
        max: null,
        mean: null,
        median: null,
        standardDeviation: null,
        hasData: false,
      },
    })

    expect(JSON.parse(harness.byTestId('chart-Amount')!.dataset.body!).statistics).toMatchObject({
      min: 0,
      max: 0,
      mean: 0,
      median: 0,
      standardDeviation: 0,
    })
  })
})
