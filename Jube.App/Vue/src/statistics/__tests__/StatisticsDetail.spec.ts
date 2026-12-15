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
import StatisticsDetail from '../StatisticsDetail.vue'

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
  max: 90,
  mean: 4,
  median: 3,
  standardDeviation: 2,
  histogram: [{ bin: 1, frequency: 5 }],
  count: 5,
  firstQuartile: 2,
  thirdQuartile: 6,
  lowerWhisker: 1,
  upperWhisker: 9,
  outlierCount: 1,
  outliers: [90],
  hasData: true,
}

describe('StatisticsDetail', () => {
  it('draws a histogram and a box plot labelled with the column', async () => {
    harness = await mountWith(StatisticsDetail, { row, area: 'UserLogin' })

    expect(harness.byTestId('chart-Histogram of Amount')!.dataset.url).toBe(
      '/api/Chart/PayloadStatistics/Histogram',
    )
    expect(harness.byTestId('chart-Box plot of Amount')!.dataset.url).toBe(
      '/api/Chart/PayloadStatistics/BoxPlot',
    )
  })

  it('sends the statistics of the row and the grid area they were read from in the chart request', async () => {
    harness = await mountWith(StatisticsDetail, { row, area: 'UserLogin' })

    const body = JSON.parse(harness.byTestId('chart-Box plot of Amount')!.dataset.body!)

    expect(body).toMatchObject({
      title: 'Amount',
      statistics: { count: 5, firstQuartile: 2, thirdQuartile: 6, outliers: [90] },
      area: 'UserLogin',
    })
  })

  it('shows the range, interquartile range and outlier count', async () => {
    harness = await mountWith(StatisticsDetail, { row, area: 'UserLogin' })

    const text = harness.byTestId('statistics-summary')!.textContent

    expect(text).toContain('89.00')
    expect(text).toContain('4.00')
    expect(text).toContain('Outliers')
  })

  it('says a column has no values and draws no chart', async () => {
    harness = await mountWith(StatisticsDetail, { row: { ...row, hasData: false } })

    expect(harness.byTestId('statistics-detail')!.textContent).toContain('No values')
    expect(harness.byTestId('chart-Histogram of Amount')).toBeNull()
  })
})
