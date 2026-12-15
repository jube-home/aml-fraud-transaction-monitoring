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
  explain,
  formatIsoDuration,
  inputFromElement,
  isExplainable,
  topicMessage,
  type ElementInput,
} from '../diagramExplain'

function input(patch: Partial<ElementInput>): ElementInput {
  return {
    type: 'bpmn:UserTask',
    name: 'Review',
    documentation: null,
    properties: {},
    topic: null,
    candidateGroups: null,
    assignee: null,
    eventKind: null,
    timer: null,
    messageName: null,
    calledElement: null,
    outgoing: [],
    ...patch,
  }
}

describe('explain', () => {
  it('describes a user task with its instruction, role, due time and next steps', () => {
    const result = explain(
      input({
        documentation: '  Check the evidence and decide.  ',
        candidateGroups: 'Reviewer, Manager',
        properties: { 'jube.due': 'PT4H' },
        outgoing: [{ flow: 'Approved', target: 'Apply' }],
      }),
      'en',
    )

    expect(result.kind.key).toBe('processDiagram.kinds.userTask')
    expect(result.instruction).toBe('Check the evidence and decide.')
    expect(result.who).toEqual({
      key: 'processDiagram.who.groups',
      params: { names: 'Reviewer, Manager' },
    })
    expect(result.due?.params?.duration).toContain('4')
    expect(result.next).toEqual([{ flow: 'Approved', target: 'Apply' }])
  })

  it('says working hours when the step is due in working hours', () => {
    const result = explain(input({ properties: { 'jube.dueBusiness': 'PT8H' } }), 'en')

    expect(result.due?.key).toBe('processDiagram.dueWorking')
    expect(result.due?.params?.duration).toContain('8')
  })

  it('prefers an assignee and a single role sentence', () => {
    expect(explain(input({ assignee: 'ann' }), 'en').who).toEqual({
      key: 'processDiagram.who.assignee',
      params: { name: 'ann' },
    })
    expect(explain(input({ candidateGroups: 'Reviewer' }), 'en').who?.key).toBe(
      'processDiagram.who.group',
    )
    expect(
      explain(input({ type: 'bpmn:ServiceTask', candidateGroups: 'Reviewer' }), 'en').who,
    ).toBeNull()
  })

  it('maps a service task topic to a sentence key and falls back for an unknown topic', () => {
    expect(
      explain(input({ type: 'bpmn:ServiceTask', topic: 'jube.approval.approve' }), 'en').kind,
    ).toEqual({
      key: 'processDiagram.kinds.automatic',
      params: { action: { key: 'processDiagram.topics.approvalApprove' } },
    })
    expect(
      explain(input({ type: 'bpmn:ServiceTask', topic: 'jube.mystery.thing' }), 'en').kind.params,
    ).toEqual({
      action: { key: 'processDiagram.topics.unknown', params: { topic: 'jube.mystery.thing' } },
    })
    expect(explain(input({ type: 'bpmn:ServiceTask' }), 'en').kind.key).toBe(
      'processDiagram.kinds.automaticPlain',
    )
    expect(topicMessage('jube.agent.reviewer')).toEqual({
      key: 'processDiagram.topics.agent',
      params: { name: 'reviewer' },
    })
    expect(topicMessage('jube.case.add-note').key).toBe('processDiagram.topics.caseAddNote')
    expect(topicMessage('jube.notify.email').key).toBe('processDiagram.topics.notifyEmail')
    expect(topicMessage('jube.decision.apply').key).toBe('processDiagram.topics.decisionApply')
  })

  it('explains timers and message waits', () => {
    const timer = explain(
      input({ type: 'bpmn:IntermediateCatchEvent', eventKind: 'timer', timer: 'P3D' }),
      'en',
    )

    expect(timer.kind.key).toBe('processDiagram.kinds.catchTimer')
    expect(timer.kind.params).toEqual({ duration: '3 days', iso: 'P3D' })

    expect(
      explain(
        input({ type: 'bpmn:IntermediateCatchEvent', eventKind: 'timer', timer: '${wait}' }),
        'en',
      ).kind.key,
    ).toBe('processDiagram.kinds.catchTimerOther')
    expect(
      explain(input({ type: 'bpmn:IntermediateCatchEvent', eventKind: 'timer' }), 'en').kind.key,
    ).toBe('processDiagram.kinds.catchTimerPlain')

    expect(
      explain(
        input({
          type: 'bpmn:IntermediateCatchEvent',
          eventKind: 'message',
          messageName: 'information-received',
        }),
        'en',
      ).kind,
    ).toEqual({
      key: 'processDiagram.kinds.catchMessage',
      params: { name: 'information-received' },
    })
    expect(explain(input({ type: 'bpmn:ReceiveTask', messageName: 'reply' }), 'en').kind.key).toBe(
      'processDiagram.kinds.catchMessage',
    )
  })

  it('explains events, gateways and containers', () => {
    const key = (patch: Partial<ElementInput>) => explain(input(patch), 'en').kind.key

    expect(key({ type: 'bpmn:StartEvent' })).toBe('processDiagram.kinds.start')
    expect(key({ type: 'bpmn:StartEvent', eventKind: 'message', messageName: 'go' })).toBe(
      'processDiagram.kinds.startMessage',
    )
    expect(key({ type: 'bpmn:StartEvent', eventKind: 'timer', timer: 'R3/PT10M' })).toBe(
      'processDiagram.kinds.startTimerOther',
    )
    expect(explain(input({ type: 'bpmn:EndEvent', name: 'Approved' }), 'en').kind).toEqual({
      key: 'processDiagram.kinds.endNamed',
      params: { name: 'Approved' },
    })
    expect(key({ type: 'bpmn:EndEvent', name: null })).toBe('processDiagram.kinds.end')
    expect(key({ type: 'bpmn:ExclusiveGateway' })).toBe('processDiagram.kinds.exclusiveGateway')
    expect(key({ type: 'bpmn:EventBasedGateway' })).toBe('processDiagram.kinds.eventBasedGateway')
    expect(key({ type: 'bpmn:ParallelGateway' })).toBe('processDiagram.kinds.parallelGateway')
    expect(key({ type: 'bpmn:BoundaryEvent', eventKind: 'timer', timer: 'PT1H' })).toBe(
      'processDiagram.kinds.boundaryTimer',
    )
    expect(key({ type: 'bpmn:BoundaryEvent', eventKind: 'error' })).toBe(
      'processDiagram.kinds.boundaryError',
    )
    expect(key({ type: 'bpmn:CallActivity', calledElement: 'child' })).toBe(
      'processDiagram.kinds.callActivity',
    )
    expect(key({ type: 'bpmn:SubProcess' })).toBe('processDiagram.kinds.subProcess')
    expect(key({ type: 'bpmn:BusinessRuleTask' })).toBe('processDiagram.kinds.businessRule')
    expect(key({ type: 'bpmn:Weird' })).toBe('processDiagram.kinds.other')
  })
})

