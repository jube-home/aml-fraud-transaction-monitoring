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
import { mountWith, type Harness } from '../../../cases/checklist/__tests__/support'
import type { ProcessTool } from '../../toolApi'
import ToolParameterForm from '../ToolParameterForm.vue'
import type { NameValue } from '../moddleAccess'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const tool: ProcessTool = {
  name: 'CaseChecklistCheck',
  group: 'Cases',
  title: 'Check',
  description: 'Ticks an item.',
  kindId: 2,
  requiredPermissions: [],
  parameters: [
    { name: 'caseId', description: 'The case.', jsonType: 'integer', required: true, values: [] },
    { name: 'mode', description: 'How.', jsonType: 'string', required: false, values: ['a', 'b'] },
    { name: 'flag', description: 'Yes or no.', jsonType: 'boolean', required: false, values: [] },
  ],
  output: 'Returns checklist as JSON.',
}

async function set(testId: string, value: string): Promise<void> {
  const field = harness!.byTestId(testId) as HTMLInputElement | HTMLSelectElement

  expect(field, testId).not.toBeNull()
  field.value = value
  field.dispatchEvent(new Event('input', { bubbles: true }))
  field.dispatchEvent(new Event('change', { bubbles: true }))
  await harness!.settle()
}

async function mount(
  inputs: NameValue[] = [],
): Promise<{ inputs: NameValue[][]; outputs: string[] }> {
  const seen = { inputs: [] as NameValue[][], outputs: [] as string[] }

  harness = await mountWith(ToolParameterForm, {
    tool,
    inputs,
    output: '',
    stepId: 'tick-it',
    choices: [{ id: 'review', name: 'Review' }],
    onInputs: (rows: NameValue[]) => seen.inputs.push(rows),
    onOutput: (name: string) => seen.outputs.push(name),
  })

  return seen
}

describe('ToolParameterForm', () => {
  it('shows each parameter with its type, description and whether it is required', async () => {
    await mount()

    const param = harness!.byTestId('editor-param-caseId')!

    expect(param.textContent).toContain('caseId')
    expect(param.textContent).toContain('required')
    expect(param.textContent).toContain('a whole number')
    expect(param.textContent).toContain('The case.')
    expect(harness!.byTestId('editor-param-missing-caseId')).not.toBeNull()
  })

  it('writes a typed value, a process variable, the case and an earlier choice as input parameters', async () => {
    const seen = await mount()

    await set('editor-param-value-caseId', '12')
    expect(seen.inputs.at(-1)).toEqual([{ name: 'caseId', value: '12' }])

    await set('editor-param-source-caseId', 'variable')
    await set('editor-param-value-caseId', 'amount')
    expect(seen.inputs.at(-1)).toEqual([{ name: 'caseId', value: '', variable: 'amount' }])

    await set('editor-param-source-caseId', 'case')
    expect(seen.inputs.at(-1)).toEqual([{ name: 'caseId', value: '', variable: 'caseId' }])
    expect(harness!.byTestId('editor-param-missing-caseId')).toBeNull()

    await set('editor-param-source-caseId', 'choice')
    await set('editor-param-value-caseId', 'review')
    expect(seen.inputs.at(-1)).toEqual([{ name: 'caseId', value: '', variable: 'review_outcome' }])
  })

  it('offers the allowed values of an enumeration and true or false for a boolean', async () => {
    const seen = await mount([{ name: 'caseId', value: '', variable: 'caseId' }])

    await set('editor-param-value-mode', 'b')
    expect(seen.inputs.at(-1)).toEqual([
      { name: 'caseId', value: '', variable: 'caseId' },
      { name: 'mode', value: 'b' },
    ])

    await set('editor-param-value-flag', 'true')
    expect(seen.inputs.at(-1)).toContainEqual({ name: 'flag', value: 'true' })
  })

  it('restores the source of a parameter that is already written in the diagram', async () => {
    await mount([{ name: 'caseId', value: '', variable: 'caseId' }])

    expect((harness!.byTestId('editor-param-source-caseId') as HTMLSelectElement).value).toBe(
      'case',
    )
  })

  it('names the variable the result is saved as and refuses a name that is not plain', async () => {
    const seen = await mount()

    await set('editor-tool-output', 'ticked')
    expect(seen.outputs.at(-1)).toBe('ticked')

    await set('editor-tool-output', 'not valid!')
    expect(seen.outputs.at(-1)).toBe('ticked')
    expect(harness!.root.textContent).toContain('tick_it_result')
    expect(harness!.byTestId('editor-tool-output-note')?.textContent).toBe(
      'Returns checklist as JSON.',
    )
  })
})

describe('ToolParameterForm for the language model step', () => {
  const llm: ProcessTool = {
    name: 'LlmPrompt',
    group: 'Language model',
    title: 'Ask the language model',
    description: 'Sends one prompt.',
    kindId: 2,
    requiredPermissions: [65],
    parameters: [
      {
        name: 'prompt',
        description: 'What to ask.',
        jsonType: 'string',
        required: true,
        values: [],
        multiline: true,
        placeholder: 'Summarise case [@caseKeyValue@].',
      },
      {
        name: 'responseFields',
        description: 'Names.',
        jsonType: 'string',
        required: false,
        values: [],
      },
    ],
    output: 'Saves the answer.',
  }

  async function mountLlm(inputs: NameValue[]): Promise<NameValue[][]> {
    const seen: NameValue[][] = []

    harness = await mountWith(ToolParameterForm, {
      tool: llm,
      inputs,
      output: '',
      stepId: 'ask',
      choices: [],
      onInputs: (rows: NameValue[]) => seen.push(rows),
    })

    return seen
  }

  it('draws a multiline parameter as a plain textarea with its example', async () => {
    await mountLlm([])

    const prompt = harness!.byTestId('editor-param-value-prompt') as HTMLTextAreaElement

    expect(prompt.tagName).toBe('TEXTAREA')
    expect(prompt.placeholder).toBe('Summarise case [@caseKeyValue@].')
    expect(prompt.className).not.toContain('font-mono')
    expect(harness!.byTestId('editor-param-value-responseFields')!.tagName).toBe('INPUT')
  })

  it('writes the prompt and the token values as ordinary inputs of the step', async () => {
    const seen = await mountLlm([{ name: 'responseFields', value: 'urgency' }])

    await set('editor-param-value-prompt', 'Status [@status@]')

    expect(seen.at(-1)).toEqual([
      { name: 'prompt', value: 'Status [@status@]' },
      { name: 'responseFields', value: 'urgency' },
    ])
  })
})
