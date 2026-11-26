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
import { mountWith, stubApi, type Harness } from '../../checklist/__tests__/support'
import ChecklistItemTest from '../ChecklistItemTest.vue'
import FormValidatorTest from '../FormValidatorTest.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

function type(id: string, value: string): void {
  const input = harness!.byTestId(id) as HTMLInputElement | HTMLSelectElement

  input.value = value
  input.dispatchEvent(new Event(input instanceof HTMLSelectElement ? 'change' : 'input'))
}

describe('FormValidatorTest', () => {
  it('starts with a row named for the field the validator checks and shows the verdict it gets', async () => {
    stub = stubApi([
      [
        'POST',
        /\/api\/CaseWorkflowFormValidator\/Test$/,
        () => ({
          status: 200,
          body: {
            passed: false,
            code: 'compare',
            message: 'The last precedes the first.',
            milliseconds: 2,
          },
        }),
      ],
    ])
    harness = await mountWith(FormValidatorTest, { validatorId: 12, fieldName: 'last' })

    expect((harness.byTestId('validator-test-name-0') as HTMLInputElement).value).toBe('last')

    type('validator-test-value-0', '2024-03-03')
    ;(harness.byTestId('validator-test-run') as HTMLElement).click()
    await harness.settle()

    expect(stub.calls.at(-1)!.body).toEqual({ id: 12, caseId: 0, values: { last: '2024-03-03' } })
    expect(harness.byTestId('case-test-outcome')!.textContent).toContain('Failed')
    expect(harness.byTestId('case-test-code')!.textContent).toContain('compare')
    expect(harness.byTestId('case-test-message')!.textContent).toContain(
      'The last precedes the first.',
    )
  })

  it('adds a row for another value the rule reads', async () => {
    stub = stubApi([])
    harness = await mountWith(FormValidatorTest, { validatorId: 12, fieldName: 'last' })

    ;(harness.byTestId('validator-test-add') as HTMLElement).click()
    await harness.settle()

    expect(harness.byTestId('validator-test-name-1')).not.toBeNull()
  })
})

describe('ChecklistItemTest', () => {
  it('tries the chosen condition against the case and shows a pass', async () => {
    stub = stubApi([
      [
        'POST',
        /\/api\/CaseWorkflowChecklistItem\/Test$/,
        () => ({ status: 200, body: { passed: true, code: null, message: null, milliseconds: 4 } }),
      ],
    ])
    harness = await mountWith(ChecklistItemTest, { itemId: 3 })

    type('item-test-condition', '2')
    type('item-test-case', '1234')
    ;(harness.byTestId('item-test-run') as HTMLElement).click()
    await harness.settle()

    expect(stub.calls.at(-1)!.body).toEqual({ id: 3, conditionId: 2, caseId: 1234 })
    expect(harness.byTestId('case-test-outcome')!.textContent).toContain('Passed')
  })
})
