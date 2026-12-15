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
import { describe, expect, it } from 'vitest'
import { statisticsRows, type PayloadStatistics } from '../model'

const statistics: PayloadStatistics = {
  columns: {
    zeta: {
      min: 0,
      max: 0,
      mean: 0,
      median: 0,
      standardDeviation: 0,
      histogram: [],
      count: 0,
      firstQuartile: 0,
      thirdQuartile: 0,
      lowerWhisker: 0,
      upperWhisker: 0,
      outlierCount: 0,
      outliers: [],
    },
    alpha: {
      min: 1,
      max: 9,
      mean: 5,
      median: 5,
      standardDeviation: 2,
      histogram: [
        { bin: 1, frequency: 2 },
        { bin: 5, frequency: 8 },
      ],
      count: 10,
      firstQuartile: 3,
      thirdQuartile: 7,
      lowerWhisker: 1,
      upperWhisker: 9,
      outlierCount: 0,
      outliers: [],
    },
  },
}

describe('statisticsRows', () => {
  it('sorts by column name and flags a column with no values', () => {
    const rows = statisticsRows(statistics)

    expect(rows.map((row) => row.column)).toEqual(['alpha', 'zeta'])
    expect(rows.map((row) => row.hasData)).toEqual([true, false])
  })

  it('blanks the figures of a column with no values, which the server reports as zeros', () => {
    const [alpha, zeta] = statisticsRows(statistics)

    expect(alpha!.mean).toBe(5)
    expect(zeta!.mean).toBeNull()
    expect(zeta!.standardDeviation).toBeNull()
    expect(zeta!.firstQuartile).toBeNull()
    expect(zeta!.count).toBe(0)
  })

  it.each([[undefined], [null], [{ columns: {} }]])('gives no rows for %j', (value) => {
    expect(statisticsRows(value as never)).toEqual([])
  })

  it('treats a missing histogram as no data rather than failing', () => {
    const rows = statisticsRows({
      columns: { a: { min: 1, max: 1, mean: 1, median: 1, standardDeviation: 0 } as never },
    })

    expect(rows[0]!.hasData).toBe(false)
    expect(rows[0]!.outliers).toEqual([])
  })
})

describe('statisticsRows labels', () => {
  it('shows the supplied display name and falls back to the column name', () => {
    const rows = statisticsRows(statistics, { alpha: 'Alpha score' })

    expect(rows.map((row) => [row.column, row.label])).toEqual([
      ['alpha', 'Alpha score'],
      ['zeta', 'zeta'],
    ])
  })

  it.each([[''], ['   '], [null], [undefined]])('falls back for the label %j', (label) => {
    expect(statisticsRows(statistics, { alpha: label })[0]!.label).toBe('alpha')
  })

  it('sorts by what is displayed, not by the column name', () => {
    const rows = statisticsRows(statistics, { alpha: 'Zebra', zeta: 'Apple' })

    expect(rows.map((row) => row.column)).toEqual(['zeta', 'alpha'])
  })

  it('ignores labels for columns that are not present', () => {
    expect(statisticsRows(statistics, { nope: 'Nope' })).toHaveLength(2)
  })
})
