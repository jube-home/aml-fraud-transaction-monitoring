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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import type { FormModel } from '../../formModel/types'
import SchemaList from '../SchemaList.vue'

vi.mock('../DataGrid.vue', async () => {
  const { defineComponent, h } = await import('vue')

  interface Shown {
    field: string
    format?: (value: unknown) => string
  }

  return {
    default: defineComponent({
      props: {
        columns: { type: Array, default: () => [] },
        rows: { type: Array, default: () => [] },
      },
      setup: (props) => () =>
        h(
          'div',
          (props.rows as Record<string, unknown>[]).map((row) =>
            h(
              'p',
              { 'data-testid': 'cell' },
              (props.columns as Shown[]).map((column) =>
                column.format ? column.format(row[column.field]) : String(row[column.field] ?? ''),
              ),
            ),
          ),
        ),
    }),
  }
})

function reprocessingInstances(): FormModel {
  return {
    area: 'EntityAnalysisModelReprocessingRuleInstance',
    endpoint: '/api/EntityAnalysisModelReprocessingRuleInstance',
    operations: ['list', 'read'],
    keys: { id: 'id', naturalKey: null, parent: 'entityAnalysisModelReprocessingRuleId' },
    lockFields: [],
    groups: [],
    fields: [
      {
        name: 'statusId',
        label: 'Status',
        type: 'integer',
        options: [
          { key: 'ReprocessingInstanceStatus.NotAllocated', value: 0, label: 'Not Allocated' },
          { key: 'ReprocessingInstanceStatus.Completed', value: 4, label: 'Completed' },
          { key: 'ReprocessingInstanceStatus.Failed', value: 5, label: 'Failed' },
        ],
        group: '',
        order: 10,
        visibleWhen: [],
        enabledWhen: [],
      },
    ],
    listColumns: [{ field: 'statusId', title: 'Status', order: 10 }],
    children: [],
  } as unknown as FormModel
}

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('SchemaList', () => {
  it('shows the name of a choice and not its number', async () => {
    harness = await mountWith(SchemaList, {
      model: reprocessingInstances(),
      rows: [
        { id: 1, statusId: 5 },
        { id: 2, statusId: 4 },
        { id: 3, statusId: 0 },
      ],
      canOpen: true,
    })
    await harness.settle()

    expect(
      [...document.querySelectorAll('[data-testid="cell"]')].map((cell) => cell.textContent),
    ).toEqual(['Failed', 'Completed', 'Not Allocated'])
  })
})
