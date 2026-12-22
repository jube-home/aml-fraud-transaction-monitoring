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
import { blockDepthAfter, dedentOnInput, formatRuleText, indentLevelFor } from '../format'

const lines = (...parts: string[]): string => parts.join('\n')

describe('formatRuleText keeps single-line Ifs apart from the lines after them', () => {
  it.each([
    [
      'E-01 inline If followed by a block If',
      lines(
        'If Payload.Amount > 1 Then Return True',
        'If Payload.Count > 1 Then',
        'Return True',
        'End If',
        'Return False',
      ),
      lines(
        'If Payload.Amount > 1 Then Return True',
        'If Payload.Count > 1 Then',
        '  Return True',
        'End If',
        'Return False',
      ),
    ],
    [
      'E-02 inline If followed by an assignment',
      lines('If Payload.Amount > 1 Then Return True', 'Matched = Payload.Flag'),
      lines('If Payload.Amount > 1 Then Return True', 'Matched = Payload.Flag'),
    ],
    [
      'E-03 two inline Ifs',
      lines(
        'If Payload.Amount > 1 Then Return True',
        'If Payload.Count > 1 Then Return True',
        'Return False',
      ),
      lines(
        'If Payload.Amount > 1 Then Return True',
        'If Payload.Count > 1 Then Return True',
        'Return False',
      ),
    ],
    [
      'E-04 inline If with Else followed by a block If',
      lines(
        'If Payload.Amount > 1 Then Return True Else Return False',
        'If Payload.Count > 1 Then',
        'Return True',
        'End If',
      ),
      lines(
        'If Payload.Amount > 1 Then Return True Else Return False',
        'If Payload.Count > 1 Then',
        '  Return True',
        'End If',
      ),
    ],
  ])('%s', (_, input, expected) => {
    expect(formatRuleText(input)).toBe(expected)
  })
})

describe('formatRuleText lays out blocks', () => {
  it.each([
    [
      'E-05 ElseIf chain',
      lines(
        'If Payload.Amount > 1 Then',
        'Return True',
        'ElseIf Payload.Count > 1 Then',
        'Return True',
        'Else',
        'Return False',
        'End If',
      ),
      lines(
        'If Payload.Amount > 1 Then',
        '  Return True',
        'ElseIf Payload.Count > 1 Then',
        '  Return True',
        'Else',
        '  Return False',
        'End If',
      ),
    ],
    [
      'E-06 nested If three deep',
      lines('If a Then', 'If b Then', 'If c Then', 'Return True', 'End If', 'End If', 'End If'),
      lines(
        'If a Then',
        '  If b Then',
        '    If c Then',
        '      Return True',
        '    End If',
        '  End If',
        'End If',
      ),
    ],
    [
      'E-07 Select Case with Case Else',
      lines(
        'Select Case Payload.Country',
        'Case "GB"',
        'Return True',
        'Case Else',
        'Return False',
        'End Select',
      ),
      lines(
        'Select Case Payload.Country',
        'Case "GB"',
        '  Return True',
        'Case Else',
        '  Return False',
        'End Select',
      ),
    ],
    [
      'E-08 Select inside If',
      lines(
        'If a Then',
        'Select Case Payload.Count',
        'Case 1',
        'Return True',
        'End Select',
        'End If',
      ),
      lines(
        'If a Then',
        '  Select Case Payload.Count',
        '  Case 1',
        '    Return True',
        '  End Select',
        'End If',
      ),
    ],
    [
      'E-09 abstraction rule with Exit For and Continue For',
      lines(
        'If Payload.Amount < 1 Then Continue For',
        'Matched = True',
        'If Cursor.Position = 5 Then Exit For',
      ),
      lines(
        'If Payload.Amount < 1 Then Continue For',
        'Matched = True',
        'If Cursor.Position = 5 Then Exit For',
      ),
    ],
    [
      'E-10 Dim and Static lines',
      lines(
        '  Static seen As Integer',
        '   Dim total As Double = Payload.Amount',
        'Matched = seen > 1',
      ),
      lines('Static seen As Integer', 'Dim total As Double = Payload.Amount', 'Matched = seen > 1'),
    ],
    [
      'E-11 mixed-case keywords keep their case',
      lines('if a then', 'return true', 'end if'),
      lines('if a then', '  return true', 'end if'),
    ],
    [
      'E-12 End If with a double space',
      lines('If a Then', 'Return True', 'End  If'),
      lines('If a Then', '  Return True', 'End If'),
    ],
  ])('%s', (_, input, expected) => {
    expect(formatRuleText(input)).toBe(expected)
  })
})

