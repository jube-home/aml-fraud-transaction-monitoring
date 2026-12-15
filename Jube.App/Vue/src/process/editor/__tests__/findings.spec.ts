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
import { elementIdFromMessage, lintElements, mapFindings, orderFindings } from '../findings'
import { writeDocumentation, writeInputs, writeProperties, writeStep } from '../moddleAccess'
import { load } from './support'

describe('findings', () => {
  it('finds the element a guard finding is about from the id in its message', () => {
    expect(
      elementIdFromMessage(
        'UserTaskNeedsInstruction',
        "The user task 'review' (Review) does not say what the person must do.",
      ),
    ).toBe('review')
    expect(
      elementIdFromMessage(
        'ErrorBoundaryRequired',
        "The service task 'close' (jube.case.close) can raise",
      ),
    ).toBe('close')
    expect(
      elementIdFromMessage('ExpressionNotAllowed', "The attribute 'x' holds an expression"),
    ).toBeNull()
  })

  it('maps guard findings to elements that exist and keeps the warning flag', () => {
    const mapped = mapFindings(
      [
        {
          code: 'UserTaskNeedsInstruction',
          message: "The user task 'review' x",
          line: 3,
          column: 4,
          isWarning: true,
        },
        {
          code: 'ErrorBoundaryRequired',
          message: "The service task 'gone' x",
          line: null,
          column: null,
        },
        { code: 'Malformed', message: 'Not XML.', line: 1, column: 1 },
      ],
      (id) => id === 'review',
    )

    expect(mapped.map((finding) => [finding.elementId, finding.isWarning, finding.source])).toEqual(
      [
        ['review', true, 'guard'],
        [null, false, 'guard'],
        [null, false, 'guard'],
      ],
    )
  })

  it('puts errors before warnings', () => {
    const ordered = orderFindings([
      {
        id: 'a',
        source: 'local',
        code: 'a',
        isWarning: true,
        elementId: null,
        message: null,
        params: {},
      },
      {
        id: 'b',
        source: 'local',
        code: 'b',
        isWarning: false,
        elementId: null,
        message: null,
        params: {},
      },
    ])

    expect(ordered.map((finding) => finding.id)).toEqual(['b', 'a'])
  })

  it('lints the drawing before it is saved, naming the element', async () => {
    const loaded = await load()
    const everything = ['start', 'review', 'route', 'close', 'end', 'timer', 'reply'].map((id) =>
      loaded.element(id),
    )
    const codes = lintElements(everything).map((finding) => [finding.code, finding.elementId])

    expect(codes).toEqual(
      expect.arrayContaining([
        ['UserTaskNeedsInstruction', 'review'],
        ['UserTaskNeedsWho', 'review'],
        ['ErrorBoundaryRequired', 'close'],
        ['TimerNeedsDuration', 'timer'],
        ['MessageNeedsName', 'reply'],
        ['GatewayFlowNeedsCondition', 'route'],
      ]),
    )
  })

  it('stops complaining once the designer has fixed each thing', async () => {
    const loaded = await load()
    const review = loaded.element('review')
    const close = loaded.element('close')

    writeDocumentation(loaded.services, review, 'Decide.')
    writeProperties(loaded.services, review, { 'jube.due': 'PT1H' })
    loaded.services.modeling.updateProperties(review, { 'camunda:candidateGroups': 'Reviewer' })
    writeStep(loaded.services, close, 'jube.notify.email')
    writeDocumentation(loaded.services, close, 'Emails the team.')

    const codes = lintElements([review, close]).map((finding) => finding.code)

    expect(codes).toEqual([])
  })

  it('treats a service task with no topic as an error', async () => {
    const loaded = await load()
    const close = loaded.element('close')

    writeStep(loaded.services, close, null)

    expect(lintElements([close]).map((finding) => [finding.code, finding.isWarning])).toEqual([
      ['ServiceTaskNotAllowed', false],
      ['StepNeedsDocumentation', true],
    ])
  })

  it('checks the history time to live of the whole process', async () => {
    const loaded = await load()
    const process = { id: 'review-alert', businessObject: loaded.process }

    writeDocumentation(loaded.services, process, 'Purpose: Review an alert.')

    expect(lintElements([process])).toEqual([])

    loaded.process.set!('camunda:historyTimeToLive', '0')

    expect(lintElements([process]).map((finding) => finding.code)).toEqual([
      'HistoryTimeToLiveRequired',
    ])
  })

  it('warns about every undocumented element the guard would warn about', async () => {
    const loaded = await load()
    const everything = ['start', 'review', 'route', 'close', 'end', 'timer', 'reply'].map((id) =>
      loaded.element(id),
    )
    const process = { id: 'review-alert', businessObject: loaded.process }
    const flows = loaded.element('route').outgoing!

    const found = lintElements([process, ...everything, ...flows]).filter(
      (finding) => finding.isWarning,
    )
    const codes = found.map((finding) => finding.code)

    expect(codes).toEqual(
      expect.arrayContaining([
        'ProcessNeedsPurpose',
        'StepNeedsDocumentation',
        'GatewayNeedsDocumentation',
        'TimerNeedsDocumentation',
        'GatewayFlowNeedsName',
      ]),
    )
    expect(codes).not.toContain('EndEventNeedsOutcome')
    expect(found.find((finding) => finding.code === 'GatewayFlowNeedsName')?.elementId).toBe('f3')
  })

  it('wants an end event named or documented', async () => {
    const loaded = await load()
    const end = loaded.element('end')

    expect(lintElements([end]).map((finding) => finding.code)).toEqual([])

    end.businessObject.set!('name', undefined)

    expect(lintElements([end]).map((finding) => finding.code)).toEqual(['EndEventNeedsOutcome'])
  })

  it('names the prompt tokens of a language model step that are not inputs', async () => {
    const loaded = await load()
    const close = loaded.element('close')

    writeStep(loaded.services, close, 'jube.tool.LlmPrompt')
    writeDocumentation(loaded.services, close, 'Asks.')
    writeInputs(loaded.services, close, [
      { name: 'prompt', value: 'Case [@caseKeyValue@] is [@status@]' },
      { name: 'caseKeyValue', value: '', variable: 'caseKeyValue' },
    ])

    const found = lintElements([close]).find((finding) => finding.code === 'PromptTokenUnknown')

    expect(found?.isWarning).toBe(false)
    expect(found?.params.tokens).toBe('[@status@]')

    writeInputs(loaded.services, close, [
      { name: 'prompt', value: 'Case [@caseKeyValue@]' },
      { name: 'caseKeyValue', value: '', variable: 'caseKeyValue' },
    ])

    expect(lintElements([close]).map((finding) => finding.code)).not.toContain('PromptTokenUnknown')
  })
})
