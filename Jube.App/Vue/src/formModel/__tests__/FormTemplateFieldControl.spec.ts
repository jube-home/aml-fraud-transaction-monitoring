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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import FormTemplateFieldControl from '../FormTemplateFieldControl.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(name: string, values: Record<string, unknown>) {
  stub = stubApi([
    [
      'GET',
      /\/api\/CaseWorkflowForm$/,
      () => ({
        status: 200,
        body: [
          { guid: 'abc', caseWorkflowId: 4, html: '<input name="Amount"><select name="Note">' },
        ],
      }),
    ],
  ])
  harness = await mountWith(FormTemplateFieldControl, {
    field: { name, placeholder: null },
    values: { caseWorkflowFormGuid: 'abc', ...values },
  })
  await harness.settle()

  return harness.byTestId(`field-${name}`) as HTMLSelectElement
}

describe('FormTemplateFieldControl', () => {
  it('offers the fields of the template and selects the held one whatever its case', async () => {
    const control = await mount('fieldName', { fieldName: 'amount' })

    expect(control.tagName).toBe('SELECT')
    expect(control.value).toBe('Amount')
    expect([...control.options].map((option) => option.value)).toEqual(['', 'Amount', 'Note'])
  })

  it('keeps a held name that the template no longer has', async () => {
    const control = await mount('fieldName', { fieldName: 'gone' })

    expect(control.value).toBe('gone')
  })

  it('is a text box for an argument that does not name a field', async () => {
    const control = await mount('argument1', { kindId: 3, argument1: '10' })

    expect(control.tagName).toBe('INPUT')
  })
})
