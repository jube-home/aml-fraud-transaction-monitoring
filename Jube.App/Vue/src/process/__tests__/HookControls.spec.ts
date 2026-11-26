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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import type { FormField } from '../../formModel/types'
import { toMapping, toRows } from '../hookApi'
import HookDefinitionControl from '../HookDefinitionControl.vue'
import HookMappingControl from '../HookMappingControl.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

function field(name: string, label: string): FormField {
  return { name, label } as FormField
}

const definitions: StubRoute = [
  'GET',
  /\/api\/ProcessDefinition$/,
  () => ({
    status: 200,
    body: [
      {
        id: 1,
        definitionKey: 'review',
        kind: 1,
        name: 'Review a case',
        latestVersionNumber: 1,
        latestStatus: 3,
        approvedVersionNumber: 1,
        createdUser: 'a',
      },
      {
        id: 2,
        definitionKey: 'draft-only',
        kind: 1,
        name: 'Draft only',
        latestVersionNumber: 1,
        latestStatus: 1,
        approvedVersionNumber: null,
        createdUser: 'a',
      },
    ],
  }),
]

const events: StubRoute = [
  'GET',
  /\/api\/ProcessHook\/Events$/,
  () => ({
    status: 200,
    body: [
      { kind: 1, name: 'Case created', variables: ['caseId', 'status'] },
      { kind: 5, name: 'Case form submitted', variables: ['caseId', 'formGuid'] },
    ],
  }),
]

async function choose(select: HTMLSelectElement, value: string): Promise<void> {
  select.value = value
  select.dispatchEvent(new Event('change', { bubbles: true }))
  await harness!.settle()
}

describe('HookDefinitionControl', () => {
  it('offers the approved BPMN processes by name and keeps an unlisted saved key', async () => {
    api = stubApi([definitions])
    harness = await mountWith(HookDefinitionControl, {
      field: field('definitionKey', 'Process'),
      values: { definitionKey: 'gone-process' },
    })

    const select = harness.byTestId('field-definitionKey') as HTMLSelectElement

    expect(Array.from(select.options).map((option) => option.value)).toEqual([
      '',
      'gone-process',
      'review',
    ])
    expect(select.value).toBe('gone-process')
  })

  it('offers an empty choice and no draft process for a new hook', async () => {
    api = stubApi([definitions])
    harness = await mountWith(HookDefinitionControl, {
      field: field('definitionKey', 'Process'),
      values: { definitionKey: '' },
    })

    const select = harness.byTestId('field-definitionKey') as HTMLSelectElement

    expect(Array.from(select.options).map((option) => option.textContent?.trim())).toEqual([
      'Choose a process',
      'Review a case',
    ])
  })

  it('reports the process the user chose against its own field', async () => {
    api = stubApi([definitions])
    harness = await mountWith(
      HookDefinitionControl,
      { field: field('definitionKey', 'Process'), values: { definitionKey: '' } },
      ['change'],
    )
    await choose(harness.byTestId('field-definitionKey') as HTMLSelectElement, 'review')

    expect(harness.mounted.emitted.change).toEqual([['definitionKey', 'review']])
  })

  it('cannot be changed while the form is locked', async () => {
    api = stubApi([definitions])
    harness = await mountWith(HookDefinitionControl, {
      field: field('definitionKey', 'Process'),
      values: { definitionKey: 'review' },
      disabled: true,
    })

    expect((harness.byTestId('field-definitionKey') as HTMLSelectElement).disabled).toBe(true)
  })
})

describe('HookMappingControl', () => {
  const mapping = field('variableMapping', 'Variables passed to the process')

  it('names the variables the chosen event exposes and offers only those as sources', async () => {
    api = stubApi([events])
    harness = await mountWith(HookMappingControl, {
      field: mapping,
      values: { eventKind: 5, variableMapping: { theCase: 'caseId' } },
    })

    expect(harness.root.textContent).toContain('caseId, formGuid')

    const source = harness.byTestId('hook-mapping-source') as HTMLSelectElement

    expect(Array.from(source.options).map((option) => option.value)).toEqual(['caseId', 'formGuid'])
    expect(source.value).toBe('caseId')
    expect((harness.byTestId('hook-mapping-target') as HTMLInputElement).value).toBe('theCase')
  })

  it('adds a row defaulting to the first exposed variable and reports the mapping once it is named', async () => {
    api = stubApi([events])
    harness = await mountWith(
      HookMappingControl,
      { field: mapping, values: { eventKind: 1, variableMapping: {} } },
      ['change'],
    )
    harness.byTestId('hook-add-mapping')!.click()
    await harness.settle()

    const target = harness.byTestId('hook-mapping-target') as HTMLInputElement

    target.value = 'theStatus'
    target.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()

    expect(harness.mounted.emitted.change?.at(-1)).toEqual([
      'variableMapping',
      { theStatus: 'caseId' },
    ])

    await choose(harness.byTestId('hook-mapping-source') as HTMLSelectElement, 'status')

    expect(harness.mounted.emitted.change?.at(-1)).toEqual([
      'variableMapping',
      { theStatus: 'status' },
    ])
  })

  it('removes a row and reports what is left', async () => {
    api = stubApi([events])
    harness = await mountWith(
      HookMappingControl,
      { field: mapping, values: { eventKind: 1, variableMapping: { a: 'caseId', b: 'status' } } },
      ['change'],
    )
    harness.root.querySelector<HTMLElement>('[data-testid="hook-mapping-remove"]')!.click()
    await harness.settle()

    expect(harness.mounted.emitted.change?.at(-1)).toEqual(['variableMapping', { b: 'status' }])
  })

  it('reads a new record that starts with an empty list as an empty mapping', async () => {
    api = stubApi([events])
    harness = await mountWith(HookMappingControl, {
      field: mapping,
      values: { eventKind: 1, variableMapping: [] },
    })

    expect(harness.root.querySelectorAll('[data-testid="hook-mapping-row"]')).toHaveLength(0)
  })

  it('follows the record when another one is opened', async () => {
    api = stubApi([events])
    harness = await mountWith(HookMappingControl, {
      field: mapping,
      values: { eventKind: 1, variableMapping: { a: 'caseId' } },
    })
    harness.mounted.setProps({
      values: { eventKind: 1, variableMapping: { x: 'status', y: 'caseId' } },
    })
    await harness.settle()

    expect(harness.root.querySelectorAll('[data-testid="hook-mapping-row"]')).toHaveLength(2)
  })

  it('cannot be edited while the form is locked', async () => {
    api = stubApi([events])
    harness = await mountWith(HookMappingControl, {
      field: mapping,
      values: { eventKind: 1, variableMapping: { a: 'caseId' } },
      disabled: true,
    })

    expect((harness.byTestId('hook-add-mapping') as HTMLButtonElement).disabled).toBe(true)
    expect((harness.byTestId('hook-mapping-target') as HTMLInputElement).disabled).toBe(true)
    expect((harness.byTestId('hook-mapping-remove') as HTMLButtonElement).disabled).toBe(true)
  })
})

describe('mapping helpers', () => {
  it('turns a mapping into rows and back, dropping blank rows', () => {
    expect(toRows({ a: 'caseId' })).toEqual([{ target: 'a', source: 'caseId' }])
    expect(
      toMapping([
        { target: ' a ', source: 'caseId' },
        { target: '', source: 'status' },
        { target: 'b', source: '' },
      ]),
    ).toEqual({ a: 'caseId' })
  })
})
