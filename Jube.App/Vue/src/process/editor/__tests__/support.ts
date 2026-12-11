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

import { BpmnModdle } from 'bpmn-moddle'
import camunda from 'camunda-bpmn-moddle/resources/camunda.json'
import jube from '../jubeModdle.json'
import type { Bo, ElementLike, Services } from '../moddleAccess'

export const sampleXml = `<?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" id="Definitions_1" targetNamespace="http://bpmn.io/schema/bpmn">
  <bpmn:process id="review-alert" name="Review alert" isExecutable="true" camunda:historyTimeToLive="30">
    <bpmn:startEvent id="start"><bpmn:outgoing>f1</bpmn:outgoing></bpmn:startEvent>
    <bpmn:userTask id="review" name="Review"><bpmn:incoming>f1</bpmn:incoming><bpmn:outgoing>f2</bpmn:outgoing></bpmn:userTask>
    <bpmn:exclusiveGateway id="route" name="Approved?"><bpmn:incoming>f2</bpmn:incoming><bpmn:outgoing>f3</bpmn:outgoing><bpmn:outgoing>f4</bpmn:outgoing></bpmn:exclusiveGateway>
    <bpmn:serviceTask id="close" name="Close" camunda:type="external" camunda:topic="jube.case.close"><bpmn:incoming>f3</bpmn:incoming></bpmn:serviceTask>
    <bpmn:endEvent id="end" name="Refused"><bpmn:incoming>f4</bpmn:incoming></bpmn:endEvent>
    <bpmn:intermediateCatchEvent id="timer"><bpmn:timerEventDefinition id="td" /></bpmn:intermediateCatchEvent>
    <bpmn:intermediateCatchEvent id="reply"><bpmn:messageEventDefinition id="md" /></bpmn:intermediateCatchEvent>
    <bpmn:callActivity id="call" name="Call" />
    <bpmn:sequenceFlow id="f1" sourceRef="start" targetRef="review" />
    <bpmn:sequenceFlow id="f2" sourceRef="review" targetRef="route" />
    <bpmn:sequenceFlow id="f3" sourceRef="route" targetRef="close" />
    <bpmn:sequenceFlow id="f4" sourceRef="route" targetRef="end" />
  </bpmn:process>
</bpmn:definitions>`

export interface Loaded {
  moddle: BpmnModdle
  definitions: Bo
  process: Bo
  element: (id: string) => ElementLike
  services: Services
  xml: () => Promise<string>
}

function flowsOf(process: Bo): Bo[] {
  return (process.flowElements as Bo[]).filter(
    (candidate) => candidate.$type === 'bpmn:SequenceFlow',
  )
}

export async function load(xml = sampleXml): Promise<Loaded> {
  const moddle = new BpmnModdle({ camunda, jube })
  const { rootElement } = await moddle.fromXML(xml)
  const definitions = rootElement as unknown as Bo
  const process = (definitions.rootElements as Bo[]).find((root) => root.$type === 'bpmn:Process')!

  let sequence = 0

  const element = (id: string): ElementLike => {
    const bo = (process.flowElements as Bo[]).find((candidate) => candidate.id === id)!
    const outgoing = flowsOf(process)
      .filter((flow) => (flow.sourceRef as Bo).id === id)
      .map((flow) => ({ id: flow.id!, type: 'bpmn:SequenceFlow', businessObject: flow }))

    return { id, businessObject: bo, outgoing, attachers: [] }
  }

  const services: Services = {
    modeling: {
      updateProperties: (target, properties) => {
        for (const [name, value] of Object.entries(properties))
          target.businessObject.set!(name, value)
      },
      updateModdleProperties: (_target, moddleElement, properties) => {
        for (const [name, value] of Object.entries(properties))
          (moddleElement.set as (n: string, v: unknown) => void)(name, value)
      },
    },
    bpmnFactory: {
      create: (type, attributes = {}) => {
        const created = moddle.create(type, attributes) as unknown as Bo

        if (type === 'bpmn:Message') created.id = `Message_${++sequence}`

        return created
      },
    },
  }

  return {
    moddle,
    definitions,
    process,
    element,
    services,
    xml: async () => (await moddle.toXML(definitions, { format: true })).xml,
  }
}
