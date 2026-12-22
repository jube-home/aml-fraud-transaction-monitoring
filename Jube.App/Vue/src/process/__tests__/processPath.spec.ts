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
import { buildPath } from '../processPath'
import type { ProcessActivity, ProcessInstanceDetail } from '../instanceApi'

const xml = `<?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" id="d" targetNamespace="x">
<bpmn:message id="msg" name="information-received"/>
<bpmn:process id="p" isExecutable="true">
<bpmn:startEvent id="start" name="Requested"/>
<bpmn:userTask id="ask" name="Ask" camunda:candidateGroups="Administrator"><bpmn:documentation>Ask the customer.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.due" value="P2D"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:boundaryEvent id="late" attachedToRef="ask"><bpmn:timerEventDefinition><bpmn:timeDuration>P3D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:boundaryEvent>
<bpmn:serviceTask id="tell" name="Tell them" camunda:type="external" camunda:topic="jube.notify.email"/>
<bpmn:intermediateCatchEvent id="wait" name="Reply received"><bpmn:messageEventDefinition messageRef="msg"/></bpmn:intermediateCatchEvent>
<bpmn:userTask id="check" name="Check the reply"/>
<bpmn:userTask id="more" name="Chase them"/>
<bpmn:endEvent id="done" name="Reviewed"><bpmn:documentation>The reply was checked.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="a" sourceRef="start" targetRef="ask"/>
<bpmn:sequenceFlow id="b" sourceRef="ask" targetRef="tell"/>
<bpmn:sequenceFlow id="c" sourceRef="tell" targetRef="wait"/>
<bpmn:sequenceFlow id="d" sourceRef="wait" targetRef="check"/>
<bpmn:sequenceFlow id="e" sourceRef="check" targetRef="done"/>
<bpmn:sequenceFlow id="f" sourceRef="late" targetRef="more"/>
</bpmn:process>
</bpmn:definitions>`

function activity(
  id: string,
  type: string,
  start: string,
  end: string | null,
  cancelled = false,
): ProcessActivity {
  return { activityId: id, name: id, type, cancelled, startTime: start, endTime: end }
}

function detail(activities: ProcessActivity[]): ProcessInstanceDetail {
  return {
    instance: {
      instanceId: 1,
      definitionKey: 'p',
      businessKey: '1',
      startedUser: 'a',
      hookId: null,
      createdDate: '',
      state: 'ACTIVE',
      endTime: null,
    },
    diagramXml: xml,
    versionNumber: 1,
    activities,
    incidents: [],
    steps: [],
    variables: [],
    engineReachable: true,
  }
}

describe('buildPath', () => {
  it('lists done steps, the current step and at most three steps to come, leaving out starts and boundary events', () => {
    const path = buildPath(
      xml,
      detail([
        activity('start', 'startEvent', '2026-11-17T09:00:00Z', '2026-11-17T09:00:00Z'),
        activity('ask', 'userTask', '2026-11-17T09:00:01Z', null),
        activity('late', 'boundaryTimer', '2026-11-17T09:00:01Z', null),
      ]),
      'en',
    )

    expect(path.map((step) => `${step.state}:${step.id}`)).toEqual([
      'current:ask',
      'next:tell',
      'next:wait',
      'next:check',
    ])
  })

  it('carries the documentation the author wrote and leaves it null when there is none', () => {
    const path = buildPath(
      xml,
      detail([activity('ask', 'userTask', '2026-11-17T09:00:01Z', null)]),
      'en',
    )

    expect(path.find((step) => step.id === 'ask')?.documentation).toBe('Ask the customer.')
    expect(path.find((step) => step.id === 'tell')?.documentation).toBeNull()
    expect(path.find((step) => step.id === 'tell')?.kind).toBe('automatic')
    expect(path.find((step) => step.id === 'wait')?.kind).toBe('wait')
  })

  it('works out who and when from the step itself', () => {
    const path = buildPath(
      xml,
      detail([activity('ask', 'userTask', '2026-11-17T09:00:01Z', null)]),
      'en',
    )
    const ask = path.find((step) => step.id === 'ask')

    expect(ask?.explanation.who?.params).toEqual({ name: 'Administrator' })
    expect(ask?.explanation.due?.key).toBe('processDiagram.due')
  })

  it('orders done steps by when they started and does not repeat a step that is current', () => {
    const path = buildPath(
      xml,
      detail([
        activity('tell', 'serviceTask', '2026-11-17T09:10:00Z', '2026-11-17T09:11:00Z'),
        activity('ask', 'userTask', '2026-11-17T09:00:01Z', '2026-11-17T09:10:00Z'),
        activity('wait', 'intermediateMessageCatch', '2026-11-17T09:11:00Z', null),
      ]),
      'en',
    )

    expect(path.map((step) => `${step.state}:${step.id}`)).toEqual([
      'done:ask',
      'done:tell',
      'current:wait',
      'next:check',
      'next:done',
    ])
  })

  it('shows how a finished process ended and leaves out cancelled activities', () => {
    const path = buildPath(
      xml,
      detail([
        activity('ask', 'userTask', '2026-11-17T09:00:01Z', '2026-11-17T09:10:00Z'),
        activity('check', 'userTask', '2026-11-17T09:20:00Z', '2026-11-17T09:30:00Z', true),
        activity('done', 'noneEndEvent', '2026-11-17T09:40:00Z', '2026-11-17T09:40:00Z'),
      ]),
      'en',
    )

    expect(path.map((step) => `${step.state}:${step.id}`)).toEqual(['done:ask', 'done:done'])
    expect(path[1]?.kind).toBe('end')
    expect(path[1]?.documentation).toBe('The reply was checked.')
  })

  it('names the message a wait step is for', () => {
    const path = buildPath(
      xml,
      detail([activity('wait', 'intermediateMessageCatch', '2026-11-17T09:00:01Z', null)]),
      'en',
    )

    expect(path[0]?.explanation.kind.params).toEqual({ name: 'information-received' })
  })

  it('returns nothing for a missing or unreadable diagram', () => {
    expect(buildPath(null, detail([]), 'en')).toEqual([])
    expect(buildPath('<not xml', detail([activity('ask', 'userTask', 'a', null)]), 'en')).toEqual(
      [],
    )
  })
})
