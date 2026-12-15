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
import {
  comparisonColumns,
  profileColumns,
  probeColumns,
  runColumns,
  summaryColumns,
  type BenchmarkGridContext,
} from '../modelBenchmarkGrid'

const context: BenchmarkGridContext = {
  t: (key) => key,
  dateTime: (value) => value,
  number: (value) => String(value),
  percent: (value) => `${Math.round(value * 100)}%`,
}

describe('modelBenchmarkGrid', () => {
  it('ends each list with a pinned Actions column that opens the row', () => {
    for (const columns of [profileColumns(context), runColumns(context, () => false)]) {
      const last = columns[columns.length - 1]!

      expect(last.pinned).toBe(true)
      expect(last.actions?.({})[0]?.id).toBe('open')
    }
  })

  it('offers Stop only on an active run', () => {
    const actions = runColumns(context, (row) => (row as { active: boolean }).active).at(
      -1,
    )!.actions!

    expect(actions({ active: true }).map((a) => a.id)).toEqual(['open', 'stop'])
    expect(actions({ active: false }).map((a) => a.id)).toEqual(['open'])
  })

  it('shows the key state of a profile as a badge and never as a column of the key itself', () => {
    const columns = profileColumns(context)

    expect(columns.map((c) => c.field)).not.toContain('apiKey')
    expect(columns.find((c) => c.field === 'apiKeySet')!.badge!(true).tone).toBe('success')
    expect(columns.find((c) => c.field === 'apiKeySet')!.badge!(false).tone).toBe('warning')
  })

  it('shows only the host of the endpoint', () => {
    const column = profileColumns(context).find((c) => c.field === 'endpoint')!

    expect(column.format!('https://api.example.com/v1/chat?x=1')).toBe('api.example.com')
  })

  it('tones a blocking failed probe as an error and a non blocking one as a warning', () => {
    const badge = probeColumns(context)[0]!.badge!

    expect(badge(103).tone).toBe('error')
    expect(badge(3).tone).toBe('warning')
    expect(badge(1).tone).toBe('success')
  })

  it('renders missing comparison figures as a dash', () => {
    const column = comparisonColumns(context).find((c) => c.field === 'toolRecall')!

    expect(column.format!(null)).toBe('–')
    expect(column.format!(0.5)).toBe('50%')
  })

  it('leaves the strict pass rate out of the summary and the comparison', () => {
    for (const columns of [summaryColumns(context), comparisonColumns(context)]) {
      expect(columns.map((c) => c.field)).not.toContain('passRate')
      expect(columns.map((c) => c.field)).toContain('toolRecall')
    }
  })
})
