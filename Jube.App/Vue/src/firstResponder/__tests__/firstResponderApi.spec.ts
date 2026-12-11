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
  activeInterval,
  anyActive,
  firstResponderStatus,
  change,
  comparisonLabelKey,
  comparisonSymbol,
  contrastReady,
  contrastRequest,
  customReady,
  decodeFirstResponderAddress,
  departure,
  departureLabelKey,
  departureMeaningKey,
  departureTone,
  encodeFirstResponderAddress,
  familiesOf,
  familyLabelKey,
  filterResults,
  isActive,
  listInterval,
  listRefetchInterval,
  orderResults,
  recordRefetchInterval,
  severityLabelKey,
  severityTone,
  signed,
  statusLabelKey,
  statusTone,
  thresholdSourceLabelKey,
  verdictKey,
  windowBounds,
  windowReady,
  windowRequest,
  type FirstResponderInstance,
  type FirstResponderResult,
} from '../firstResponderApi'

const guid = '0a000000-0000-4000-8000-000000000001'

function instance(patch: Partial<FirstResponderInstance> = {}): FirstResponderInstance {
  return {
    guid,
    statusId: 3,
    cancelRequested: false,
    windowFromDate: '2026-11-26T09:45:00.000Z',
    windowToDate: '2026-11-26T10:00:00.000Z',
    checksEvaluated: 120,
    alertCount: 2,
    noteCount: 5,
    sourcesFailed: 0,
    resultsDropped: 0,
    catalogueHash: 'abcdef0123456789',
    thresholdHash: null,
    progress: 1,
    error: null,
    createdUser: 'Administrator',
    createdDate: '2026-11-26T10:00:01.000Z',
    startedDate: '2026-11-26T10:00:02.000Z',
    completedDate: '2026-11-26T10:00:09.000Z',
    contrastFromDate: '2026-11-26T09:30:00.000Z',
    contrastToDate: '2026-11-26T09:45:00.000Z',
    newAlertCount: 1,
    ...patch,
  }
}

function result(patch: Partial<FirstResponderResult> = {}): FirstResponderResult {
  return {
    id: 1,
    checkKey: 'runtime.cpu',
    title: 'Processor use is high',
    meaning: 'The mean processor use over the window.',
    familyId: 1,
    severityId: 1,
    subject: 'node-1',
    value: 91.5,
    threshold: 85,
    comparisonId: 1,
    thresholdSourceId: 1,
    unit: '%',
    sampleCount: 30,
    baselineMean: null,
    baselineStandardDeviation: null,
    createdDate: '2026-11-26T10:00:05.000Z',
    contrastValue: 80,
    contrastMatched: false,
    ...patch,
  }
}

describe('first responder status', () => {
  it('counts only pending and running as active', () => {
    expect([1, 2, 3, 4].map(isActive)).toEqual([true, true, false, false])
    expect(isActive(undefined)).toBe(false)
  })

  it('polls the list faster while any report is pending or running', () => {
    expect(listRefetchInterval(undefined)).toBe(listInterval)
    expect(listRefetchInterval([instance(), instance({ statusId: 4 })])).toBe(listInterval)
    expect(listRefetchInterval([instance(), instance({ statusId: 1 })])).toBe(activeInterval)
    expect(anyActive([instance({ statusId: 2 })])).toBe(true)
    expect(listInterval).toBe(10_000)
    expect(activeInterval).toBe(3000)
  })

  it('polls a record only while it is pending or running', () => {
    expect(recordRefetchInterval(1)).toBe(3000)
    expect(recordRefetchInterval(2)).toBe(3000)
    expect(recordRefetchInterval(3)).toBe(false)
    expect(recordRefetchInterval(4)).toBe(false)
    expect(recordRefetchInterval(undefined)).toBe(false)
  })

  it('names and tones each status', () => {
    expect(statusLabelKey(2)).toBe('firstResponder.states.2')
    expect([1, 2, 3, 4].map(statusTone)).toEqual(['neutral', 'info', 'success', 'error'])
  })
})

describe('first responder result labels', () => {
  it('tones an alert as an error and a note as information', () => {
    expect(severityTone(1)).toBe('error')
    expect(severityTone(2)).toBe('info')
    expect(severityLabelKey(1)).toBe('firstResponder.severities.1')
  })

  it('gives each comparison its symbol', () => {
    expect([1, 2, 3, 4].map(comparisonSymbol)).toEqual(['>', '<', '≥', '≤'])
    expect(comparisonSymbol(9)).toBe('?')
  })

  it('builds the label keys of the family, comparison, verdict and threshold source', () => {
    expect(familyLabelKey(17)).toBe('firstResponder.families.17')
    expect(comparisonLabelKey(3)).toBe('firstResponder.comparisons.3')
    expect(verdictKey(4)).toBe('firstResponder.verdicts.4')
    expect(thresholdSourceLabelKey(2)).toBe('firstResponder.sources.2')
  })
})

