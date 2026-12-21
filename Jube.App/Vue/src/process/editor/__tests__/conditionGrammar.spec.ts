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
  ConditionRefused,
  comparisonOf,
  parseCondition,
  type ConditionNode,
} from '../conditionGrammar'
import { hasTemplateDelimiter } from '../delimiters'
import { parseVariables, serialiseVariables, undeclaredVariableIn } from '../processVariables'
import { readInputs, readOutputs, writeInputs, writeOutputs } from '../moddleAccess'
import { load } from './support'
import fixture from './conditionFixture.json'

const accepted = [
  'a',
  'not a',
  'empty a',
  "a eq 'x'",
  'a lt -2.5',
  'a or b and c',
  '(a or b) and c',
  'not(a)',
  "a eq 'Σ 9 _.:/@+,-'",
  "not empty review_outcome and review_outcome eq 'approve'",
]

const refused = [
  '',
  'a.b',
  'a[0]',
  'a()',
  'a(b)',
  'fn:x(a)',
  'a ? b : c',
  'a = b',
  'a == b',
  'a && b',
  '!a',
  'a + b',
  'a;b',
  "''.getClass()",
  'execution',
  'jubeSecret',
  'a b',
  'eq eq',
  '(a',
  'a)',
  'a\tand b',
  '${a}',
  "a eq '${b}'",
  'a eq "x"',
  '1and a',
  'empty 1',
  'a div b',
  "'text'",
  'null',
]

const words = [
  'and',
  'or',
  'not',
  'empty',
  'eq',
  '(',
  ')',
  "'",
  'a',
  '.',
  '$',
  '{',
  '}',
  '=',
  ' ',
  '1',
]

function seeded(seed: number): (limit: number) => number {
  let state = seed

  return (limit) => {
    state = (state * 48271) % 2147483647

    return state % limit
  }
}

function accepts(input: string): boolean {
  try {
    parseCondition(input)

    return true
  } catch (error) {
    if (error instanceof ConditionRefused) return false

    throw error
  }
}

const token = /[ ()]|'[\p{L}\p{Nd} _.:/@+,-]*'|-?[0-9]+(?:\.[0-9]+)?|[A-Za-z_][A-Za-z0-9_]*/gu

function onlyTokens(text: string): boolean {
  return text.length > 0 && text.replace(token, '') === ''
}

function depthOf(node: ConditionNode): number {
  return 1 + Math.max(0, ...node.children.map(depthOf))
}

describe('condition grammar', () => {
  it.each(accepted)('accepts %s', (input) => {
    expect(accepts(input)).toBe(true)
  })

  it.each(refused)('refuses %s', (input) => {
    expect(accepts(input)).toBe(false)
  })

  it('agrees with the server on every shared input', () => {
    expect(fixture).toHaveLength(200)

    const different = fixture.filter((entry) => accepts(entry.input) !== entry.accepted)

    expect(different).toEqual([])
  })

  it('raises only its own refusal and accepts only the alphabet under seeded chaos', () => {
    const next = seeded(72)
    const corpus = [...accepted, ...refused]

    for (let iteration = 0; iteration < 500; iteration++) {
      let input = corpus[next(corpus.length)]!

      for (let mutation = 0; mutation <= next(3); mutation++) {
        const at = next(input.length + 1)
        const addition =
          next(4) === 0 ? String.fromCharCode(next(65535)) : ` ${words[next(words.length)]!}`

        input = input.slice(0, at) + addition + input.slice(at + next(2))
      }

      if (!accepts(input)) continue

      expect(onlyTokens(input.trim()), `iteration ${iteration}`).toBe(true)
      expect(depthOf(parseCondition(input))).toBeLessThanOrEqual(61)
    }
  })

  it('finds the comparison a flow can be named from', () => {
    expect(comparisonOf("not empty a and a eq 'x'")).toEqual({ variable: 'a', value: 'x' })
    expect(comparisonOf('a gt 1')).toBeNull()
    expect(comparisonOf('${a}')).toBeNull()
  })
})

describe('neutral document helpers', () => {
  it('finds every template delimiter and leaves Jube tokens alone', () => {
    for (const text of ['${a}', '#{a}', '{{a', 'a}}', '<%', '%>'])
      expect(hasTemplateDelimiter(text)).toBe(true)

    expect(hasTemplateDelimiter('[@name@] and {"a":1}')).toBe(false)
  })

  it('reads and writes the declared variables of a process', () => {
    expect(parseVariables('a|b, c  a')).toEqual(['a', 'b', 'c'])
    expect(serialiseVariables(['a', 'b'])).toBe('a|b')
    expect(serialiseVariables([])).toBeNull()
    expect(undeclaredVariableIn("The variable 'queue' used on 'f' is not declared")).toBe('queue')
    expect(undeclaredVariableIn('Something else')).toBeNull()
  })

  it('writes a bound parameter as an attribute that survives a round trip', async () => {
    const loaded = await load()
    const task = loaded.element('close')

    writeInputs(loaded.services, task, [{ name: 'caseId', value: '', variable: 'caseId' }])
    writeOutputs(loaded.services, task, [{ name: 'note', value: '', variable: 'close_result' }])

    const xml = await loaded.xml()

    expect(xml).toContain('jube:variable="caseId"')
    expect(xml).toContain('http://jube.io/schema/process/1.0')
    expect(hasTemplateDelimiter(xml)).toBe(false)
    expect(readInputs(task)).toEqual([{ name: 'caseId', value: '', variable: 'caseId' }])
    expect(readOutputs(task)).toEqual([{ name: 'note', value: '', variable: 'close_result' }])
  })
})
