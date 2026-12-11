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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, type Harness } from '../../../cases/checklist/__tests__/support'
import ElementPropertiesPanel from '../ElementPropertiesPanel.vue'
import type { ProcessTool } from '../../toolApi'
import {
  hasErrorBoundary,
  readAttr,
  readCondition,
  readDefaultFlowId,
  readDocumentation,
  readInputs,
  readMessageName,
  readProcessProperties,
  readProperties,
  readStep,
  readTimer,
  writeStep,
  type ElementLike,
  type Services,
} from '../moddleAccess'
import { load, type Loaded } from './support'

let harness: Harness | undefined
let loaded: Loaded
let revision = 0
let createShape: ReturnType<typeof vi.fn>

const tools: ProcessTool[] = [
  {
    name: 'CaseNoteInsert',
    group: 'Notes',
    title: 'Case note insert',
    description: 'Adds a note to a case. Notes are append-only.',
    kindId: 2,
    requiredPermissions: [68],
    parameters: [
      { name: 'model', description: 'The note.', jsonType: 'object', required: true, values: [] },
    ],
    output: 'Returns case note as JSON.',
  },
]

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

async function mount(id: string, extra: Record<string, unknown> = {}): Promise<ElementLike> {
  loaded = await load()
  revision = 0
  createShape = vi.fn()

  const base = loaded.services
  const bump = (): void => {
    revision++
    harness?.mounted.setProps({ revision })
  }

  const services: Services = {
    ...base,
    elementFactory: { createShape: (attributes) => ({ ...attributes }) },
    modeling: {
      updateProperties: (...args) => {
        base.modeling.updateProperties(...args)
        bump()
      },
      updateModdleProperties: (...args) => {
        base.modeling.updateModdleProperties(...args)
        bump()
      },
      createShape: createShape as never,
    },
  }

  const element =
    id === 'review-alert' ? { id, businessObject: loaded.process } : loaded.element(id)
  const elements = ['review', 'route', 'close'].map((each) => loaded.element(each))

  harness = await mountWith(ElementPropertiesPanel, {
    services,
    element,
    revision,
    roles: ['Reviewer', 'Manager'],
    processes: [{ key: 'child', name: 'Child process' }],
    decisions: [{ key: 'risk', name: 'Risk table' }],
    elements,
    ...extra,
  })

  return element
}

async function type(testId: string, value: string): Promise<void> {
  const field = harness!.byTestId(testId) as HTMLInputElement | HTMLTextAreaElement

  expect(field, testId).not.toBeNull()
  field.value = value
  field.dispatchEvent(new Event('input', { bubbles: true }))
  field.dispatchEvent(new Event('change', { bubbles: true }))
  await harness!.settle()
}

async function pick(testId: string, value: string): Promise<void> {
  const field = harness!.byTestId(testId) as HTMLSelectElement

  expect(field, testId).not.toBeNull()
  field.value = value
  field.dispatchEvent(new Event('change', { bubbles: true }))
  await harness!.settle()
}

async function tick(testId: string, checked: boolean): Promise<void> {
  const field = harness!.byTestId(testId) as HTMLInputElement

  expect(field, testId).not.toBeNull()
  field.checked = checked
  field.dispatchEvent(new Event('change', { bubbles: true }))
  await harness!.settle()
}

async function click(testId: string): Promise<void> {
  const field = harness!.byTestId(testId) as HTMLElement

  expect(field, testId).not.toBeNull()
  field.click()
  await harness!.settle()
}