describe('first responder results', () => {
  const rows = [
    result({ id: 1, severityId: 2, familyId: 7 }),
    result({ id: 2, severityId: 1, familyId: 7 }),
    result({ id: 3, severityId: 2, familyId: 1 }),
    result({ id: 4, severityId: 1, familyId: 4 }),
  ]

  it('puts alerts before notes and keeps the order within each', () => {
    expect(orderResults(rows).map((row) => row.id)).toEqual([2, 4, 1, 3])
    expect(rows.map((row) => row.id)).toEqual([1, 2, 3, 4])
  })

  it('filters by severity, by family and by both, with zero meaning all', () => {
    expect(filterResults(rows, 0, 0).map((row) => row.id)).toEqual([2, 4, 1, 3])
    expect(filterResults(rows, 1, 0).map((row) => row.id)).toEqual([2, 4])
    expect(filterResults(rows, 0, 7).map((row) => row.id)).toEqual([2, 1])
    expect(filterResults(rows, 2, 7).map((row) => row.id)).toEqual([1])
    expect(filterResults(rows, 1, 1)).toEqual([])
  })

  it('lists the families present once each, in order', () => {
    expect(familiesOf(rows)).toEqual([1, 4, 7])
    expect(familiesOf([])).toEqual([])
  })
})

describe('first responder departures', () => {
  it('calls a result new when it did not match before or there was nothing to evaluate', () => {
    expect(departure(result({ contrastValue: 80, contrastMatched: false }))).toBe('new')
    expect(departure(result({ contrastValue: null, contrastMatched: null }))).toBe('new')
    expect(departure(result({ contrastValue: null, contrastMatched: true }))).toBe('new')
  })

  it('calls a result ongoing only when it also matched before', () => {
    expect(departure(result({ contrastValue: 90, contrastMatched: true }))).toBe('ongoing')
  })

  it('names and tones each departure', () => {
    expect(departureLabelKey('new')).toBe('firstResponder.departures.new')
    expect(departureMeaningKey('ongoing')).toBe('firstResponder.departureMeanings.ongoing')
    expect(departureTone('new')).toBe('warning')
    expect(departureTone('ongoing')).toBe('neutral')
  })

  it('works out the change only when there is a value before', () => {
    expect(change(result({ value: 91.5, contrastValue: 80 }))).toBe(11.5)
    expect(change(result({ value: 10, contrastValue: 25 }))).toBe(-15)
    expect(change(result({ value: 10, contrastValue: 0 }))).toBe(10)
    expect(change(result({ contrastValue: null }))).toBeNull()
  })

  it('signs a rise and leaves a fall and no change to the formatter', () => {
    const measure = (value: number) => String(value)

    expect(signed(11.5, measure)).toBe('+11.5')
    expect(signed(-15, measure)).toBe('-15')
    expect(signed(0, measure)).toBe('0')
  })

  it('filters by new and ongoing, alone and with the other filters', () => {
    const rows = [
      result({ id: 1, severityId: 1, contrastValue: 90, contrastMatched: true }),
      result({ id: 2, severityId: 1, contrastValue: 80, contrastMatched: false }),
      result({ id: 3, severityId: 2, contrastValue: null, contrastMatched: null }),
    ]

    expect(filterResults(rows, 0, 0, 'all').map((row) => row.id)).toEqual([1, 2, 3])
    expect(filterResults(rows, 0, 0, 'new').map((row) => row.id)).toEqual([2, 3])
    expect(filterResults(rows, 0, 0, 'ongoing').map((row) => row.id)).toEqual([1])
    expect(filterResults(rows, 1, 0, 'new').map((row) => row.id)).toEqual([2])
  })
})

