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
import { localProblems, loopAdvice } from '../diagnostics'
import { buildVocabulary } from '../typeResolver'
import { baseWords, cursorWords, fields } from './vocabularyFixture'

const general = buildVocabulary(baseWords)
const abstraction = buildVocabulary([...baseWords, ...cursorWords])

function advice(text: string, vocabulary = general) {
  return localProblems(text, fields, vocabulary).map((problem) => [
    problem.name,
    loopAdvice(problem, vocabulary),
  ])
}

describe('loop words agree with the server per rule kind', () => {
  it.each([
    ['For Each x In y\nNext', 'For'],
    ['While True\nEnd While', 'While'],
    ['Do\nLoop', 'Do'],
    ['Do Until True\nLoop', 'Until'],
    ['GoTo here', 'GoTo'],
  ])('refuses %j in every kind as a loop (L)', (text, word) => {
    expect(advice(text)).toContainEqual([word, 'loop'])
    expect(advice(text, abstraction)).toContainEqual([word, 'loopInScan'])
  })

  it('says Exit For and Continue For are for abstraction rules only outside them', () => {
    expect(advice('If Payload.Amount > 1 Then Exit For')).toEqual([['Exit For', 'scanOnly']])
    expect(advice('If Payload.Amount > 1 Then Continue For')).toEqual([
      ['Continue For', 'scanOnly'],
    ])
    expect(advice('If Payload.Amount > 1 Then Exit For', abstraction)).toEqual([])
  })

  it('treats a bare Exit Do or Exit While as a loop word even in an abstraction rule', () => {
    expect(advice('Exit Do', abstraction).map(([, kind]) => kind)).toContain('loopInScan')
    expect(advice('Exit While', abstraction).map(([, kind]) => kind)).toContain('loopInScan')
  })

  it('does not flag Exit For written inside text', () => {
    expect(advice('Return Payload.Country = "Exit For"')).toEqual([])
  })

  it('gives no loop advice for an ordinary word', () => {
    expect(advice('Return Payload.Amount > Foo')).toEqual([['Foo', undefined]])
  })
})
