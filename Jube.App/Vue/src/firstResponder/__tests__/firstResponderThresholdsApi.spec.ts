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
  activeTone,
  decodeThresholdAddress,
  draftIssue,
  draftValue,
  encodeThresholdAddress,
  formatWhen,
  groupByFamily,
  isOverridden,
  matchesFilter,
  savesAsReset,
  sourceTone,
  storedOf,
  thresholdActionKeys,
  thresholdVersionsKey,
  thresholdsKey,
  versionValueKey,
  type FirstResponderThreshold,
  type FirstResponderThresholdVersion,
} from '../firstResponderThresholdsApi'

function threshold(overrides: Partial<FirstResponderThreshold> = {}): FirstResponderThreshold {
  return {
    key: 'Runtime.CpuShare',
    familyId: 1,
    severityId: 1,
    title: 'CPU share',
    meaning: 'How much of the processor the node used.',
    unit: 'percent',
    comparisonId: 1,
    default: 80,
    overrideValue: null,
    effectiveValue: 80,
    sourceId: 1,
    active: true,
    isSet: false,
    valueEditable: true,
    orphaned: false,
    min: 0,
    max: 100,
    version: 0,
    updatedUser: null,
    updatedDate: null,
    ...overrides,
  }
}

function version(
  overrides: Partial<FirstResponderThresholdVersion> = {},
): FirstResponderThresholdVersion {
  return {
    version: 1,
    actionId: 1,
    overrideValue: 90,
    active: true,
    revertedFromVersion: null,
    changeNote: null,
    createdUser: 'Administrator',
    createdDate: '2026-12-08T10:00:00Z',
    ...overrides,
  }
}

describe('the first responder threshold address', () => {
  it('round trips a check key, including one that needs escaping', () => {
    for (const key of ['Runtime.CpuShare', 'Http.Route/api:x y']) {
      const text = encodeThresholdAddress({ kind: 'threshold', key })

      expect(text.startsWith('threshold:')).toBe(true)
      expect(decodeThresholdAddress(text)).toEqual({ kind: 'threshold', key })
    }
  })

  it('falls back to the list for an empty, foreign or malformed address', () => {
    expect(encodeThresholdAddress({ kind: 'list' })).toBe('')
    for (const text of [
      undefined,
      '',
      'threshold:',
      'setting:Runtime.CpuShare',
      'threshold:%E0%A4%A',
    ]) {
      expect(decodeThresholdAddress(text)).toEqual({ kind: 'list' })
    }
  })
})

describe('the first responder threshold keys', () => {
  it('nests the versions of a check under the list it invalidates with', () => {
    expect(thresholdsKey()).toEqual(['service', 'FirstResponderThreshold'])
    expect(thresholdVersionsKey('Runtime.CpuShare').slice(0, 2)).toEqual([...thresholdsKey()])
  })

  it('names a label for every action a version can record', () => {
    expect(Object.keys(thresholdActionKeys)).toEqual(['1', '2', '3'])
  })
})

describe('the first responder threshold draft', () => {
  it('starts from the override, empty when the check uses its default', () => {
    expect(storedOf(threshold())).toBe('')
    expect(storedOf(threshold({ overrideValue: 90, isSet: true }))).toBe('90')
  })

  it('refuses what the server would refuse, at the limits of the check', () => {
    expect(draftIssue(threshold(), '', true)).toBe('empty')
    expect(draftIssue(threshold(), 'ninety', true)).toBe('notNumber')
    expect(draftIssue(threshold(), 'Infinity', true)).toBe('notNumber')
    expect(draftIssue(threshold(), '-1', true)).toBe('low')
    expect(draftIssue(threshold(), '100.5', true)).toBe('high')
    expect(draftIssue(threshold(), '0', true)).toBeNull()
    expect(draftIssue(threshold(), '100', true)).toBeNull()
  })

  it('allows an empty threshold when the check is switched off or already overridden', () => {
    expect(draftIssue(threshold(), '', false)).toBeNull()
    expect(draftIssue(threshold({ isSet: true, overrideValue: 90 }), '', true)).toBeNull()
  })

  it('never judges the value of a check whose threshold is fixed', () => {
    const fixed = threshold({ key: 'Runtime.Failed', valueEditable: false })

    expect(draftIssue(fixed, 'anything', true)).toBeNull()
    expect(draftValue(fixed, '5')).toBeNull()
  })

  it('sends a number, or null to keep the default', () => {
    expect(draftValue(threshold(), ' 90 ')).toBe(90)
    expect(draftValue(threshold(), '')).toBeNull()
  })

  it('turns an empty save of an evaluated, overridden check into a reset', () => {
    const set = threshold({ isSet: true, overrideValue: 90 })

    expect(savesAsReset(set, '', true)).toBe(true)
    expect(savesAsReset(set, '', false)).toBe(false)
    expect(savesAsReset(set, '95', true)).toBe(false)
    expect(savesAsReset(threshold(), '', true)).toBe(false)
  })
})

describe('the first responder threshold list helpers', () => {
  it('groups by family in the order the server sent them', () => {
    const groups = groupByFamily([
      threshold({ key: 'a', familyId: 3 }),
      threshold({ key: 'b', familyId: 1 }),
      threshold({ key: 'c', familyId: 3 }),
    ])

    expect(groups.map((group) => group.familyId)).toEqual([3, 1])
    expect(groups[0]!.items.map((item) => item.key)).toEqual(['a', 'c'])
  })

  it('finds a check by key, title, meaning or family, ignoring case', () => {
    expect(matchesFilter(threshold(), '')).toBe(true)
    expect(matchesFilter(threshold(), 'cpushare')).toBe(true)
    expect(matchesFilter(threshold(), 'PROCESSOR')).toBe(true)
    expect(matchesFilter(threshold(), 'runtime family', 'Runtime family')).toBe(true)
    expect(matchesFilter(threshold(), 'memory')).toBe(false)
  })

  it('marks an override and a switched off check apart from the default', () => {
    expect(isOverridden(threshold({ isSet: true }))).toBe(true)
    expect(isOverridden(threshold())).toBe(false)
    expect(sourceTone({ sourceId: 2 })).toBe('warning')
    expect(sourceTone({ sourceId: 1 })).toBe('neutral')
    expect(activeTone(true)).toBe('success')
    expect(activeTone(false)).toBe('warning')
  })
})

describe('the first responder threshold history', () => {
  it('names a version without a value as the default or as switched off', () => {
    expect(versionValueKey(version())).toBeNull()
    expect(versionValueKey(version({ overrideValue: null, actionId: 2 }))).toBe(
      'firstResponder.thresholds.defaultValue',
    )
    expect(versionValueKey(version({ overrideValue: null, active: false }))).toBe(
      'firstResponder.thresholds.off',
    )
  })

  it('formats a date through the page and passes anything unreadable through', () => {
    expect(formatWhen(null, () => 'x')).toBe('')
    expect(formatWhen('2026-12-08T10:00:00Z', () => 'formatted')).toBe('formatted')
    expect(formatWhen('not a date', () => 'formatted')).toBe('not a date')
  })
})
