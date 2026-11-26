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
  formGuidOf,
  formKeyOf,
  formVariableIssue,
  outcomeIssue,
  parseFormVariables,
  parseOutcomes,
  serialiseFormVariables,
  serialiseOutcomes,
  suggestKey,
} from '../outcomes'

describe('outcomes', () => {
  it('writes choices as key:Label joined by bars and the keys that need a reason separately', () => {
    const written = serialiseOutcomes([
      { key: 'acknowledged', label: 'Acknowledged', needsReason: false },
      { key: 'escalate', label: 'Escalate to engineering', needsReason: true },
      { key: 'falsealarm', label: 'False alarm', needsReason: true },
    ])

    expect(written).toEqual({
      outcomes: 'acknowledged:Acknowledged|escalate:Escalate to engineering|falsealarm:False alarm',
      needsReason: 'escalate,falsealarm',
    })
  })

  it('round-trips what the platform library writes', () => {
    const outcomes = parseOutcomes('a:Alpha|b:Beta: with colon', 'b')

    expect(outcomes).toEqual([
      { key: 'a', label: 'Alpha', needsReason: false },
      { key: 'b', label: 'Beta: with colon', needsReason: true },
    ])
    expect(serialiseOutcomes(outcomes)).toEqual({
      outcomes: 'a:Alpha|b:Beta: with colon',
      needsReason: 'b',
    })
  })

  it('writes nothing when there are no usable choices, so the properties are removed', () => {
    expect(serialiseOutcomes([])).toEqual({ outcomes: null, needsReason: null })
    expect(serialiseOutcomes([{ key: '', label: '', needsReason: true }])).toEqual({
      outcomes: null,
      needsReason: null,
    })
  })

  it('names the problem with a row using the platform rules', () => {
    const rows = [
      { key: 'Approve', label: 'Yes', needsReason: false },
      { key: 'ok', label: 'Fine', needsReason: false },
      { key: 'ok', label: 'Again', needsReason: false },
      { key: 'bad', label: 'a|b', needsReason: false },
      { key: 'dollar', label: 'x${y}', needsReason: false },
      { key: 'long', label: '', needsReason: false },
    ]

    expect(rows.map((_row, index) => outcomeIssue(rows, index))).toEqual([
      'key',
      null,
      'duplicate',
      'label',
      'label',
      'label',
    ])
  })

  it('suggests a key from a label', () => {
    expect(suggestKey('Escalate to engineering')).toBe('escalate-to-engineering')
    expect(suggestKey('  Café Ünder!  ')).toBe('cafe-under')
    expect(suggestKey('123 go')).toBe('go')
    expect(suggestKey('')).toBe('')
    expect(suggestKey('x'.repeat(50)).length).toBe(32)
  })

  it('writes and reads form variables as variable=Field joined by bars', () => {
    const rows = [
      { variable: 'amount', field: 'Amount' },
      { variable: 'reason', field: 'Reason for refusal' },
    ]

    expect(serialiseFormVariables(rows)).toBe('amount=Amount|reason=Reason for refusal')
    expect(parseFormVariables('amount=Amount|reason=Reason for refusal')).toEqual(rows)
    expect(serialiseFormVariables([])).toBeNull()
  })

  it('refuses variable names the platform would drop', () => {
    const rows = [
      { variable: 'jubeThing', field: 'A' },
      { variable: '1x', field: 'A' },
      { variable: 'ok', field: 'A' },
      { variable: 'ok', field: 'B' },
      { variable: 'fine', field: '' },
    ]

    expect(rows.map((_row, index) => formVariableIssue(rows, index))).toEqual([
      'variable',
      'variable',
      null,
      'duplicate',
      'field',
    ])
  })

  it('moves between a form guid and the form key', () => {
    const guid = '5b7c1d0e-0000-4000-8000-000000000001'

    expect(formKeyOf(guid)).toBe(`jube-case-form:${guid}`)
    expect(formGuidOf(`jube-case-form:${guid}`)).toBe(guid)
    expect(formKeyOf('  ')).toBeNull()
    expect(formGuidOf('other')).toBe('')
  })
})
