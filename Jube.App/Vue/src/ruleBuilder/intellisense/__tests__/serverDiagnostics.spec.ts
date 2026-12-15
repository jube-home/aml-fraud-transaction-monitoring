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

import { Text } from '@codemirror/state'
import { describe, expect, it } from 'vitest'
import { compiledCleanly, serverRanges, spansOf } from '../serverDiagnostics'

const doc = Text.of(['If Payload.Amount > 0 Then', '   Return Tru', 'End If'])
const span = (line: number, column?: number | null, endColumn?: number | null) => ({
  start: 0,
  length: 0,
  message: 'm',
  line,
  column,
  endColumn,
})

function covered(line: number, column?: number | null, endColumn?: number | null) {
  const [range] = serverRanges(doc, [span(line, column, endColumn)])

  return doc.sliceString(range!.from, range!.to)
}

describe('server spans in the editor', () => {
  it('I-37 marks the columns the server gave', () => {
    expect(covered(1, 10, 13)).toBe('Tru')
  })

  it('I-38 marks one character when there is no end column', () => {
    expect(covered(1, 10, null)).toBe('T')
  })

  it('I-39 marks the whole line when there is no column', () => {
    expect(covered(1, null, null)).toBe('   Return Tru')
  })

  it('I-40 clamps an end column past the line end', () => {
    expect(covered(1, 10, 99)).toBe('Tru')
  })

  it('I-41 marks the whole line for a column past the end', () => {
    expect(covered(1, 40, 42)).toBe('   Return Tru')
  })

  it('I-42 marks the first line for a negative line', () => {
    expect(covered(-1, null, null)).toBe('If Payload.Amount > 0 Then')
  })

  it('I-43 marks the last line for a line past the end', () => {
    expect(covered(9, null, null)).toBe('End If')
  })

  it('I-44 marks at least one character when the end is before the start', () => {
    expect(covered(1, 10, 5)).toBe('T')
  })

  it('I-45 keeps the code for quick fixes', () => {
    expect(serverRanges(doc, [{ ...span(1, 3, 9), code: 'ResultDiscarded' }])[0]!.code).toBe(
      'ResultDiscarded',
    )
  })

  it('I-46 marks the first line for a line that is not a number', () => {
    expect(covered(Number.NaN, null, null)).toBe('If Payload.Amount > 0 Then')
  })
})

describe('compiled status (D3)', () => {
  it('is compiled only for the Compiled message with no spans', () => {
    expect(compiledCleanly({ message: 'Compiled', errorSpans: [] })).toBe(true)
    expect(compiledCleanly({ message: 'Error', errorSpans: [] })).toBe(false)
    expect(compiledCleanly({ message: null, errorSpans: null })).toBe(false)
    expect(compiledCleanly({ message: 'Compiled', errorSpans: [span(0)] })).toBe(false)
  })

  it('fails open with a notice when the server refuses without a span', () => {
    expect(spansOf({ message: 'Error', errorSpans: [] }, 'fallback')).toEqual([
      { start: 0, length: 0, line: 0, message: 'Error' },
    ])
    expect(spansOf({ message: '', errorSpans: null }, 'fallback')[0]!.message).toBe('fallback')
    expect(spansOf({ message: 'Compiled', errorSpans: [] }, 'fallback')).toEqual([])
  })
})
