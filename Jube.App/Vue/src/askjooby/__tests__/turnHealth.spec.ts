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
  effortClass,
  effortGrades,
  effortRank,
  healthLevels,
  isQuiet,
  levelClass,
  levelRank,
  measureClass,
  measurePercent,
  meterClass,
  meterValue,
  reasonText,
  visibleMeters,
  type TurnHealth,
} from '../turnHealth'

function health(patch: Partial<TurnHealth> = {}): TurnHealth {
  return {
    level: 'OnTrack',
    effort: 'Proportionate',
    advice: 'Continue',
    summary: '',
    reasons: [],
    meters: [],
    peakLevel: 'OnTrack',
    peakEffort: 'Proportionate',
    ...patch,
  }
}

describe('turn health helpers', () => {
  it.each([
    ['OnTrack', 'Proportionate', true],
    ['Watching', 'Proportionate', false],
    ['OffTrack', 'Proportionate', false],
    ['OnTrack', 'Heavy', false],
    ['OnTrack', 'Extreme', false],
  ] as const)('is quiet only when %s and %s: %s', (level, effort, quiet) => {
    expect(isQuiet(health({ level, effort }))).toBe(quiet)
  })

  it('colours each level and effort grade', () => {
    expect(levelClass('OnTrack')).toBe('badge-success')
    expect(levelClass('Watching')).toBe('badge-warning')
    expect(levelClass('OffTrack')).toBe('badge-error')
    expect(effortClass('Proportionate')).toBe('badge-ghost')
    expect(effortClass('Heavy')).toContain('badge-warning')
    expect(effortClass('Extreme')).toContain('badge-error')
  })

  it.each([
    [10, 'progress-success'],
    [59, 'progress-success'],
    [60, 'progress-warning'],
    [89, 'progress-warning'],
    [90, 'progress-error'],
    [120, 'progress-error'],
  ])('colours a meter at %s percent as %s', (percent, expected) => {
    expect(meterClass(percent)).toBe(expected)
  })

  it('shows only meters that have a limit and have been used', () => {
    const shown = visibleMeters(
      health({
        meters: [
          { key: 'ModelCalls', used: 4, limit: 150, percent: 2 },
          { key: 'Tokens', used: 900, limit: 0, percent: 0 },
          { key: 'Depth', used: 0, limit: 4, percent: 0 },
        ],
      }),
    )

    expect(shown.map((meter) => meter.key)).toEqual(['ModelCalls'])
  })

  it('writes seconds with a unit and counts with separators', () => {
    expect(meterValue({ key: 'Elapsed', used: 45, limit: 600, percent: 7 })).toBe('45s / 600s')
    expect(meterValue({ key: 'Tokens', used: 12500, limit: 200000, percent: 6 })).toBe(
      '12,500 / 200,000',
    )
  })

  it('names the meter in a budget reason and the numbers in an effort reason', () => {
    const t = (key: string, params?: Record<string, unknown>) =>
      `${key}:${JSON.stringify(params ?? {})}`

    expect(
      reasonText(t, {
        code: 'BudgetNearLimit',
        severity: 'Watching',
        value: 70,
        limit: 100,
        text: '',
        subject: 'ToolCalls',
      }),
    ).toBe(
      'turnHealth.reasons.BudgetNearLimit:{"value":"70","limit":"100","meter":"turnHealth.meters.ToolCalls:{}","percent":70}',
    )
    expect(
      reasonText(t, {
        code: 'EffortRagSearches',
        severity: 'Watching',
        value: 9,
        limit: 6,
        text: '',
        subject: '',
      }),
    ).toContain('"value":"9"')
  })
})

describe('grades and effort measures', () => {
  it('ranks the levels and the effort grades from one, in the order the server numbers them', () => {
    expect(healthLevels.map(levelRank)).toEqual([1, 2, 3])
    expect(effortGrades.map(effortRank)).toEqual([1, 2, 3])
    expect(levelRank('OffTrack')).toBe(3)
    expect(effortRank('Heavy')).toBe(2)
  })

  it('fills the bar of a measure as a share of what counts as heavy, never past full', () => {
    const measure = { code: 'EffortToolCalls', grade: 'Proportionate' as const }

    expect(measurePercent({ ...measure, value: 5, heavy: 20 })).toBe(25)
    expect(measurePercent({ ...measure, value: 20, heavy: 20 })).toBe(100)
    expect(measurePercent({ ...measure, value: 90, heavy: 20 })).toBe(100)
    expect(measurePercent({ ...measure, value: 0, heavy: 20 })).toBe(0)
    expect(measurePercent({ ...measure, value: 9, heavy: 0 })).toBe(0)
  })

  it('colours the bar of a measure for its grade', () => {
    expect(measureClass('Proportionate')).toBe('progress-success')
    expect(measureClass('Heavy')).toBe('progress-warning')
    expect(measureClass('Extreme')).toBe('progress-error')
  })
})
