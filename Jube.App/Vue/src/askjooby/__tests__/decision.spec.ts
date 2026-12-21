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
  codeSegments,
  decisionDetail,
  decisionLabel,
  proposalTags,
  readDecision,
  readProposal,
  toolWords,
  words,
  type DecisionSay,
} from '../decision'

const say: DecisionSay = (_key, fallback) => fallback

describe('decision', () => {
  it('turns tool and field names into words', () => {
    expect(words('caseWorkflowGuid')).toBe('Case workflow guid')
    expect(words('SQLText')).toBe('Sql text')
    expect(toolWords('AskJoobyPromptAdditionInsert')).toBe('Prompt addition insert')
  })

  it('reads a memory proposal with its tags', () => {
    const proposal = readProposal(
      say,
      'Remember',
      JSON.stringify({ content: 'Prefers SQL', kind: 'Fact', scope: 'User' }),
    )

    expect(proposal).toMatchObject({ memory: true, body: 'Prefers SQL', fields: [] })
    expect(proposalTags(say, proposal)).toEqual(['Fact', 'Only you'])
  })

  it('unwraps a single argument object and flattens what is nested', () => {
    const proposal = readProposal(
      say,
      'CaseNoteInsert',
      JSON.stringify({ model: { caseId: 1, done: true, at: { tags: ['a', 'b'] } } }),
    )

    expect(proposal.fields).toEqual([
      { name: 'caseId', value: '1' },
      { name: 'done', value: 'Yes' },
      { name: 'at tags', value: 'a, b' },
    ])
  })

  it('keeps detail that is not an object as the body', () => {
    expect(readProposal(say, 'CaseNoteInsert', 'not json').body).toBe('not json')
    expect(readProposal(say, 'CaseNoteInsert', '[1]').body).toBe('[1]')
  })

  it('splits back-ticked code from text', () => {
    expect(codeSegments('set `x` now')).toEqual([
      { code: false, text: 'set ' },
      { code: true, text: 'x' },
      { code: false, text: ' now' },
    ])
  })

  it('recognises an approval and a decline', () => {
    const approved = readDecision(
      say,
      'I approve that change (CaseNoteInsert). Please go ahead.\n{"caseId":1}',
    )

    expect(approved).toEqual({ approved: true, tool: 'CaseNoteInsert', detail: '{"caseId":1}' })
    expect(decisionLabel(say, approved!)).toBe('Approved: CaseNoteInsert')
    expect(decisionDetail(say, approved!)).toBe('Case id: 1')

    const declined = readDecision(say, 'I decline that change (Remember). Do not make it.')

    expect(decisionLabel(say, declined!)).toBe('Not remembered')
    expect(decisionDetail(say, declined!)).toBeNull()
  })

  it('leaves an ordinary message alone', () => {
    expect(readDecision(say, 'Please approve the case.')).toBeNull()
    expect(readDecision(say, 'I approve that change (X). Please go ahead.\nand more')).toBeNull()
    expect(readDecision(say, 'I decline that change (X). Do not make it.\n{}')).toBeNull()
  })
})
