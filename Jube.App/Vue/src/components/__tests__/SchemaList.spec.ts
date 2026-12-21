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
    draw?: (row: object) => Element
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
                column.draw
                  ? h('span', {
                      'data-testid': `drawn-${column.field}`,
                      ref: (element) =>
                        (element as Element | null)?.replaceChildren(column.draw!(row)),
                    })
                  : column.format
                    ? column.format(row[column.field])
                    : String(row[column.field] ?? ''),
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
        otherOptions: [],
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

  it('names a stored choice that the field does not offer', async () => {
    const model = reprocessingInstances()
    model.fields[0]!.otherOptions = [{ value: 9, label: 'Held' }]

    harness = await mountWith(SchemaList, { model, rows: [{ id: 1, statusId: 9 }], canOpen: true })
    await harness.settle()

    expect(
      [...document.querySelectorAll('[data-testid="cell"]')].map((cell) => cell.textContent),
    ).toEqual(['Held'])
  })
})

function lists(): FormModel {
  return {
    area: 'EntityAnalysisModelList',
    endpoint: '/api/EntityAnalysisModelList',
    operations: ['list', 'read'],
    keys: { id: 'id', naturalKey: 'name', parent: 'entityAnalysisModelId' },
    approval: { kind: 2, historyRoute: '/api/EntityAnalysisModelListVersionHistory' },
    lockFields: [],
    groups: [],
    fields: [],
    listColumns: [{ field: 'name', title: 'Name', order: 10 }],
    children: [],
  } as unknown as FormModel
}

function pills(): string[][] {
  return [...document.querySelectorAll('[data-testid="drawn-awaitingApproval"]')].map((cell) =>
    [...cell.querySelectorAll('[data-testid="row-awaiting"]')].map((pill) => pill.textContent),
  )
}

describe('SchemaList awaiting approval', () => {
  const rows = [
    { id: 4, name: 'Countries' },
    { id: 5, name: 'Merchants' },
    { id: 6, name: 'Devices' },
    { id: 7, name: 'Emails' },
  ]

  const awaiting = new Map([
    [4, { own: true, deletion: false, values: 1 }],
    [5, { own: true, deletion: true, values: 0 }],
    [6, { own: false, deletion: false, values: 2 }],
  ])

  it('marks each row that awaits approval and opens the record from the pill', async () => {
    harness = await mountWith(SchemaList, { model: lists(), rows, canOpen: true, awaiting }, [
      'open',
    ])
    await harness.settle()

    expect(pills()).toEqual([
      ['Awaiting approval', 'Values awaiting: 1'],
      ['Deletion awaiting approval'],
      ['Values awaiting: 2'],
      [],
    ])

    document.querySelectorAll<HTMLElement>('button[data-testid="row-awaiting"]')[2]!.click()

    expect(harness.mounted.emitted.open).toEqual([[5]])
  })

  it('draws the pill without a button for a user who may not open the record', async () => {
    harness = await mountWith(SchemaList, { model: lists(), rows, canOpen: false, awaiting })
    await harness.settle()

    expect(pills()[1]).toEqual(['Deletion awaiting approval'])
    expect(document.querySelector('button[data-testid="row-awaiting"]')).toBeNull()
  })

  it('has no approval column where the entries awaiting are not known', async () => {
    harness = await mountWith(SchemaList, { model: lists(), rows, canOpen: true })
    await harness.settle()

    expect(document.querySelector('[data-testid="drawn-awaitingApproval"]')).toBeNull()
  })
})
