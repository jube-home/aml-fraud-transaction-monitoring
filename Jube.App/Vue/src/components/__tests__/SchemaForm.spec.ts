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
    { path: 'Process', label: 'Process', order: 10, collapsed: false, widget: '' },
    { path: 'Start', label: 'Start', order: 20, collapsed: false, widget: '' },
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

let harness: Harness | undefined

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
})