describe('formatRuleText normalises whitespace', () => {
  it.each([
    [
      'E-13 tabs become the indent unit',
      'If a Then\n\tReturn True\nEnd If',
      'If a Then\n  Return True\nEnd If',
    ],
    [
      'E-14 CRLF becomes LF',
      'If a Then\r\nReturn True\r\nEnd If',
      'If a Then\n  Return True\nEnd If',
    ],
    [
      'E-15 lone CR becomes LF',
      'If a Then\rReturn True\rEnd If',
      'If a Then\n  Return True\nEnd If',
    ],
    ['E-16 trailing spaces go', 'Return True   ', 'Return True'],
    ['E-17 leading blank lines go', '\n\nReturn True', 'Return True'],
    [
      'E-18 three blank lines become one',
      'Matched = a\n\n\n\nReturn True',
      'Matched = a\n\nReturn True',
    ],
    ['E-19 whitespace only is empty', '  \n\t\n  ', ''],
    ['E-20 single line without a newline', 'Return True', 'Return True'],
  ])('%s', (_, input, expected) => {
    expect(formatRuleText(input)).toBe(expected)
  })

  it('E-17 note: a leading blank line is not kept', () => {
    expect(formatRuleText('\nReturn True').startsWith('\n')).toBe(false)
  })
})

describe('formatRuleText leaves literals byte-identical', () => {
  it.each([
    ['E-21 spaces', '"a   b"'],
    ['E-22 parentheses', '"( ( a ) )"'],
    ['E-23 commas', '"a ,b , c"'],
    ['E-24 AND', '"x AND  y"'],
    ['E-25 Then', '"x  Then  y"'],
    ['E-26 apostrophe', `"it's  here"`],
    ['E-27 doubled quotes', '"a""  b"'],
  ])('%s', (_, literal) => {
    expect(formatRuleText(`Return Payload.Country = ${literal}`)).toBe(
      `Return Payload.Country = ${literal}`,
    )
  })

  it('E-28 an unterminated literal is kept to the end of the line', () => {
    expect(formatRuleText('Return Payload.Country = "abc  def')).toBe(
      'Return Payload.Country = "abc  def',
    )
  })
})

describe('formatRuleText preserves comments', () => {
  it.each([
    ['E-29 own line', "' note\nReturn True", "' note\nReturn True"],
    [
      'E-30 after Then',
      "If a Then ' note\nReturn True\nEnd If",
      "If a Then ' note\n  Return True\nEnd If",
    ],
    [
      'E-31 after End If',
      "If a Then\nReturn True\nEnd If ' done",
      "If a Then\n  Return True\nEnd If ' done",
    ],
    ['E-32 containing If x Then', "' If x Then\nReturn True", "' If x Then\nReturn True"],
    ['E-33 containing a quote', `' say "hi"\nReturn True`, `' say "hi"\nReturn True`],
  ])('%s', (_, input, expected) => {
    expect(formatRuleText(input)).toBe(expected)
  })

  it('E-34 a comment inside a multi-line condition stops the lines being joined', () => {
    const input = lines('If a AND', "b ' why", 'Then', 'Return True', 'End If')

    expect(formatRuleText(input).split('\n')).toContain("  b ' why")
  })
})

