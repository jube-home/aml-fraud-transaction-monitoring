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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { FormModel } from '../../formModel/types'
import SchemaForm from '../SchemaForm.vue'

const field = (name: string, group: string, visibleWhen: unknown[] = []) => ({
  name,
  label: name,
  type: 'string',
  options: [],
  group,
  order: 10,
  visibleWhen,
  requiredWhen: [],
  enabledWhen: [],
  otherOptions: [],
  widget: '',
  span: 1,
})

const model = {
  area: 'ProcessBinding',
  endpoint: '/api/ProcessBinding',
  operations: ['list', 'read'],
  keys: { id: 'id', naturalKey: 'name', parent: 'parentId' },
  lockFields: [],
  groups: [
    { path: 'Process', label: 'Process', order: 10, widget: '' },
    { path: 'Start', label: 'Start', order: 20, widget: '' },
  ],
  fields: [
    field('definition', 'Process'),
    field('completionPolicyId', 'Start', [
      { property: 'decisionKindId', op: 'equals', values: [0], matchMode: 'all' },
    ]),
  ],
  listColumns: [],
  children: [],
  editors: [],
} as unknown as FormModel

const get = vi.hoisted(() => vi.fn())
const put = vi.hoisted(() => vi.fn())

vi.mock('../../preferences/api', async (original) => ({
  ...(await original<typeof import('../../preferences/api')>()),
  preferenceApi: { get, put },
}))

let harness: Harness | undefined

beforeEach(() => {
  get.mockReset().mockResolvedValue(null)
  put.mockReset().mockResolvedValue({})
})

const group = (path: string) => harness!.byTestId(`group-${path}`) as HTMLDetailsElement

async function render(errors: Record<string, string[]> = {}) {
  harness = await mountWith(SchemaForm, { model, values: { decisionKindId: 0 }, errors })
  await harness.settle()
}

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('SchemaForm', () => {
  it('leaves out a group none of whose fields apply to the record', async () => {
    harness = await mountWith(SchemaForm, { model, values: { decisionKindId: 9 }, errors: {} })

    expect(harness.byTestId('group-Process')).not.toBeNull()
    expect(harness.byTestId('group-Start')).toBeNull()
  })

  it('shows the group again once one of its fields applies', async () => {
    harness = await mountWith(SchemaForm, { model, values: { decisionKindId: 0 }, errors: {} })

    expect(harness.byTestId('group-Start')).not.toBeNull()
  })

  it('shows every group open to a user who has collapsed none, Audit included', async () => {
    await render()

    expect(group('Process').open).toBe(true)
    expect(group('Start').open).toBe(true)
  })

  it('keeps closed the group the user collapsed on this form', async () => {
    get.mockResolvedValue({
      key: 'collapsedCards',
      json: JSON.stringify(['form:ProcessBinding:Start']),
    })
    await render()

    await vi.waitFor(() => expect(group('Start').open).toBe(false))
    expect(group('Process').open).toBe(true)
  })

  it('remembers a collapse under the form and the group', async () => {
    await render()

    group('Start').open = false
    group('Start').dispatchEvent(new Event('toggle'))

    await vi.waitFor(() =>
      expect(put).toHaveBeenCalledWith('collapsedCards', '["form:ProcessBinding:Start"]'),
    )
  })

  it('opens a collapsed group holding a validation error', async () => {
    get.mockResolvedValue({
      key: 'collapsedCards',
      json: JSON.stringify(['form:ProcessBinding:Process']),
    })
    await render({ definition: ['Required'] })

    expect(group('Process').open).toBe(true)
  })
})
