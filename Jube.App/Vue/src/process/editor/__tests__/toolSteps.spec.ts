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
import type { ProcessTool } from '../../toolApi'
import {
  bindingOf,
  bindingsFrom,
  firstSentence,
  groupTools,
  inputsFor,
  outcomeVariable,
  inputOf,
  resultVariable,
  toolNameOf,
  toolSentence,
  toolTopic,
} from '../toolSteps'

function tool(
  name: string,
  group: string,
  title: string,
  description: string,
  parameters: ProcessTool['parameters'] = [],
): ProcessTool {
  return {
    name,
    group,
    title,
    description,
    kindId: 1,
    requiredPermissions: [],
    parameters,
    output: '',
  }
}

const tools = [
  tool('CaseNoteInsert', 'Notes', 'Add a note', 'Adds a note to a case. Append only.'),
  tool('CaseUpdate', 'Cases', 'Update a case', 'Moves, closes or reopens a case.'),
  tool('NotifyEmail', 'Notifications', 'Send an email', 'Sends an email.'),
  tool('CaseChecklistCheck', 'Cases', 'Check an item', 'Ticks a checklist item.'),
]

describe('toolSteps', () => {
  it('maps a tool name to its topic and back', () => {
    expect(toolTopic('CaseNoteInsert')).toBe('jube.tool.CaseNoteInsert')
    expect(toolNameOf('jube.tool.CaseNoteInsert')).toBe('CaseNoteInsert')
    expect(toolNameOf('jube.tool.')).toBeNull()
    expect(toolNameOf('jube.case.close')).toBeNull()
    expect(toolNameOf(undefined)).toBeNull()
  })

  it('groups tools in the order the server sent them and searches title, name, description and group', () => {
    expect(groupTools(tools, '').map((group) => [group.name, group.tools.length])).toEqual([
      ['Notes', 1],
      ['Cases', 2],
      ['Notifications', 1],
    ])
    expect(groupTools(tools, 'note').map((group) => group.name)).toEqual(['Notes'])
    expect(
      groupTools(tools, 'CLOSES reopens').map((group) => group.tools.map((entry) => entry.name)),
    ).toEqual([['CaseUpdate']])
    expect(
      groupTools(tools, 'notifications').flatMap((group) => group.tools.map((entry) => entry.name)),
    ).toEqual(['NotifyEmail'])
    expect(groupTools(tools, 'nothing like this')).toEqual([])
  })

  it('reads and writes the four parameter sources as plain text or expressions', () => {
    const input = (variable: string) => ({ name: 'p', value: '', variable })

    expect(bindingOf({ name: 'p', value: 'hello' })).toEqual({ source: 'value', value: 'hello' })
    expect(bindingOf(input('caseId'))).toEqual({ source: 'case', value: '' })
    expect(bindingOf(input('review_outcome'))).toEqual({ source: 'choice', value: 'review' })
    expect(bindingOf(input('amount'))).toEqual({ source: 'variable', value: 'amount' })
    expect(bindingOf(undefined)).toEqual({ source: 'value', value: '' })

    expect(inputOf('p', { source: 'value', value: 'x' })).toEqual({ name: 'p', value: 'x' })
    expect(inputOf('p', { source: 'case', value: '' })).toEqual(input('caseId'))
    expect(inputOf('p', { source: 'choice', value: 'ask-it' })).toEqual(input('ask_it_outcome'))
    expect(inputOf('p', { source: 'variable', value: ' amount ' })).toEqual(input('amount'))
    expect(inputOf('p', { source: 'variable', value: '' })).toEqual({ name: 'p', value: '' })
  })

  it('names the variables a step reads and writes as the worker does', () => {
    expect(outcomeVariable('ask-it')).toBe('ask_it_outcome')
    expect(resultVariable('step 1')).toBe('step_1_result')
  })

  it('turns bindings into inputs, leaving out empty optional values but keeping empty required ones', () => {
    const parameters = [
      { name: 'caseId', description: '', jsonType: 'integer', required: true, values: [] },
      { name: 'text', description: '', jsonType: 'string', required: false, values: [] },
    ]
    const chosen = tool('X', 'Cases', 'X', 'Does x.', parameters)

    expect(
      inputsFor(chosen, {
        caseId: { source: 'case', value: '' },
        text: { source: 'value', value: '' },
      }),
    ).toEqual([{ name: 'caseId', value: '', variable: 'caseId' }])
    expect(inputsFor(chosen, { caseId: { source: 'value', value: '' } })).toEqual([
      { name: 'caseId', value: '' },
    ])
    expect(
      bindingsFrom(chosen, [{ name: 'caseId', value: '', variable: 'caseId' }]).caseId,
    ).toEqual({
      source: 'case',
      value: '',
    })
  })

  it('writes a plain sentence from the catalogue entry', () => {
    expect(firstSentence('Adds a note to a case. Append only.')).toBe('Adds a note to a case.')
    expect(firstSentence('No full stop')).toBe('No full stop')
    expect(toolSentence(tools[0]!, [{ name: 'model', value: '{}' }], 'note')).toBe(
      'Adds a note to a case. It is given model. The result is saved as note.',
    )
    expect(toolSentence(tools[0]!, [], '')).toBe('Adds a note to a case.')
  })
})
