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
  attachBoundary,
  hasErrorBoundary,
  outgoingFlows,
  readCalled,
  readCondition,
  readDefaultFlowId,
  readDocumentation,
  readInputs,
  readOutputs,
  readProcessDocumentation,
  readMessageName,
  readName,
  readProcessProperties,
  readProperties,
  readStep,
  readTimer,
  writeAttrs,
  writeCalled,
  writeCondition,
  writeDefaultFlow,
  writeDocumentation,
  writeInputs,
  writeOutputs,
  writeProcessDocumentation,
  writeMessageName,
  writeName,
  writeProcessProperties,
  writeProcessProps,
  writeProperties,
  writeStep,
  writeTimer,
} from '../moddleAccess'
import { load } from './support'

describe('moddle access', () => {
  it('reads what a designer drew in another editor', async () => {
    const loaded = await load()

    expect(readStep(loaded.element('close'))).toBe('jube.case.close')
    expect(readName(loaded.element('review'))).toBe('Review')
    expect(outgoingFlows(loaded.element('route')).map((flow) => flow.id)).toEqual(['f3', 'f4'])
  })

  it('writes the name and the instruction as documentation', async () => {
    const loaded = await load()
    const review = loaded.element('review')

    writeName(loaded.services, review, '  Review the alert ')
    writeDocumentation(loaded.services, review, ' Read the alert and decide. ')

    expect(readName(review)).toBe('Review the alert')
    expect(readDocumentation(review)).toBe('Read the alert and decide.')
    expect(await loaded.xml()).toContain(
      '<bpmn:documentation>Read the alert and decide.</bpmn:documentation>',
    )

    writeDocumentation(loaded.services, review, '  ')

    expect(readDocumentation(review)).toBe('')
  })

  it('writes the candidate group and form key as camunda attributes', async () => {
    const loaded = await load()
    const review = loaded.element('review')

    writeAttrs(loaded.services, review, {
      candidateGroups: 'Reviewer',
      formKey: 'jube-case-form:5b7c1d0e-0000-4000-8000-000000000001',
    })

    const xml = await loaded.xml()

    expect(xml).toContain('camunda:candidateGroups="Reviewer"')
    expect(xml).toContain('camunda:formKey="jube-case-form:5b7c1d0e-0000-4000-8000-000000000001"')

    writeAttrs(loaded.services, review, { candidateGroups: null })

    expect(await loaded.xml()).not.toContain('candidateGroups')
  })

  it('writes the jube properties under camunda properties and removes them again', async () => {
    const loaded = await load()
    const review = loaded.element('review')

    writeProperties(loaded.services, review, {
      'jube.due': 'PT4H',
      'jube.differentPerson': 'true',
      'jube.outcomes': 'approve:Approve|reject:Reject',
      'jube.outcomeNeedsReason': 'reject',
    })

    expect(readProperties(review)).toEqual({
      'jube.due': 'PT4H',
      'jube.differentPerson': 'true',
      'jube.outcomes': 'approve:Approve|reject:Reject',
      'jube.outcomeNeedsReason': 'reject',
    })

    const xml = await loaded.xml()

    expect(xml).toContain('<camunda:property name="jube.due" value="PT4H"')
    expect(xml).toContain('<camunda:properties>')

    writeProperties(loaded.services, review, { 'jube.due': 'P1D', 'jube.differentPerson': null })

    expect(readProperties(review)['jube.due']).toBe('P1D')
    expect(readProperties(review)['jube.differentPerson']).toBeUndefined()

    writeProperties(loaded.services, review, {
      'jube.due': null,
      'jube.outcomes': null,
      'jube.outcomeNeedsReason': null,
    })

    expect(await loaded.xml()).not.toContain('extensionElements')
  })

  it('does nothing when asked to clear properties that were never there', async () => {
    const loaded = await load()
    const calls: unknown[] = []
    const services = {
      ...loaded.services,
      modeling: {
        updateProperties: (...args: unknown[]) => calls.push(args),
        updateModdleProperties: (...args: unknown[]) => calls.push(args),
      },
    }

    writeProperties(services, loaded.element('review'), { 'jube.due': null })
    writeInputs(services, loaded.element('close'), [])

    expect(calls).toEqual([])
  })

  it('chooses a Jube step as an external task with a topic', async () => {
    const loaded = await load()
    const task = loaded.element('close')

    writeStep(loaded.services, task, 'jube.case.set-status')

    const xml = await loaded.xml()

    expect(xml).toContain('camunda:type="external"')
    expect(xml).toContain('camunda:topic="jube.case.set-status"')
  })

  it('writes step inputs as camunda input parameters, including the agent prompt', async () => {
    const loaded = await load()
    const task = loaded.element('close')

    writeStep(loaded.services, task, 'jube.agent.Triage')
    writeInputs(loaded.services, task, [
      { name: 'prompt', value: 'Review the alert & say VERDICT: OK.' },
    ])

    expect(readInputs(task)).toEqual([
      { name: 'prompt', value: 'Review the alert & say VERDICT: OK.' },
    ])
    expect(await loaded.xml()).toContain(
      '<camunda:inputParameter name="prompt">Review the alert &amp; say VERDICT: OK.</camunda:inputParameter>',
    )

    writeInputs(loaded.services, task, [])

    expect(await loaded.xml()).not.toContain('inputOutput')
  })

  it('writes a wait as a duration on the timer definition', async () => {
    const loaded = await load()
    const timer = loaded.element('timer')

    writeTimer(loaded.services, timer, 'PT30M')

    expect(readTimer(timer)).toBe('PT30M')
    expect(await loaded.xml()).toContain(
      '<bpmn:timeDuration xsi:type="bpmn:tFormalExpression">PT30M</bpmn:timeDuration>',
    )

    writeTimer(loaded.services, timer, null)

    expect(readTimer(timer)).toBe('')
  })

  it('shares one message per name and adds it to the definitions', async () => {
    const loaded = await load()
    const reply = loaded.element('reply')

    writeMessageName(loaded.services, reply, 'Customer replied')

    expect(readMessageName(reply)).toBe('Customer replied')
    expect((loaded.definitions.rootElements as unknown[]).length).toBe(2)

    writeMessageName(loaded.services, reply, 'Customer replied')

    expect((loaded.definitions.rootElements as unknown[]).length).toBe(2)

    writeMessageName(loaded.services, reply, '')

    expect(readMessageName(reply)).toBe('')
  })

  it('names the process a call activity runs', async () => {
    const loaded = await load()
    const task = loaded.element('call')

    writeCalled(loaded.services, task, 'child-process')

    expect(readCalled(task)).toBe('child-process')

    writeCalled(loaded.services, task, '')

    expect(readCalled(task)).toBe('')
  })

  it('writes a condition on a flow and a default that carries none', async () => {
    const loaded = await load()
    const gateway = loaded.element('route')
    const [first, second] = outgoingFlows(gateway) as [
      ReturnType<typeof loaded.element>,
      ReturnType<typeof loaded.element>,
    ]

    writeCondition(
      loaded.services,
      first,
      "not empty review_outcome and review_outcome eq 'approve'",
    )
    writeCondition(loaded.services, second, 'true')

    expect(readCondition(first)).toBe("not empty review_outcome and review_outcome eq 'approve'")

    writeDefaultFlow(loaded.services, gateway, second)

    expect(readDefaultFlowId(gateway)).toBe('f4')
    expect(readCondition(second)).toBe('')
    expect(await loaded.xml()).toContain('default="f4"')

    writeDefaultFlow(loaded.services, gateway, null)

    expect(readDefaultFlowId(gateway)).toBe('')
  })

  it('writes the process id, name and history through the process whatever the root is', async () => {
    const loaded = await load()
    const root = { id: 'review-alert', businessObject: loaded.process }

    writeProcessProps(loaded.services, root, { name: 'Renamed', 'camunda:historyTimeToLive': '90' })

    const xml = await loaded.xml()

    expect(xml).toContain('name="Renamed"')
    expect(xml).toContain('camunda:historyTimeToLive="90"')
  })

  it('attaches an error boundary through the modelling API and notices one that is there', async () => {
    const loaded = await load()
    const task = loaded.element('close')
    const created: unknown[] = []
    const services = {
      ...loaded.services,
      elementFactory: {
        createShape: (attributes: Record<string, unknown>) => ({ ...attributes, made: true }),
      },
      modeling: {
        ...loaded.services.modeling,
        createShape: (...args: unknown[]) => created.push(args),
      },
    }

    attachBoundary(services, { ...task, x: 100, y: 50, width: 100, height: 80 }, 'error')

    expect(created).toHaveLength(1)

    const [shape, position, host, hints] = created[0] as [
      Record<string, unknown>,
      { x: number; y: number },
      unknown,
      unknown,
    ]

    expect(shape).toMatchObject({
      type: 'bpmn:BoundaryEvent',
      eventDefinitionType: 'bpmn:ErrorEventDefinition',
    })
    expect(position).toEqual({ x: 124, y: 130 })
    expect(host).toMatchObject({ id: 'close' })
    expect(hints).toEqual({ attach: true })

    expect(hasErrorBoundary(task)).toBe(false)
    expect(
      hasErrorBoundary({
        ...task,
        attachers: [
          {
            id: 'b',
            businessObject: {
              $type: 'bpmn:BoundaryEvent',
              eventDefinitions: [{ $type: 'bpmn:ErrorEventDefinition' }],
            },
          },
        ],
      }),
    ).toBe(true)
  })

  it('reads, writes and removes properties on the process itself as camunda properties', async () => {
    const loaded = await load()
    const root = { id: 'review-alert', businessObject: loaded.process }

    expect(readProcessProperties(root)).toEqual({})

    writeProcessProperties(loaded.services, root, {
      'jube.startForm': 'a-guid',
      'jube.startFormVariables': 'to=To',
    })

    expect(readProcessProperties(root)).toEqual({
      'jube.startForm': 'a-guid',
      'jube.startFormVariables': 'to=To',
    })

    const xml = await loaded.xml()

    expect(xml).toContain('<camunda:property name="jube.startForm" value="a-guid"')
    expect(xml.indexOf('<bpmn:extensionElements>')).toBeLessThan(xml.indexOf('<bpmn:startEvent'))

    writeProcessProperties(loaded.services, root, {
      'jube.startForm': 'b-guid',
      'jube.startFormVariables': null,
    })

    expect(readProcessProperties(root)).toEqual({ 'jube.startForm': 'b-guid' })

    writeProcessProperties(loaded.services, root, { 'jube.startForm': null })

    expect(readProcessProperties(root)).toEqual({})
    expect(await loaded.xml()).not.toContain('camunda:properties')
  })

  it('writes the output parameter of a step beside its inputs and keeps each when the other changes', async () => {
    const loaded = await load()
    const task = loaded.element('close')

    writeInputs(loaded.services, task, [{ name: 'caseId', value: '', variable: 'caseId' }])
    writeOutputs(loaded.services, task, [{ name: 'note', value: '', variable: 'close_result' }])

    expect(readInputs(task)).toEqual([{ name: 'caseId', value: '', variable: 'caseId' }])
    expect(readOutputs(task)).toEqual([{ name: 'note', value: '', variable: 'close_result' }])

    writeInputs(loaded.services, task, [{ name: 'caseId', value: '7' }])

    expect(readOutputs(task)).toEqual([{ name: 'note', value: '', variable: 'close_result' }])

    writeOutputs(loaded.services, task, [])

    expect(readOutputs(task)).toEqual([])
    expect(readInputs(task)).toEqual([{ name: 'caseId', value: '7' }])

    writeInputs(loaded.services, task, [])

    expect((task.businessObject.extensionElements as unknown) ?? undefined).toBeUndefined()
    expect(await loaded.xml()).not.toContain('camunda:outputParameter')
  })

  it('reads and writes the documentation of the whole process', async () => {
    const loaded = await load()
    const root = { id: 'review-alert', businessObject: loaded.process }

    expect(readProcessDocumentation(root)).toBe('')

    writeProcessDocumentation(loaded.services, root, 'Purpose: Review an alert.')

    expect(readProcessDocumentation(root)).toBe('Purpose: Review an alert.')
    expect(await loaded.xml()).toContain('Purpose: Review an alert.')

    writeProcessDocumentation(loaded.services, root, '  ')

    expect(readProcessDocumentation(root)).toBe('')
  })
})