describe('formatIsoDuration', () => {
  it('reads hours, days and combinations and refuses anything else', () => {
    expect(formatIsoDuration('PT4H', 'en')).toBe('4 hours')
    expect(formatIsoDuration('P2D', 'en')).toBe('2 days')
    expect(formatIsoDuration('P1DT12H', 'en')).toBe('1 day 12 hours')
    expect(formatIsoDuration('P', 'en')).toBeNull()
    expect(formatIsoDuration('soon', 'en')).toBeNull()
    expect(formatIsoDuration(undefined, 'en')).toBeNull()
  })
})

describe('isExplainable', () => {
  it('accepts steps and refuses flows and containers', () => {
    expect(isExplainable('bpmn:UserTask')).toBe(true)
    expect(isExplainable('bpmn:ExclusiveGateway')).toBe(true)
    expect(isExplainable('bpmn:SequenceFlow')).toBe(false)
    expect(isExplainable('bpmn:Process')).toBe(false)
    expect(isExplainable('bpmn:TextAnnotation')).toBe(false)
  })
})

describe('inputFromElement', () => {
  it('reads documentation, properties, topic, groups, timers, messages and outgoing flows', () => {
    const element = {
      businessObject: {
        $type: 'bpmn:UserTask',
        name: 'Review',
        documentation: [{ text: 'Do it' }],
        $attrs: { 'camunda:candidateGroups': 'Reviewer', 'camunda:topic': 'jube.case.add-note' },
        extensionElements: {
          values: [
            {
              $type: 'camunda:properties',
              $children: [
                { $type: 'camunda:property', $attrs: { name: 'jube.due', value: 'P2D' } },
              ],
            },
          ],
        },
        eventDefinitions: [
          {
            $type: 'bpmn:TimerEventDefinition',
            timeDuration: { body: 'P3D' },
            messageRef: { name: 'm' },
          },
        ],
      },
      outgoing: [
        { businessObject: { name: 'Yes', targetRef: { name: 'Apply', id: 'a1' } } },
        { businessObject: { targetRef: { id: 'a2' } } },
      ],
    }

    const result = inputFromElement(element)

    expect(result.documentation).toBe('Do it')
    expect(result.candidateGroups).toBe('Reviewer')
    expect(result.topic).toBe('jube.case.add-note')
    expect(result.properties).toEqual({ 'jube.due': 'P2D' })
    expect(result.eventKind).toBe('timer')
    expect(result.timer).toBe('P3D')
    expect(result.outgoing).toEqual([
      { flow: 'Yes', target: 'Apply' },
      { flow: null, target: 'a2' },
    ])
  })

  it('copes with a bare element', () => {
    expect(inputFromElement({}).type).toBe('')
  })
})
