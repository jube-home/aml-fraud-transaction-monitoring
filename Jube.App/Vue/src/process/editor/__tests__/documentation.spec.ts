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
import { composePurpose, documentEverything, parsePurpose, stepSentence } from '../documentation'
import {
  readDocumentation,
  readName,
  writeCondition,
  writeDocumentation,
  writeStep,
} from '../moddleAccess'
import { load } from './support'

const t = (key: string, params?: Record<string, string | number>): string =>
  key + (params === undefined ? '' : JSON.stringify(params))

const tools: ProcessTool[] = [
  {
    name: 'CaseNoteInsert',
    group: 'Notes',
    title: 'Case note insert',
    description: 'Adds a note to a case. Notes are append-only.',
    kindId: 2,
    requiredPermissions: [],
    parameters: [],
    output: '',
  },
]

describe('documentation', () => {
  it('reads and composes the labelled lines of the purpose statement', () => {
    const parts = parsePurpose(
      'Purpose: Review an alert.\nStarts when: An alert is raised.\nProduces: A decision.\nOwner: Analysts',
    )

    expect(parts).toEqual({
      purpose: 'Review an alert.',
      startsWhen: 'An alert is raised.',
      produces: 'A decision.',
      owner: 'Analysts',
    })
    expect(composePurpose(parts)).toBe(
      'Purpose: Review an alert.\nStarts when: An alert is raised.\nProduces: A decision.\nOwner: Analysts',
    )
    expect(composePurpose({ purpose: 'Only this.', startsWhen: '', produces: '', owner: '' })).toBe(
      'Purpose: Only this.',
    )
    expect(parsePurpose('Just a sentence.').purpose).toBe('Just a sentence.')
    expect(parsePurpose('')).toEqual({ purpose: '', startsWhen: '', produces: '', owner: '' })
  })

  it('generates a plain sentence for a tool step, a known topic and an agent', async () => {
    const loaded = await load()
    const close = loaded.element('close')

    expect(stepSentence(close, tools, t)).toBe(
      'processDiagram.topics.caseClose.'.replace(/^p/, 'P'),
    )

    writeStep(loaded.services, close, 'jube.tool.CaseNoteInsert')

    expect(stepSentence(close, tools, t)).toBe('Adds a note to a case.')

    writeStep(loaded.services, close, 'jube.agent.Triage')

    expect(stepSentence(close, tools, t)).toBe('editor.docs.agentSentence{"name":"Triage"}')
  })

  it('fills every missing note, gateway arrow name and timer description and counts them', async () => {
    const loaded = await load()
    const elements = ['start', 'review', 'route', 'close', 'end', 'timer'].map((id) =>
      loaded.element(id),
    )
    const [first, second] = loaded.element('route').outgoing!

    first!.businessObject.set!('name', undefined)
    second!.businessObject.set!('name', undefined)
    writeCondition(loaded.services, first!, "${review_outcome == 'reject'}")

    const changed = documentEverything({
      services: loaded.services,
      elements,
      tools,
      locale: 'en',
      t,
    })

    expect(changed).toBe(4)
    expect(readDocumentation(loaded.element('close'))).not.toBe('')
    expect(readDocumentation(loaded.element('route'))).toContain('editor.docs.gatewayWays')
    expect(readDocumentation(loaded.element('timer'))).toBe('editor.docs.timerPlain')
    expect(readName(first!)).toBe('Review outcome is reject')
    expect(readName(second!)).toBe('')
  })

  it('never overwrites what a person wrote and reports zero the second time', async () => {
    const loaded = await load()
    const elements = ['route', 'close', 'timer', 'end'].map((id) => loaded.element(id))

    writeDocumentation(loaded.services, loaded.element('close'), 'My own words.')

    const first = documentEverything({
      services: loaded.services,
      elements,
      tools,
      locale: 'en',
      t,
    })
    const second = documentEverything({
      services: loaded.services,
      elements,
      tools,
      locale: 'en',
      t,
    })

    expect(first).toBeGreaterThan(0)
    expect(second).toBe(0)
    expect(readDocumentation(loaded.element('close'))).toBe('My own words.')
  })
})