describe('formatRuleText wraps long conditions', () => {
  const condition = (length: number): string => {
    const head = 'If Payload.Country = "'
    const tail = '" Then'

    return head + 'x'.repeat(length - head.length - tail.length) + tail
  }

  it('E-35 a 91 character condition with no group is kept on its line', () => {
    expect(formatRuleText(condition(91) + '\nReturn True\nEnd If').split('\n')[0]).toBe(
      condition(91),
    )
  })

  it('E-36 a 90 character condition does not wrap', () => {
    expect(formatRuleText(condition(90) + '\nReturn True\nEnd If').split('\n')[0]).toBe(
      condition(90),
    )
  })

  it('E-37 a NOT group over the limit opens on its own line', () => {
    const inner = Array.from({ length: 6 }, (_, i) => `Payload.Amount${i} > ${i}`).join(' AND ')
    const output = formatRuleText(`If NOT (${inner}) Then\nReturn True\nEnd If`)

    expect(output.split('\n')[0]).toBe('If')
    expect(output.split('\n')[1]).toBe('  NOT (')
  })

  it('E-38 OR and AND mix splits at the top level only', () => {
    const output = formatRuleText(
      `If (${'Payload.Amount > 1 AND Payload.Count > 1'} OR ${'Payload.Country = "GB" AND Payload.Flag'} OR Payload.Annotation = "x") Then\nReturn True\nEnd If`,
    )

    expect(output.split('\n')).toEqual([
      'If (',
      '  Payload.Amount > 1 AND',
      '  Payload.Count > 1 OR',
      '  Payload.Country = "GB" AND',
      '  Payload.Flag OR',
      '  Payload.Annotation = "x"',
      ') Then',
      '  Return True',
      'End If',
    ])
  })

  it('E-39 a line ending in _ is not joined', () => {
    const input = lines(
      'If Payload.Amount > 1 AND _',
      'Payload.Count > 1 Then',
      'Return True',
      'End If',
    )

    expect(formatRuleText(input)).toBe(
      lines('If Payload.Amount > 1 AND _', '  Payload.Count > 1 Then', '  Return True', 'End If'),
    )
  })

  it('E-40 a 200 character literal in a condition stays whole', () => {
    const literal = '"' + 'y'.repeat(200) + '"'
    const output = formatRuleText(
      `If Payload.Country = ${literal} AND Payload.Amount > 1 Then\nReturn True\nEnd If`,
    )

    expect(output).toContain(literal)
    expect(formatRuleText(output)).toBe(output)
  })

  it('E-41 an If( call at the start of an assignment is not a conditional', () => {
    expect(formatRuleText('Matched = If(Payload.Amount > 1, True, False)')).toBe(
      'Matched = If(Payload.Amount > 1, True, False)',
    )
  })

  it('E-42 a nested group over the limit is expanded inside its parent', () => {
    const inner = Array.from({ length: 5 }, (_, i) => `Payload.Amount${i} > ${i}`).join(' OR ')
    const output = formatRuleText(`If (Payload.Flag AND (${inner})) Then\nReturn True\nEnd If`)

    expect(output).toContain('\n  (\n')
    expect(formatRuleText(output)).toBe(output)
  })
})

describe('formatRuleText recognises Then and If written tightly', () => {
  it.each([
    ['E-43 )Then', 'If (a)Then\nReturn True\nEnd If', 'If (a)Then\n  Return True\nEnd If'],
    ['E-44 THEN and then', 'IF a THEN\nreturn true\nEND IF', 'IF a THEN\n  return true\nEND IF'],
    [
      'E-45 If( as a conditional',
      'If(a) Then\nReturn True\nEnd If',
      'If(a) Then\n  Return True\nEnd If',
    ],
    [
      'E-46 ElseIf(',
      'If a Then\nReturn True\nElseIf(b) Then\nReturn False\nEnd If',
      'If a Then\n  Return True\nElseIf(b) Then\n  Return False\nEnd If',
    ],
  ])('%s', (_, input, expected) => {
    expect(formatRuleText(input)).toBe(expected)
  })
})

describe('indentLevelFor and blockDepthAfter', () => {
  it.each([
    ['E-47 after a block If', 'If a Then', 1],
    ['E-48 after an inline If', 'If a Then Return True', 0],
    ['E-49 inside two blocks', 'If a Then\nIf b Then', 2],
    ['E-50 after Select Case', 'Select Case x', 1],
    ['E-51 after End If', 'If a Then\nReturn True\nEnd If', 0],
    ['E-52 after )Then', 'If (a)Then', 1],
  ])('%s', (_, text, depth) => {
    expect(blockDepthAfter(text)).toBe(depth)
  })

  it('E-53 a closer is placed one level out', () => {
    expect(indentLevelFor('If a Then\nReturn True', 'End If')).toBe(0)
  })

  it('E-54 a middle is placed one level out', () => {
    expect(indentLevelFor('If a Then\nIf b Then\nReturn True', 'Else')).toBe(1)
  })
})

describe('dedentOnInput', () => {
  it.each([
    ['E-55', 'end if', true],
    ['E-56', 'End If ', false],
    ['E-57', '  else', true],
    ['E-58', 'elseif', true],
    ['E-59', 'case', true],
    ['E-60', 'End Select', true],
    ['E-61', 'next', true],
    ['E-62', 'Welse', false],
  ])('%s %s', (_, text, matches) => {
    expect(dedentOnInput.test(text)).toBe(matches)
  })
})
