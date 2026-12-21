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

import { afterEach, describe, expect, it } from 'vitest'
import { areaFieldControls } from '../../formModel/areaFieldControls'
import type { FormField } from '../../formModel/types'
import { mountWith, stubApi, type Harness } from '../checklist/__tests__/support'
import ExtractionSourceControl from '../ExtractionSourceControl.vue'
import {
  missing,
  operatorsForConditions,
  parseComposition,
  reconcile,
  serialiseComposition,
  stepsFor,
  typeBefore,
} from '../extractionComposition'
import { isChosen, sourceGroups, type SourceField } from '../extractionSourceApi'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

const field = { name: 'sourceGuid', label: 'Source' } as unknown as FormField

const source = (patch: Partial<SourceField>): SourceField => ({
  guid: 'a0000000-0000-0000-0000-000000000001',
  memberId: 0,
  group: 'Payload',
  entity: 'Amount',
  memberName: 'Value',
  id: 'Payload.Amount',
  path: 'payload.Amount',
  dataTypeId: 3,
  archiveKey: true,
  ...patch,
})

const rule = 'b0000000-0000-0000-0000-000000000002'

const fields = [
  source({}),
  source({
    guid: rule,
    group: 'Activation',
    entity: 'Velocity',
    id: 'Activation.Velocity',
    path: 'activation.Velocity',
    dataTypeId: 5,
    archiveKey: false,
  }),
  source({
    guid: rule,
    memberId: 3,
    group: 'Activation',
    entity: 'Velocity',
    memberName: 'Shadow',
    id: 'ShadowActivation.Velocity',
    path: 'shadowActivation.Velocity',
    dataTypeId: 5,
    archiveKey: false,
  }),
]

async function mountControl(values: Record<string, unknown>, disabled = false) {
  api = stubApi([
    ['GET', /^\/api\/CaseWorkflowXPath\/Fields\/5/, () => ({ status: 200, body: fields })],
    [
      'POST',
      /^\/api\/CaseWorkflowXPath\/Preview/,
      () => ({
        status: 200,
        body: {
          rowCount: 50,
          members: [
            {
              guid: fields[0]!.guid,
              memberId: 0,
              memberName: 'Value',
              path: 'payload.Amount',
              dataTypeId: 3,
              coverage: 48,
              samples: ['12.5', '99'],
              masked: false,
            },
          ],
        },
      }),
    ],
  ])
  harness = await mountWith(ExtractionSourceControl, { field, values, disabled }, ['change'])
  await harness.settle()
  await harness.settle()
}

