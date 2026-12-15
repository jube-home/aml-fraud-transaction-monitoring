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
import ModelApprovalRequirements from '../ModelApprovalRequirements.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

const form = { area: 'EntityAnalysisModel', endpoint: '/api/EntityAnalysisModel' }
const props = { modelId: 41, form }

const stored = (approvalRequirements: object[] | null) => ({
  id: 41,
  name: 'Fraud',
  guid: '0a000000-0000-4000-8000-000000000041',
  active: true,
  version: 3,
  approvalRequirements,
})

function server(
  approvalRequirements: object[] | null,
  put: () => { status: number; body?: unknown } = () => ({ status: 200, body: stored([]) }),
) {
  api = stubApi([
    [
      'GET',
      /^\/api\/EntityAnalysisModel\/41$/,
      () => ({ status: 200, body: stored(approvalRequirements) }),
    ],
    ['PUT', /^\/api\/EntityAnalysisModel$/, put],
  ])
}

function input(id: string): HTMLInputElement {
  return harness!.byTestId(id) as HTMLInputElement
}

async function toggle(kind: number, checked: boolean): Promise<void> {
  const box = input(`approval-requirement-own-${kind}`)

  box.checked = checked
  box.dispatchEvent(new Event('change'))
  await harness!.settle()
}

async function type(kind: number, text: string): Promise<void> {
  const box = input(`approval-requirement-number-${kind}`)

  box.value = text
  box.dispatchEvent(new Event('input'))
  await harness!.settle()
}

const puts = () => api!.calls.filter((call) => call.method === 'PUT')

