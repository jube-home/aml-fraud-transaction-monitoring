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
import { mountWith, stubApi, type Harness } from '../checklist/__tests__/support'
import CasesList from '../CasesList.vue'
import { useConfirmStore } from '../../stores/confirm'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  document.body.innerHTML = ''
})

async function mount(reply: { status: number; body?: unknown }) {
  const open = vi.fn()

  api = stubApi([
    ['GET', /\/api\/Me/, () => ({ status: 200, body: { permissions: [1] } })],
    [
      'GET',
      /\/api\/CaseSearch\/Workflows/,
      () => ({
        status: 200,
        body: [{ guid: 'w1', name: 'Fraud', modelName: 'Cards', modelGuid: 'm1' }],
      }),
    ],
    [
      'GET',
      /\/api\/CaseWorkflowStatus\/ByCasesWorkflowGuidActiveOnly\/w1/,
      () => ({
        status: 200,
        body: [
          { guid: 's1', name: 'First' },
          { guid: 's2', name: 'Second' },
        ],
      }),
    ],
    [
      'GET',
      /\/api\/GetEntityAnalysisPotentialMultiPartStringNames\/m1/,
      () => ({ status: 200, body: ['AccountId', 'IP'] }),
    ],
    ['POST', /\/api\/Case\/CreateFromCaseKeyValue/, () => reply],
  ])

  harness = await mountWith(CasesList, {
    workflow: 'w1',
    page: { total: 0, rows: [], columns: [], filterSorted: false },
    sort: 1,
    editable: false,
    exporting: false,
    onOpen: open,
  })

  return { open }
}

async function settleAll(): Promise<void> {
  for (let turn = 0; turn < 4; turn++) await harness!.settle()
}

async function openPanel(): Promise<void> {
  harness!.byTestId('cases-create')!.click()
  await settleAll()
}

async function choose(id: string, value: string, event: string): Promise<void> {
  const control = harness!.byTestId(id) as HTMLInputElement

  control.value = value
  control.dispatchEvent(new Event(event, { bubbles: true }))
  await harness!.settle()
}

const submit = () => harness!.byTestId('case-create-submit') as HTMLButtonElement

describe('Creating a case from the cases list', () => {
  it('offers the statuses and keys, and opens the new case', async () => {
    const { open } = await mount({ status: 200, body: { id: 77 } })

    expect(harness!.byTestId('case-create')).toBeNull()
    await openPanel()

    expect((harness!.byTestId('case-create-status') as HTMLSelectElement).value).toBe('s1')
    expect(submit().disabled).toBe(true)

    await choose('case-create-key', 'AccountId', 'change')
    expect(submit().disabled).toBe(true)
    await choose('case-create-value', 'Test1', 'input')
    expect(submit().disabled).toBe(false)

    submit().click()
    await settleAll()

    expect(api!.calls.find((call) => call.method === 'POST')?.body).toEqual({
      caseWorkflowGuid: 'w1',
      caseWorkflowStatusGuid: 's1',
      caseKey: 'AccountId',
      caseKeyValue: 'Test1',
    })
    expect(open).toHaveBeenCalledWith(77)
  })

  it.each([
    [{ status: 409, body: 'A case already exists.' }, 'A case already exists.'],
    [{ status: 404, body: 'No transaction found.' }, 'No transaction found.'],
    [
      { status: 400, body: { errors: [{ propertyName: 'CaseKey', errorMessage: 'Key needed.' }] } },
      'Key needed.',
    ],
    [{ status: 403 }, 'You do not have permission'],
    [{ status: 500 }, 'The case could not be created.'],
  ])('says why creation was refused', async (reply, message) => {
    const { open } = await mount(reply)

    await openPanel()
    await choose('case-create-key', 'AccountId', 'change')
    await choose('case-create-value', 'Test1', 'input')
    submit().click()
    await settleAll()

    expect(harness!.byTestId('case-create-error')?.textContent).toContain(message)
    expect(open).not.toHaveBeenCalled()
  })

  it('asks before collapsing or cancelling a typed new case', async () => {
    await mount({ status: 200, body: { id: 77 } })
    const confirm = useConfirmStore(harness!.pinia)

    await openPanel()
    await choose('case-create-value', 'Test1', 'input')

    for (const control of ['cases-create', 'case-create-cancel']) {
      harness!.byTestId(control)!.click()
      await settleAll()

      expect(confirm.request).toBeDefined()
      confirm.answer(false)
      await settleAll()
      expect(harness!.byTestId('case-create')).not.toBeNull()
    }

    harness!.byTestId('case-create-cancel')!.click()
    await settleAll()
    confirm.answer(true)
    await settleAll()

    expect(harness!.byTestId('case-create')).toBeNull()
  })
})