describe('ElementPropertiesPanel', () => {
  it('says what kind of element is selected in plain words', async () => {
    await mount('review')

    expect(harness!.byTestId('editor-panel-kind')?.textContent).toBe('A person does something')
  })

  it('warns live that a person step has no instruction and writes it as documentation', async () => {
    const element = await mount('review')

    expect(harness!.byTestId('editor-instruction-warning')).not.toBeNull()

    await type('editor-instruction', 'Contact the customer, then press Done.')

    expect(readDocumentation(element)).toBe('Contact the customer, then press Done.')
    expect(harness!.byTestId('editor-instruction-warning')).toBeNull()
    expect(harness!.root.textContent).toContain(
      'Write it as an order: Contact the customer and record what you asked for',
    )
  })

  it('writes who, due after and a different person as the camunda attribute and properties', async () => {
    const element = await mount('review')

    await type('editor-who', 'Reviewer')
    await type('editor-due-amount', '4')
    await pick('editor-due-unit', 'hours')
    await tick('editor-different', true)

    expect(readAttr(element.businessObject, 'candidateGroups')).toBe('Reviewer')
    expect(readProperties(element)['jube.due']).toBe('PT4H')
    expect(readProperties(element)['jube.differentPerson']).toBe('true')
    expect(harness!.root.querySelectorAll('#editor-roles option').length).toBe(2)

    await type('editor-due-amount', '')

    expect(readProperties(element)['jube.due']).toBeUndefined()

    await tick('editor-different', false)

    expect(readProperties(element)['jube.differentPerson']).toBeUndefined()
  })

  it('writes working hours as its own property, moving the value and never keeping both kinds of due time', async () => {
    const element = await mount('review')

    await type('editor-due-amount', '4')
    await pick('editor-due-unit', 'hours')

    expect(readProperties(element)['jube.due']).toBe('PT4H')

    await tick('editor-due-working', true)

    expect(readProperties(element)['jube.dueBusiness']).toBe('PT4H')
    expect(readProperties(element)['jube.due']).toBeUndefined()
    expect(
      Array.from(harness!.root.querySelectorAll('[data-testid="editor-due-unit"] option')).map(
        (o) => o.getAttribute('value'),
      ),
    ).toEqual(['minutes', 'hours'])

    await type('editor-due-amount', '9000')

    expect(readProperties(element)['jube.dueBusiness']).toBe('PT4H')

    await type('editor-due-amount', '16')

    expect(readProperties(element)['jube.dueBusiness']).toBe('PT16H')

    await tick('editor-due-working', false)

    expect(readProperties(element)['jube.due']).toBe('PT16H')
    expect(readProperties(element)['jube.dueBusiness']).toBeUndefined()
  })

  it('refuses a role name the guard would refuse and a due amount that is not a number of units', async () => {
    const element = await mount('review')

    await type('editor-who', 'bad<role>')

    expect(readAttr(element.businessObject, 'candidateGroups')).toBe('')
    expect(harness!.root.textContent).toContain('Use role names made of letters')

    await type('editor-due-amount', '0')

    expect(readProperties(element)['jube.due']).toBeUndefined()
  })

  it('builds choices with a suggested key and writes outcomes and the ones that need a reason', async () => {
    const element = await mount('review')

    await click('editor-outcome-add')
    await type('editor-outcome-label-0', 'Escalate to engineering')

    expect((harness!.byTestId('editor-outcome-key-0') as HTMLInputElement).value).toBe(
      'escalate-to-engineering',
    )

    await click('editor-outcome-add')
    await type('editor-outcome-label-1', 'False alarm')
    await tick('editor-outcome-reason-1', true)

    expect(readProperties(element)['jube.outcomes']).toBe(
      'escalate-to-engineering:Escalate to engineering|false-alarm:False alarm',
    )
    expect(readProperties(element)['jube.outcomeNeedsReason']).toBe('false-alarm')

    await click('editor-outcome-remove-0')

    expect(readProperties(element)['jube.outcomes']).toBe('false-alarm:False alarm')
  })

  it('keeps a half-written choice on screen without writing it to the diagram', async () => {
    const element = await mount('review')

    await click('editor-outcome-add')
    await type('editor-outcome-key-0', 'Bad Key')

    expect(readProperties(element)['jube.outcomes']).toBeUndefined()
    expect(harness!.byTestId('editor-outcome-key-0')).not.toBeNull()
    expect(harness!.root.textContent).toContain('The key is one lowercase word')
  })

  const forms = [
    {
      formGuid: '5b7c1d0e-0000-4000-8000-000000000001',
      name: 'Review form',
      workflowName: 'Alerts',
      fields: ['Amount', 'Note'],
    },
    {
      formGuid: '5b7c1d0e-0000-4000-8000-000000000002',
      name: 'Other form',
      workflowName: 'Cases',
      fields: ['Reason'],
    },
  ]

  it('picks a case form by name, writes its form key and offers its fields for the variables', async () => {
    const element = await mount('review', { forms })
    const guid = forms[0]!.formGuid
    const select = harness!.byTestId('editor-form-select') as HTMLSelectElement

    expect([...select.options].map((option) => option.textContent?.trim())).toEqual([
      'No form',
      'Review form (Alerts)',
      'Other form (Cases)',
    ])

    await pick('editor-form-select', guid)

    expect(readAttr(element.businessObject, 'formKey')).toBe(`jube-case-form:${guid}`)

    const offered = [...harness!.root.querySelectorAll('#editor-form-fields option')].map(
      (option) => option.getAttribute('value'),
    )

    expect(offered).toEqual(['Amount', 'Note'])

    await click('editor-variable-add')
    await type('editor-variable-name-0', 'amount')
    await type('editor-variable-field-0', 'Amount')

    expect(readProperties(element)['jube.formVariables']).toBe('amount=Amount')

    await type('editor-variable-field-0', 'FreeText')

    expect(readProperties(element)['jube.formVariables']).toBe('amount=FreeText')

    await pick('editor-form-select', '')

    expect(readAttr(element.businessObject, 'formKey')).toBe('')
  })

  it('offers a case form on a case process and not on an Ask Jooby process', async () => {
    await mount('review', { forms, processType: 1 })

    expect(harness!.byTestId('editor-form-select')).not.toBeNull()
    harness!.unmount()
    await mount('review', { forms, processType: 3 })

    expect(harness!.byTestId('editor-form')).toBeNull()
    harness!.unmount()
    await mount('review-alert', { forms, processType: 3 })

    expect(harness!.byTestId('editor-start-form-select')).toBeNull()
    expect(harness!.root.querySelector('[data-testid^="editor-trigger"]')).toBeNull()
  })

  it('shows a form guid that is not among the case forms read-only with a warning', async () => {
    const unknown = '5b7c1d0e-0000-4000-8000-0000000000ff'
    const element = await mount('review', { forms })

    element.businessObject.set!('camunda:formKey', `jube-case-form:${unknown}`)
    harness!.mounted.setProps({ revision: 1 })
    await harness!.settle()

    const field = harness!.byTestId('editor-form-select-unknown') as HTMLInputElement

    expect(field.value).toBe(unknown)
    expect(field.readOnly).toBe(true)
    expect(harness!.byTestId('editor-form-select-warning')).not.toBeNull()
  })

  it('writes the start form and its variables onto the process itself and removes them with the form', async () => {
    const element = await mount('review-alert', { forms })
    const guid = forms[1]!.formGuid

    await pick('editor-start-form-select', guid)

    expect(readProcessProperties(element)['jube.startForm']).toBe(guid)

    await click('editor-start-variable-add')
    await type('editor-start-variable-name-0', 'to')
    await type('editor-start-variable-field-0', 'Reason')

    expect(readProcessProperties(element)['jube.startFormVariables']).toBe('to=Reason')
    expect(readProcessProperties(element)['jube.startForm']).toBe(guid)

    await pick('editor-start-form-select', '')

    expect(readProcessProperties(element)).toEqual({})
  })

  it('chooses a tool from the browser, writes its topic and warns that a step needs an error path', async () => {
    const element = await mount('close', { tools })

    expect(harness!.byTestId('editor-boundary-warning')).not.toBeNull()
    expect(harness!.byTestId('editor-step-current')?.textContent).toContain('Closes the case')

    await click('editor-tool-browse')
    await click('editor-tool-CaseNoteInsert')

    expect(readStep(element)).toBe('jube.tool.CaseNoteInsert')
    expect(readAttr(element.businessObject, 'type')).toBe('external')
    expect(harness!.byTestId('editor-tool-browser')).toBeNull()
    expect(harness!.byTestId('editor-tool-form')).not.toBeNull()
    expect(readDocumentation(element)).toContain('Adds a note to a case.')

    await click('editor-add-error-path')

    expect(createShape).toHaveBeenCalledTimes(1)
    expect(hasErrorBoundary(element)).toBe(false)
  })

  it('asks an agent with an instruction written as the prompt input', async () => {
    const element = await mount('close', { tools })

    await click('editor-tool-browse')
    await click('editor-tool-agent')

    expect(harness!.byTestId('editor-agent-name')).not.toBeNull()
    expect(readStep(element)).toBe('jube.case.close')

    await type('editor-agent-name', 'Triage')
    await type('editor-agent-prompt', 'Review the alert.')

    expect(readStep(element)).toBe('jube.agent.Triage')
    expect(readInputs(element)).toEqual([{ name: 'prompt', value: 'Review the alert.' }])

    await click('editor-input-add')
    await type('editor-input-name-0', 'subject')
    await type('editor-input-value-0', 'Hello')

    expect(readInputs(element)).toEqual([
      { name: 'prompt', value: 'Review the alert.' },
      { name: 'subject', value: 'Hello' },
    ])
  })

  it('writes a note on any element and the purpose of the whole process', async () => {
    const gateway = await mount('route')

    await type('editor-note', 'Decides whether the alert is approved.')

    expect(readDocumentation(gateway)).toBe('Decides whether the alert is approved.')

    const process = await mount('review-alert')

    expect(harness!.byTestId('editor-docs-missing')).not.toBeNull()

    await type('editor-doc-purpose', 'Review an alert.')
    await type('editor-doc-starts', 'An alert is raised.')

    expect(readDocumentation(process)).toBe(
      'Purpose: Review an alert.\nStarts when: An alert is raised.',
    )
    expect(harness!.byTestId('editor-docs-missing')).toBeNull()
  })

  it('lists the flows leaving an exclusive gateway and fills in a condition for a task outcome', async () => {
    const element = await mount('route')

    expect(harness!.byTestId('editor-flows')).not.toBeNull()
    expect(harness!.byTestId('editor-condition-0')).not.toBeNull()

    await pick('editor-insert-0', 'outcome|review|reject')

    const [first, second] = element.outgoing!

    expect(readCondition(first!)).toBe("not empty review_outcome and review_outcome eq 'reject'")
    expect((harness!.byTestId('editor-condition-0') as HTMLInputElement).value).toContain(
      'review_outcome',
    )

    expect(harness!.byTestId('editor-insert-1')!.querySelectorAll('optgroup')).toHaveLength(1)

    writeStep(loaded!.services, loaded!.element('close'), 'jube.agent.Triage')
    revision++
    harness!.mounted.setProps({ revision })
    await harness!.settle()

    const groups = [...harness!.byTestId('editor-insert-1')!.querySelectorAll('optgroup')].map(
      (g) => g.label,
    )

    expect(groups).toContain('Verdict of an agent step')

    await pick('editor-insert-1', 'verdict|close|CRITICAL')

    expect(readCondition(second!)).toBe("not empty close_verdict and close_verdict eq 'CRITICAL'")

    await type('editor-condition-1', 'true')

    expect(readCondition(second!)).toBe('true')
    expect(harness!.byTestId('editor-condition-problem-1')).toBeNull()

    await type('editor-condition-1', 'amount == 1')

    expect(harness!.byTestId('editor-condition-problem-1')).not.toBeNull()

    await type('editor-condition-1', 'true')
  })

  it('makes one flow the default, which carries no condition', async () => {
    const element = await mount('route')

    await type('editor-condition-1', 'true')
    await tick('editor-default-1', true)

    expect(readDefaultFlowId(element)).toBe('f4')
    expect(readCondition(element.outgoing![1]!)).toBe('')
    expect(harness!.byTestId('editor-condition-1')).toBeNull()

    await tick('editor-default-none', true)

    expect(readDefaultFlowId(element)).toBe('')
  })

  it('writes a timer wait as a number and unit and a message wait as a name', async () => {
    const timer = await mount('timer')

    await type('editor-timer-amount', '2')
    await pick('editor-timer-unit', 'days')

    expect(readTimer(timer)).toBe('P2D')
    expect(harness!.byTestId('editor-panel-kind')?.textContent).toBe('Wait for a time')

    harness!.unmount()

    const reply = await mount('reply')

    await type('editor-message', 'Customer replied')

    expect(readMessageName(reply)).toBe('Customer replied')
  })

  it('shows a duration it cannot express as one number and unit instead of overwriting it silently', async () => {
    const timer = await mount('timer')

    loaded.services.modeling.updateModdleProperties(
      timer,
      (timer.businessObject.eventDefinitions as never[])[0]!,
      {
        timeDuration: loaded.services.bpmnFactory.create('bpmn:FormalExpression', { body: 'P1M' }),
      },
    )
    harness!.mounted.setProps({ revision: ++revision })
    await harness!.settle()

    expect(harness!.byTestId('editor-timer-other')?.textContent).toContain('P1M')
  })

  it('offers approved processes to call and keeps one that is no longer approved', async () => {
    const element = await mount('call')

    await pick('editor-called', 'child')

    expect(element.businessObject.calledElement).toBe('child')
    expect(harness!.root.querySelectorAll('[data-testid="editor-called"] option').length).toBe(2)
  })

  it('describes the outcome an end event stands for', async () => {
    await mount('end')

    expect(harness!.root.textContent).toContain('Describe the outcome that ends the process')
    expect(harness!.byTestId('editor-user-task')).toBeNull()
  })

  it('shows the history setting for the whole process when nothing is selected', async () => {
    await mount('review-alert')

    expect(harness!.byTestId('editor-panel-kind')?.textContent).toBe('The whole process')
    expect((harness!.byTestId('editor-history') as HTMLInputElement).value).toBe('30')

    await type('editor-history', '90')

    expect(loaded.process.get!('camunda:historyTimeToLive')).toBe('90')

    await type('editor-history', '0')

    expect(loaded.process.get!('camunda:historyTimeToLive')).toBe('90')
  })
})