describe('ExtractionSourceControl', () => {
  it('is the control of the source field', () => {
    expect(areaFieldControls('CaseWorkflowXPath')?.sourceGuid).toBeDefined()
  })

  it('groups the members of one entity together and searches them', () => {
    const groups = sourceGroups(fields, '')

    expect(groups.map((group) => group.name)).toEqual(['Activation', 'Payload'])
    expect(groups[0]!.entities).toHaveLength(1)
    expect(groups[0]!.entities[0]!.fields).toHaveLength(2)
    expect(sourceGroups(fields, 'amount').map((group) => group.name)).toEqual(['Payload'])
  })

  it('shows the path, badges and preview of the chosen source', async () => {
    await mountControl({ caseWorkflowId: 5, sourceGuid: fields[0]!.guid, sourceMemberId: 0 })

    expect(harness!.byTestId('extraction-source-path')!.textContent).toBe('payload.Amount')
    expect(harness!.byTestId('field-sourceGuid')!.textContent).toContain('Payload / Amount / Value')
    expect(harness!.byTestId('extraction-source-preview')!.textContent).toContain('48 of 50')
    expect(harness!.byTestId('extraction-source-preview')!.textContent).toContain('12.5')
  })

  it('asks for nothing about a preview until a source is chosen', async () => {
    await mountControl({ caseWorkflowId: 5, sourceGuid: '', sourceMemberId: null })

    expect(harness!.byTestId('extraction-source-preview')).toBeNull()
    expect(harness!.byTestId('extraction-source-path')).toBeNull()
  })

  it('sets both the source guid and the member', async () => {
    await mountControl({ caseWorkflowId: 5, sourceGuid: '' })

    harness!.root.querySelector<HTMLElement>('[data-source="ShadowActivation.Velocity"]')!.click()

    expect(harness!.mounted.emitted.change).toEqual([
      ['sourceGuid', rule],
      ['sourceMemberId', 3],
    ])
  })

  it('edits a composition instead of picking a source once a kind is chosen', async () => {
    await mountControl({ caseWorkflowId: 5, sourceGuid: '' })

    const select = harness!.byTestId('extraction-composition-kind') as HTMLSelectElement
    select.value = '2'
    select.dispatchEvent(new Event('change'))

    expect(harness!.mounted.emitted.change).toEqual([
      ['compositionKindId', 2],
      ['sourceGuid', '00000000-0000-0000-0000-000000000000'],
      ['sourceMemberId', 0],
      ['composition', '{"inputs":[],"separator":", "}'],
    ])
  })

  it('previews the result of a stored composition beside its parts', async () => {
    await mountControl({
      caseWorkflowId: 5,
      compositionKindId: 2,
      composition: '{"inputs":[{"id":"Payload.Amount"}]}',
    })

    expect(harness!.byTestId('extraction-composition')).not.toBeNull()
    expect(harness!.byTestId('field-sourceGuid')).toBeNull()
    expect(harness!.byTestId('extraction-source-preview')!.textContent).toContain('48 of 50')
  })

  it('carries the chosen source into a composition and restores it on the way back', async () => {
    await mountControl({ caseWorkflowId: 5, sourceGuid: fields[0]!.guid, sourceMemberId: 0 })

    const select = harness!.byTestId('extraction-composition-kind') as HTMLSelectElement
    select.value = '1'
    select.dispatchEvent(new Event('change'))
    select.value = '0'
    select.dispatchEvent(new Event('change'))

    expect(harness!.mounted.emitted.change).toEqual([
      ['compositionKindId', 1],
      ['sourceGuid', '00000000-0000-0000-0000-000000000000'],
      ['sourceMemberId', 0],
      ['composition', '{"inputs":[{"id":"Payload.Amount"}]}'],
      ['compositionKindId', 0],
      ['sourceGuid', fields[0]!.guid],
      ['sourceMemberId', 0],
      ['composition', null],
    ])
  })

  it('never takes the empty guid for a chosen source', () => {
    const empty = source({ guid: '00000000-0000-0000-0000-000000000000' })

    expect(isChosen(empty, empty.guid, 0)).toBe(false)
    expect(isChosen(fields[0]!, fields[0]!.guid.toUpperCase(), 0)).toBe(true)
  })

  it('drops the steps that no longer suit the value once an input changes', () => {
    const text = source({ id: 'Payload.Name', entity: 'Name', dataTypeId: 1 })
    const all = [...fields, text]
    const steps = [{ operator: 'add', value: 1 }, { operator: 'round' }]

    const kept = reconcile(
      3,
      { ...parseComposition(''), inputs: [{ id: 'Payload.Amount' }], steps },
      all,
    )
    const dropped = reconcile(
      3,
      { ...parseComposition(''), inputs: [{ id: 'Payload.Name' }], steps },
      all,
    )
    const waiting = reconcile(3, { ...parseComposition(''), inputs: [{ id: '' }], steps }, all)
    const chained = reconcile(
      3,
      {
        ...parseComposition(''),
        inputs: [{ id: 'Payload.Name' }],
        steps: [{ operator: 'upper' }, { operator: 'length' }, { operator: 'trim' }],
      },
      all,
    )

    expect(kept.removed).toBe(0)
    expect(dropped.removed).toBe(2)
    expect(dropped.type).toBe('text')
    expect(dropped.composition.steps).toEqual([])
    expect(waiting.removed).toBe(0)
    expect(chained.composition.steps.map((item) => item.operator)).toEqual(['upper', 'length'])
    expect(chained.type).toBe('number')
  })

  it('names what a composition still needs before it is previewed', () => {
    const base = parseComposition('')

    expect(missing(3, base)).toEqual({ reason: 'inputs', number: 0 })
    expect(missing(3, { ...base, inputs: [{ id: 'Payload.Amount' }] })).toEqual({
      reason: 'steps',
      number: 0,
    })
    expect(
      missing(3, {
        ...base,
        inputs: [{ id: 'Payload.Amount' }],
        steps: [{ operator: 'absolute' }, { operator: 'clamp', value: [5, 1] }],
      }),
    ).toEqual({ reason: 'operand', number: 2 })
    expect(missing(4, base)).toEqual({ reason: 'cases', number: 0 })
    expect(missing(5, { ...base, inputs: [{ id: 'Payload.Amount' }] })).toBeNull()
  })

  it('says what is missing instead of asking for a preview', async () => {
    await mountControl({ caseWorkflowId: 5, compositionKindId: 3, composition: '{"inputs":[]}' })

    expect(harness!.byTestId('extraction-preview-hint')!.textContent).toContain('every input')
    expect(harness!.byTestId('extraction-source-preview')).toBeNull()
  })

  it('reorders steps only where the value still suits them and refuses a repeated input', async () => {
    await mountControl({
      caseWorkflowId: 5,
      compositionKindId: 2,
      composition:
        '{"inputs":[{"id":"Activation.Velocity"},{"id":"ShadowActivation.Velocity"}],"steps":[{"operator":"upper"},{"operator":"trim"},{"operator":"length"}]}',
    })

    const up = [
      ...harness!.root.querySelectorAll<HTMLButtonElement>('[data-testid="extraction-step-up"]'),
    ]
    const down = [
      ...harness!.root.querySelectorAll<HTMLButtonElement>('[data-testid="extraction-step-down"]'),
    ]

    expect(up.map((button) => button.disabled)).toEqual([true, false, true])
    expect(down.map((button) => button.disabled)).toEqual([false, true, true])

    down[0]!.click()

    expect(JSON.parse(harness!.mounted.emitted.change!.at(-1)![1] as string).steps).toEqual([
      { operator: 'trim' },
      { operator: 'upper' },
      { operator: 'length' },
    ])

    const second = harness!.root.querySelectorAll<HTMLSelectElement>(
      '[data-testid="extraction-input"] select',
    )[1]!
    const taken = [...second.options].find((option) => option.value === 'Activation.Velocity')!

    expect(taken.disabled).toBe(true)
  })

  it('writes only the keys the kind accepts', () => {
    const composition = parseComposition(
      '{"inputs":[{"id":"Payload.Amount"},{"id":"Payload.Other"}],"steps":[{"operator":"absolute"}]}',
    )

    expect(JSON.parse(serialiseComposition(3, composition))).toEqual({
      inputs: [{ id: 'Payload.Amount' }],
      steps: [{ operator: 'absolute' }],
    })
    expect(JSON.parse(serialiseComposition(5, composition))).toEqual({ inputs: composition.inputs })
    expect(JSON.parse(serialiseComposition(4, composition))).toEqual({ cases: [] })
  })

  it('offers each step only the operators of the type reaching it', () => {
    const composition = parseComposition(
      '{"inputs":[{"id":"Payload.Amount"}],"steps":[{"operator":"absolute"}]}',
    )

    expect(typeBefore(3, composition, fields, 1)).toBe('number')
    expect(stepsFor('text').map((item) => item.operator)).toContain('keep_last')
    expect(stepsFor('number').map((item) => item.operator)).not.toContain('upper')
  })

  it('limits condition operators to the basic set', () => {
    const operators = ['equal', 'less', 'regex', 'is_null'].map((type) => ({
      type,
      label: type,
      group: 'g',
      arguments: [],
      applyTo: ['string'],
      template: type,
    }))
    const allowed = operatorsForConditions(operators)

    expect(allowed.map((operator) => operator.type)).toEqual(['equal', 'less', 'is_null'])
    expect(allowed[1]!.applyTo).not.toContain('string')
    expect(allowed[2]!.applyTo).toContain('boolean')
  })
})
