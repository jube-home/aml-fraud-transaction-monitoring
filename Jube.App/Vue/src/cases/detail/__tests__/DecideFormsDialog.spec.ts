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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { defineComponent, h } from 'vue'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../checklist/__tests__/support'
import DecideFormsDialog from '../DecideFormsDialog.vue'
import type { CaseDetail } from '../types'

vi.mock('../../../datasource/TemplateForm.vue', () => ({
  default: defineComponent({ setup: () => () => h('div') }),
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('DecideFormsDialog', () => {
  it('keeps submit last in the footer and shows a refusal in the lightbox', async () => {
    stub = stubApi([
      [
        'POST',
        /\/CaseWorkflowDisplayExecution\/Form$/,
        () => ({ status: 200, body: { html: '', visibleFields: [], fields: [] } }),
      ],
      [
        'POST',
        /^\/api\/CaseWorkflowFormEntry$/,
        () => ({ status: 409, body: { message: 'The form is withdrawn.' } }),
      ],
    ])
    harness = await mountWith(
      DecideFormsDialog,
      {
        open: true,
        detail: { id: 9041 } as CaseDetail,
        formId: 4,
        forms: [
          { id: 4, name: 'Contact' },
          { id: 5, name: 'Escalation' },
        ],
      },
      ['close', 'choose'],
    )
    await harness.settle()

    const submit = harness.byTestId('case-form-submit') as HTMLButtonElement

    expect([...submit.closest('footer')!.querySelectorAll('button')].at(-1)).toBe(submit)

    submit.click()
    await harness.settle()

    expect(harness.byTestId('case-forms-dialog')!.textContent).toContain('The form is withdrawn.')
    expect(harness.mounted.emitted.close).toBeUndefined()
  })

  it('has the choice as its first field and reports the form chosen', async () => {
    stub = stubApi([
      [
        'POST',
        /\/CaseWorkflowDisplayExecution\/Form$/,
        () => ({ status: 200, body: { html: '', visibleFields: [], fields: [] } }),
      ],
    ])
    harness = await mountWith(
      DecideFormsDialog,
      {
        open: true,
        detail: { id: 9041 } as CaseDetail,
        formId: 0,
        forms: [
          { id: 4, name: 'Contact' },
          { id: 5, name: 'Escalation' },
        ],
      },
      ['close', 'choose'],
    )
    await harness.settle()

    const choice = harness.byTestId('case-form-choice') as HTMLSelectElement

    expect(harness.byTestId('case-forms-dialog')!.querySelector('select, input, textarea')).toBe(
      choice,
    )
    expect(harness.byTestId('case-form')).toBeNull()
    expect((harness.byTestId('case-form-submit') as HTMLButtonElement).disabled).toBe(true)
    expect(stub.calls.filter((call) => call.path.endsWith('/Form'))).toHaveLength(0)

    choice.value = '5'
    choice.dispatchEvent(new Event('change', { bubbles: true }))
    await harness.settle()

    expect(harness.mounted.emitted.choose).toEqual([[5]])
  })
})