describe('first responder contrast window', () => {
  const now = new Date('2026-11-26T10:00:00.000Z')

  it('sends no contrast dates for the period just before', () => {
    expect(contrastRequest('before', windowBounds('quarter', now, '', ''), '', '')).toEqual({})
  })

  it('takes the bounds of each window from now or from the custom dates', () => {
    expect(windowBounds('quarter', now, '', '')).toEqual({
      from: new Date('2026-11-26T09:45:00.000Z'),
      to: now,
    })
    expect(windowBounds('hour', now, '', '')).toEqual({
      from: new Date('2026-11-26T09:00:00.000Z'),
      to: now,
    })
    expect(
      windowBounds('custom', now, '2026-11-25T08:00:00.000Z', '2026-11-25T09:30:00.000Z'),
    ).toEqual({
      from: new Date('2026-11-25T08:00:00.000Z'),
      to: new Date('2026-11-25T09:30:00.000Z'),
    })
  })

  it('sends the same period a day earlier', () => {
    expect(contrastRequest('day', windowBounds('hour', now, '', ''), '', '')).toEqual({
      contrastFromDate: '2026-11-25T09:00:00.000Z',
      contrastToDate: '2026-11-25T10:00:00.000Z',
    })
  })

  it('sends a custom contrast period in UTC', () => {
    expect(
      contrastRequest(
        'custom',
        windowBounds('quarter', now, '', ''),
        '2026-11-20T08:00:00.000Z',
        '2026-11-20T08:15:00.000Z',
      ),
    ).toEqual({
      contrastFromDate: '2026-11-20T08:00:00.000Z',
      contrastToDate: '2026-11-20T08:15:00.000Z',
    })
  })

  it('is ready without dates unless the contrast period is custom', () => {
    expect(contrastReady('before', '', '')).toBe(true)
    expect(contrastReady('day', '', '')).toBe(true)
    expect(contrastReady('custom', '', '')).toBe(false)
    expect(contrastReady('custom', '2026-11-20T08:00', '2026-11-20T08:15')).toBe(true)
  })
})

describe('first responder window', () => {
  const now = new Date('2026-11-26T10:00:00.000Z')

  it('leaves the window to the server for the last 15 minutes', () => {
    expect(windowRequest('quarter', now, '', '')).toEqual({
      windowFromDate: null,
      windowToDate: null,
    })
  })

  it('asks for the hour before now and leaves the end to the server', () => {
    expect(windowRequest('hour', now, '', '')).toEqual({
      windowFromDate: '2026-11-26T09:00:00.000Z',
      windowToDate: null,
    })
  })

  it('sends a custom window in UTC', () => {
    expect(
      windowRequest('custom', now, '2026-11-25T08:00:00.000Z', '2026-11-25T09:30:00.000Z'),
    ).toEqual({
      windowFromDate: '2026-11-25T08:00:00.000Z',
      windowToDate: '2026-11-25T09:30:00.000Z',
    })
  })

  it('is ready without dates unless the window is custom', () => {
    expect(windowReady('quarter', '', '')).toBe(true)
    expect(windowReady('hour', '', '')).toBe(true)
    expect(windowReady('custom', '', '')).toBe(false)
    expect(windowReady('custom', '2026-11-25T08:00', '2026-11-25T09:00')).toBe(true)
  })

  it('refuses a custom window that is empty, unreadable or does not run forwards', () => {
    expect(customReady('2026-11-25T08:00', '')).toBe(false)
    expect(customReady('nonsense', '2026-11-25T09:00')).toBe(false)
    expect(customReady('2026-11-25T09:00', '2026-11-25T09:00')).toBe(false)
    expect(customReady('2026-11-25T10:00', '2026-11-25T09:00')).toBe(false)
  })
})

describe('first responder address', () => {
  it('round-trips each kind of address', () => {
    for (const address of [
      { kind: 'list' },
      { kind: 'start' },
      { kind: 'instance', guid },
      { kind: 'result', guid, id: 42 },
    ] as const) {
      expect(decodeFirstResponderAddress(encodeFirstResponderAddress(address))).toEqual(address)
    }
  })

  it('writes the list as no path at all', () => {
    expect(encodeFirstResponderAddress({ kind: 'list' })).toBe('')
    expect(decodeFirstResponderAddress(undefined)).toEqual({ kind: 'list' })
  })

  it('falls back to the list on anything that is not a report', () => {
    expect(decodeFirstResponderAddress('instance:not-a-guid')).toEqual({ kind: 'list' })
    expect(decodeFirstResponderAddress(`replay:${guid}`)).toEqual({ kind: 'list' })
  })

  it('falls back to the report on a result it cannot read', () => {
    expect(decodeFirstResponderAddress(`instance:${guid}/result:abc`)).toEqual({
      kind: 'instance',
      guid,
    })
    expect(decodeFirstResponderAddress(`instance:${guid}/other:1`)).toEqual({
      kind: 'instance',
      guid,
    })
  })

  it('names the cancelled status as the fifth state, which is not active', () => {
    expect(firstResponderStatus.cancelled).toBe(5)
    expect(isActive(firstResponderStatus.cancelled)).toBe(false)
    expect(anyActive([instance({ statusId: firstResponderStatus.cancelled })])).toBe(false)
  })
})
