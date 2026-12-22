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
import { BpmnModdle } from 'bpmn-moddle'
import camunda from 'camunda-bpmn-moddle/resources/camunda.json'
import {
  blankDiagram,
  guardKeyPattern,
  keyFromName,
  keyPattern,
  namePattern,
} from '../blankDiagram'

describe('blank diagram', () => {
  it('is a start, a user task and an end that the modeller can import, with history declared', async () => {
    const moddle = new BpmnModdle({ camunda })
    const { rootElement } = await moddle.fromXML(blankDiagram('review-alert', 'Review alert'))
    const process = (rootElement.rootElements as Record<string, unknown>[])[0]!
    const types = (process.flowElements as { $type: string }[]).map((element) => element.$type)

    expect(process.id).toBe('review-alert')
    expect((process as { get: (name: string) => unknown }).get('camunda:historyTimeToLive')).toBe(
      '30',
    )
    expect(types).toEqual([
      'bpmn:StartEvent',
      'bpmn:UserTask',
      'bpmn:EndEvent',
      'bpmn:SequenceFlow',
      'bpmn:SequenceFlow',
    ])
  })

  it('escapes the name', () => {
    expect(blankDiagram('k', 'A "b" & <c>')).toContain('name="A &quot;b&quot; &amp; &lt;c&gt;"')
  })

  it('derives a key a designer can accept from a name', () => {
    expect(keyFromName('Review a Change!')).toBe('review-a-change')
    expect(keyFromName('9 lives')).toBe('lives')
    expect(keyFromName('')).toBe('')
  })

  it('keeps the editor key rule inside the guard key rule', () => {
    for (const key of ['a', 'review-alert', 'x1-y2']) {
      expect(keyPattern.test(key)).toBe(true)
      expect(guardKeyPattern.test(key)).toBe(true)
    }

    expect(keyPattern.test('Review')).toBe(false)
    expect(keyPattern.test('a_b')).toBe(false)
    expect(guardKeyPattern.test('Review_1')).toBe(true)
    expect(namePattern.test('Review a change')).toBe(true)
    expect(namePattern.test(' leading')).toBe(false)
  })
})