describe('ModelApprovalRequirements', () => {
  it('draws a named row for every kind of record', async () => {
    server([])
    harness = await mountWith(ModelApprovalRequirements, props)

    expect(
      harness.root.querySelectorAll('[data-testid^="approval-requirement-row-"]'),
    ).toHaveLength(25)
    expect(harness.byTestId('approval-requirement-row-16')!.textContent).toContain(
      'Activation rule',
    )
    expect(harness.byTestId('approval-requirement-row-18')!.textContent).toContain(
      'Analytics instance',
    )
    expect(harness.byTestId('approval-requirement-row-16')!.textContent).not.toContain('16')
  })

  it('says a change to the numbers waits for the approval of the model', async () => {
    server([])
    harness = await mountWith(ModelApprovalRequirements, props)

    expect(harness.root.querySelector('h2')!.textContent).toContain('Approvals required')
    expect(harness.byTestId('field-help-text')!.textContent).toContain(
      'only takes force once that version of the model is approved',
    )
  })

  it('shows the number a model sets and the installation default for the rest', async () => {
    server([
      { entityApprovalKindId: 16, requiredApprovals: 2 },
      { entityApprovalKindId: 22, requiredApprovals: 0 },
    ])
    harness = await mountWith(ModelApprovalRequirements, props)

    expect(input('approval-requirement-own-16').checked).toBe(true)
    expect(input('approval-requirement-number-16').value).toBe('2')
    expect(harness.byTestId('approval-requirement-none-16')).toBeNull()
    expect(harness.byTestId('approval-requirement-none-22')!.textContent).toContain(
      'Approved as saved',
    )
    expect(input('approval-requirement-own-9').checked).toBe(false)
    expect(harness.byTestId('approval-requirement-number-9')).toBeNull()
    expect(harness.byTestId('approval-requirement-default-9')!.textContent).toContain(
      'Installation default',
    )
    expect(input('approval-requirements-save').disabled).toBe(true)
  })

  it('treats a model with no list as every kind at the installation default', async () => {
    server(null)
    harness = await mountWith(ModelApprovalRequirements, props)

    expect(
      harness.root.querySelectorAll('[data-testid^="approval-requirement-default-"]'),
    ).toHaveLength(25)
  })

  it('starts an own number at one and bounds the control from 0 to 10', async () => {
    server([])
    harness = await mountWith(ModelApprovalRequirements, props, ['dirty'])

    await toggle(9, true)

    expect(input('approval-requirement-number-9').value).toBe('1')
    expect(input('approval-requirement-number-9').min).toBe('0')
    expect(input('approval-requirement-number-9').max).toBe('10')
    expect(input('approval-requirements-save').disabled).toBe(false)
    expect(harness.mounted.emitted.dirty).toEqual([[true]])
  })

  it.each(['11', '-1', '1.5', ''])('refuses %s as a number and does not save it', async (text) => {
    server([{ entityApprovalKindId: 9, requiredApprovals: 2 }])
    harness = await mountWith(ModelApprovalRequirements, props)

    await type(9, text)

    expect(harness.byTestId('approval-requirement-range-9')!.textContent).toContain(
      'whole number from 0 to 10',
    )
    expect(input('approval-requirements-save').disabled).toBe(true)

    harness.byTestId('approval-requirements-save')!.click()
    await harness.settle()

    expect(puts()).toHaveLength(0)
  })

  it.each(['0', '10'])('takes %s as a number', async (text) => {
    server([{ entityApprovalKindId: 9, requiredApprovals: 2 }])
    harness = await mountWith(ModelApprovalRequirements, props)

    await type(9, text)

    expect(harness.byTestId('approval-requirement-range-9')).toBeNull()
    expect(input('approval-requirements-save').disabled).toBe(false)
  })

  it('saves the whole list on the model as it was read, every other field unchanged', async () => {
    server([
      { entityApprovalKindId: 16, requiredApprovals: 2 },
      { entityApprovalKindId: 22, requiredApprovals: 0 },
    ])
    harness = await mountWith(ModelApprovalRequirements, props)

    await toggle(9, true)
    await type(9, '3')
    await type(16, '4')

    harness.byTestId('approval-requirements-save')!.click()
    await harness.settle()

    expect(puts()).toHaveLength(1)
    expect(puts()[0]!.path).toBe('/api/EntityAnalysisModel')
    expect(puts()[0]!.body).toEqual({
      ...stored(null),
      approvalRequirements: [
        { entityApprovalKindId: 9, requiredApprovals: 3 },
        { entityApprovalKindId: 16, requiredApprovals: 4 },
        { entityApprovalKindId: 22, requiredApprovals: 0 },
      ],
    })
  })

  it('reads the model again before it saves', async () => {
    server([{ entityApprovalKindId: 16, requiredApprovals: 2 }])
    harness = await mountWith(ModelApprovalRequirements, props)

    await type(16, '3')

    const before = api!.calls.length

    harness.byTestId('approval-requirements-save')!.click()
    await harness.settle()

    expect(api!.calls.slice(before, before + 2).map((call) => call.method)).toEqual(['GET', 'PUT'])
  })

  it('sends an empty list when every kind is left at the installation default', async () => {
    server([{ entityApprovalKindId: 16, requiredApprovals: 2 }])
    harness = await mountWith(ModelApprovalRequirements, props)

    await toggle(16, false)

    harness.byTestId('approval-requirements-save')!.click()
    await harness.settle()

    expect((puts()[0]!.body as { approvalRequirements: unknown }).approvalRequirements).toEqual([])
  })

  it('refreshes the model, the approvals and the pending counts after a save', async () => {
    server([{ entityApprovalKindId: 16, requiredApprovals: 2 }])
    harness = await mountWith(ModelApprovalRequirements, props)

    const invalidated: unknown[] = []
    const invalidate = harness.client.invalidateQueries.bind(harness.client)

    harness.client.invalidateQueries = ((filters: { queryKey: unknown }) => {
      invalidated.push(filters.queryKey)

      return invalidate(filters as never)
    }) as never

    await type(16, '3')
    harness.byTestId('approval-requirements-save')!.click()
    await harness.settle()

    expect(invalidated).toEqual([
      ['service', 'EntityAnalysisModel'],
      ['approval'],
      ['integrity', 'pending'],
    ])
    expect(harness.byTestId('approval-requirements-problem')).toBeNull()
  })

  it('shows the reasons the server gives when it refuses the numbers', async () => {
    const reason =
      'The number of approvals for Activation rule cannot be lowered while 2 change(s) of that kind are awaiting approval on this model. Approve or reject them first.'

    server([{ entityApprovalKindId: 16, requiredApprovals: 2 }], () => ({
      status: 400,
      body: {
        errors: [
          {
            propertyName: 'ApprovalRequirements',
            errorMessage: reason,
            errorCode: 'ApprovalRequirementLoweredWhilePending',
          },
        ],
      },
    }))
    harness = await mountWith(ModelApprovalRequirements, props)

    await type(16, '1')
    harness.byTestId('approval-requirements-save')!.click()
    await harness.settle()

    expect(harness.byTestId('approval-requirements-problem')!.textContent).toContain(reason)
    expect(input('approval-requirement-number-16').value).toBe('1')
  })

  it('puts the numbers back as they were read on discard', async () => {
    server([{ entityApprovalKindId: 16, requiredApprovals: 2 }])
    harness = await mountWith(ModelApprovalRequirements, props)

    await type(16, '7')
    await toggle(9, true)
    harness.byTestId('approval-requirements-discard')!.click()
    await harness.settle()

    expect(input('approval-requirement-number-16').value).toBe('2')
    expect(harness.byTestId('approval-requirement-number-9')).toBeNull()
    expect(harness.byTestId('approval-requirements-dirty')).toBeNull()
  })

  it('says so when the model cannot be read', async () => {
    api = stubApi([['GET', /^\/api\/EntityAnalysisModel\/41$/, () => ({ status: 500 })]])
    harness = await mountWith(ModelApprovalRequirements, props)

    expect(harness.byTestId('approval-requirements-failed')!.textContent).toContain(
      'could not be loaded',
    )
  })
})
