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
import { ensureSyntaxTree } from '@codemirror/language'
import { EditorState } from '@codemirror/state'
import { describe, expect, it } from 'vitest'
import { ruleLanguage } from '../language/ruleLanguage'

describe('ruleLanguage', () => {
  it('is a language and a highlighter', () => {
    expect(ruleLanguage(/^\s*end/)).toHaveLength(2)
  })

  it('parses a rule document without failing', () => {
    const state = EditorState.create({
      doc: "If Payload.Amount > 10 Then\n  Return True ' big\nEnd If",
      extensions: ruleLanguage(/^\s*end/),
    })

    expect(ensureSyntaxTree(state, state.doc.length, 1000)).not.toBeNull()
  })

  it('marks a quote as the start of a line comment', () => {
    const state = EditorState.create({ doc: 'x', extensions: ruleLanguage(/^\s*end/) })

    expect(state.languageDataAt<{ line: string }>('commentTokens', 0)).toEqual([{ line: "'" }])
  })

  it('takes the indent-on-input pattern it is given', () => {
    const pattern = /^\s*end/
    const state = EditorState.create({ doc: 'x', extensions: ruleLanguage(pattern) })

    expect(state.languageDataAt<RegExp>('indentOnInput', 0)).toEqual([pattern])
  })
})
