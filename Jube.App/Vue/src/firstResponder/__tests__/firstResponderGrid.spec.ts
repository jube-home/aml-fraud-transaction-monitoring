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
import type { FirstResponderResult } from '../firstResponderApi'
import {
  changeCell,
  comparisonCell,
  resultColumns,
  type FirstResponderGridContext,
} from '../firstResponderGrid'

const context: FirstResponderGridContext = {
  t: (key) => key,
  number: (value) => `#${value}`,
  measure: (value) => `~${value}`,
}

function result(patch: Partial<FirstResponderResult> = {}): FirstResponderResult {
  return {
    id: 11,
    checkKey: 'postgres.connections',
    title: 'Connections are near the limit',
    meaning: 'The highest share of connections in use over the window.',
    familyId: 7,
    severityId: 1,
    subject: 'pg-1',
    value: 0.93,
    threshold: 0.9,
    comparisonId: 3,
    thresholdSourceId: 1,
    unit: 'ratio',
    sampleCount: 30,
    baselineMean: null,
    baselineStandardDeviation: null,
    createdDate: '2026-11-26T10:00:05.000Z',
    contrastValue: 0.5,
    contrastMatched: false,
    ...patch,
  }
}

describe('comparisonCell', () => {
  it('shows the symbol and says the comparison in words for assistive technology', () => {
    const cell = comparisonCell(result(), context)

    expect(cell.textContent).toBe('≥')
    expect(cell.getAttribute('aria-label')).toBe('firstResponder.comparisons.3')
    expect(cell.title).toBe('firstResponder.comparisons.3')
    expect(cell.dataset.testid).toBe('first-responder-result-comparison-11')
  })
})

describe('changeCell', () => {
  it('shows the signed change from the value before', () => {
    expect(changeCell(result({ value: 3, contrastValue: 1 }), context).textContent).toBe('+~2')
    expect(changeCell(result({ value: 1, contrastValue: 3 }), context).textContent).toBe('~-2')
    expect(changeCell(result(), context).dataset.testid).toBe('first-responder-result-change-11')
  })

  it('is empty when there was nothing to evaluate before', () => {
    expect(
      changeCell(result({ contrastValue: null, contrastMatched: null }), context).textContent,
    ).toBe('')
  })
})

describe('the first responder result columns', () => {
  const columns = resultColumns(context)

  it('offers the columns of a result in order, ending in the actions', () => {
    expect(columns.map((column) => column.field)).toEqual([
      'severityId',
      'contrastMatched',
      'familyId',
      'title',
      'subject',
      'value',
      'contrastValue',
      'change',
      'comparisonId',
      'threshold',
      'unit',
      'sampleCount',
      '',
    ])
  })

  it('draws the severity as a badge, an alert as an error and a note as information', () => {
    const severity = columns.find((column) => column.field === 'severityId')!

    expect(severity.badge?.(1)).toEqual({ label: 'firstResponder.severities.1', tone: 'error' })
    expect(severity.badge?.(2)).toEqual({ label: 'firstResponder.severities.2', tone: 'info' })
  })

  it('badges a row as new unless it also matched before', () => {
    const column = columns.find((candidate) => candidate.field === 'contrastMatched')!

    expect(column.badge?.(false)).toEqual({
      label: 'firstResponder.departures.new',
      tone: 'warning',
    })
    expect(column.badge?.(null)).toEqual({
      label: 'firstResponder.departures.new',
      tone: 'warning',
    })
    expect(column.badge?.(true)).toEqual({
      label: 'firstResponder.departures.ongoing',
      tone: 'neutral',
    })
  })

  it('formats the value before as a measure and leaves the cell empty when there is none', () => {
    const column = columns.find((candidate) => candidate.field === 'contrastValue')!

    expect(column.format?.(0.5)).toBe('~0.5')
    expect(column.format?.(0)).toBe('~0')
    expect(column.format?.(null)).toBe('')
  })

  it('names the family', () => {
    const family = columns.find((column) => column.field === 'familyId')!

    expect(family.format?.(7)).toBe('firstResponder.families.7')
  })

  it('formats the value and the threshold as measures and the samples as a count', () => {
    expect(columns.find((column) => column.field === 'value')!.format?.(0.93)).toBe('~0.93')
    expect(columns.find((column) => column.field === 'threshold')!.format?.(0.9)).toBe('~0.9')
    expect(columns.find((column) => column.field === 'sampleCount')!.format?.(30)).toBe('#30')
  })

  it('shows a dash for a missing subject or unit', () => {
    for (const field of ['subject', 'unit']) {
      const column = columns.find((candidate) => candidate.field === field)!

      expect(column.format?.(null)).toBe('–')
      expect(column.format?.('pg-1')).toBe('pg-1')
    }
  })

  it('draws the comparison through its cell', () => {
    const comparison = columns.find((column) => column.field === 'comparisonId')!

    expect(comparison.draw?.(result({ comparisonId: 2 })).textContent).toBe('<')
  })

  it('keeps one pinned Actions column with Open', () => {
    const actions = columns.at(-1)!

    expect(actions.pinned).toBe(true)
    expect(actions.actions?.({})).toEqual([{ id: 'open', label: 'crud.open' }])
  })
})
