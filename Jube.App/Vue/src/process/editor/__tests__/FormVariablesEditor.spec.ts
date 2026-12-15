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
import { maximumFormVariables } from '../outcomes'
import FormVariablesEditor from '../FormVariablesEditor.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

const base = { fields: ['amount', 'name'], prefix: 'fv', listId: 'fv-fields' }
const variables = [
  { variable: 'amount', field: 'amount' },
  { variable: 'who', field: 'name' },
]

function edit(testid: string, value: string): void {
  const input = harness!.byTestId(testid) as HTMLInputElement

  input.value = value
  input.dispatchEvent(new Event('change', { bubbles: true }))
}

describe('FormVariablesEditor', () => {
  it('has a row of variable name and form field for each variable', async () => {
    harness = await mountWith(FormVariablesEditor, { ...base, variables })

    expect((harness.byTestId('fv-name-0') as HTMLInputElement).value).toBe('amount')
    expect((harness.byTestId('fv-field-1') as HTMLInputElement).value).toBe('name')
  })

  it('suggests the fields of the form through a list', async () => {
    harness = await mountWith(FormVariablesEditor, { ...base, variables })

    expect(
      [...harness.root.querySelectorAll('datalist option')].map((option) =>
        option.getAttribute('value'),
      ),
    ).toEqual(['amount', 'name'])
    expect(harness.byTestId('fv-field-0')!.getAttribute('list')).toBe('fv-fields')
  })

  it('adds an empty variable', async () => {
    harness = await mountWith(FormVariablesEditor, { ...base, variables }, ['change'])

    harness.byTestId('fv-add')!.click()

    expect(harness.mounted.emitted.change).toEqual([[[...variables, { variable: '', field: '' }]]])
  })

  it('stops adding at the maximum', async () => {
    harness = await mountWith(FormVariablesEditor, {
      ...base,
      variables: Array.from({ length: maximumFormVariables }, (_, index) => ({
        variable: `v${index}`,
        field: 'amount',
      })),
    })

    expect((harness.byTestId('fv-add') as HTMLButtonElement).disabled).toBe(true)
  })

  it('removes the variable in the row whose remove button is pressed', async () => {
    harness = await mountWith(FormVariablesEditor, { ...base, variables }, ['change'])

    harness.byTestId('fv-remove-0')!.click()

    expect(harness.mounted.emitted.change).toEqual([[[{ variable: 'who', field: 'name' }]]])
  })

  it('changes only the name or only the field of the row that was edited', async () => {
    harness = await mountWith(FormVariablesEditor, { ...base, variables }, ['change'])

    edit('fv-name-1', 'person')
    edit('fv-field-0', 'amount')

    expect(harness.mounted.emitted.change).toEqual([
      [[variables[0], { variable: 'person', field: 'name' }]],
      [[{ variable: 'amount', field: 'amount' }, variables[1]]],
    ])
  })

  it('says what is wrong with a variable name or a duplicate', async () => {
    harness = await mountWith(FormVariablesEditor, {
      ...base,
      variables: [
        { variable: '1bad', field: 'amount' },
        { variable: 'a', field: 'amount' },
        { variable: 'a', field: 'amount' },
      ],
    })

    const alerts = [...harness.root.querySelectorAll('[role="alert"]')].map((alert) =>
      alert.textContent!.trim(),
    )

    expect(alerts).toHaveLength(2)
    expect(alerts[0]).toContain('starts with a letter')
    expect(alerts[1]).toContain('Another row already uses this variable.')
  })
})
