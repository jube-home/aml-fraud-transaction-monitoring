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
import { colourRules, localProblems } from '../intellisense/diagnostics'
import { buildVocabulary } from '../intellisense/typeResolver'
import { baseWords, cursorWords, fields } from '../intellisense/__tests__/vocabularyFixture'
import { colourOf } from '../language/ruleLanguage'
import { tokenise } from '../language/tokens'

const general = buildVocabulary(baseWords)
const abstraction = buildVocabulary([...baseWords, ...cursorWords])
const kinds = [
  ['general', general],
  ['abstraction', abstraction],
] as const

const texts = [
  'If Payload.Amount > 1 Then Exit For',
  'If Payload.Amount > 1 Then Continue For',
  'For Each x In y\nNext',
  'Exit Do',
  'Return Payload.Amount > 1',
  'Matched = Cursor.Position = 3',
  "Return Payload.Amount > 1 ' why",
  'Return Payload.Amount >= 1e5',
  'Return Payload.Amount > #2026-01-31#',
]

describe('editor colours agree with local problems per rule kind', () => {
  it.each(kinds)('%s: a flagged word is never coloured as language', (_, vocabulary) => {
    const rules = colourRules(vocabulary)

    for (const text of texts) {
      const flagged = localProblems(text, fields, vocabulary)

      text.split('\n').forEach((lineText, line) => {
        for (const token of tokenise(lineText)) {
          const colour = colourOf(token.type, token.text, rules)
          const isFlagged = flagged.some(
            (problem) =>
              problem.line === line &&
              problem.column <= token.from &&
              token.to <= problem.endColumn,
          )

          if (isFlagged) expect([null, 'word'], `${text} ${token.text}`).toContain(colour)
        }
      })
    }
  })

  it('colours Exit For as a scan word only where it is allowed', () => {
    const scan = tokenise('Exit For').find((token) => token.type === 'scan')!

    expect(colourOf(scan.type, scan.text, colourRules(abstraction))).toBe('scan')
    expect(colourOf(scan.type, scan.text, colourRules(general))).toBeNull()
  })
})
