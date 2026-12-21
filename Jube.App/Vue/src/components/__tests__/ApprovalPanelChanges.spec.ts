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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import type { FormModel } from '../../formModel/types'
import ApprovalPanel from '../ApprovalPanel.vue'

vi.mock('../DataGrid.vue', async () => {
  const { defineComponent, h } = await import('vue')

  return {
    default: defineComponent({
      props: {
        rows: { type: Array, default: () => [] },
        rowKey: { type: String, default: 'id' },
        columns: { type: Array, default: () => [] },
        label: { type: String, default: '' },
        rowTestId: { type: Function, default: undefined },
      },
      setup:
        (props, { slots }) =>
        () =>
          h(
            'div',
            { 'data-testid': 'grid-stub', 'aria-label': props.label },
            (props.rows as Record<string, unknown>[]).map((row) =>
              props.rowTestId
                ? h(
                    'div',
                    { 'data-testid': (props.rowTestId as (row: object) => string)(row) },
                    (props.columns as { draw?: (row: object) => Element }[])
                      .map((column) => column.draw?.(row).textContent)
                      .join(' '),
                  )
                : h(
                    'div',
                    { 'data-testid': `row-${String(row.version)}` },
                    slots.summary?.({ row }),
                  ),
            ),
          ),
    }),
  }
})

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
})

const model = {
  area: 'Rule',
  endpoint: '/api/Rule',
  approval: { kind: 3, historyRoute: '/api/RuleVersionHistory' },
  keys: { id: 'id', parent: 'parentId', naturalKey: 'name' },
  groups: [],
  lockFields: [],
  listColumns: [],
  children: [],
  editors: [],
  fields: [
    {
      name: 'name',
      label: 'Name',
      type: 'string',
      options: [],
      group: '',
      order: 1,
      visibleWhen: [],
      enabledWhen: [],
      otherOptions: [],
    },
  ],
} as unknown as FormModel

const pending = {
  kind: 3,
  entityId: 7,
  name: 'Rule',
  currentVersion: 2,
  effectiveVersion: 1,
  deleted: false,
  pending: true,
  rejected: false,
  makerUser: 'maker',
  approvalsRecorded: 0,
  approvalsRequired: 1,
  canApprove: true,
}

async function mount(
  status: object,
  extra: StubRoute[] = [],
  history: object[] = [],
): Promise<Harness> {
  stub = stubApi([
    ['GET', /^\/api\/EntityApproval\/Status/, () => ({ status: 200, body: status })],
    ['GET', /^\/api\/EntityApproval\/History/, () => ({ status: 200, body: history })],
    [
      'GET',
      /^\/api\/RuleVersionHistory\/ByParent\/7$/,
      () => ({
        status: 200,
        body: [
          { Id: 10, Version: 1, Name: 'Old', CreatedUser: 'maker', CreatedDate: '2026-10-19' },
        ],
      }),
    ],
    ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [model] })],
    [
      'GET',
      /^\/api\/EntityApproval\/Changes/,
      () => ({
        status: 200,
        body: {
          outcome: 'Changed',
          against: 1,
          changes: [{ field: 'Name', before: 'Old', after: 'New', status: 'Changed', lines: [] }],
        },
      }),
    ],
    ...extra,
  ])

  return mountWith(ApprovalPanel, {
    endpoint: '/api/Rule',
    approval: model.approval,
    entityId: 7,
  })
}

describe('ApprovalPanel as one expandable history', () => {
  it('lists the superseded versions in the history and drops the separate table and Compare', async () => {
    harness = await mount(pending)

    expect(harness.byTestId('row-1')).not.toBeNull()
    expect(harness.byTestId('row-2')).not.toBeNull()
    expect(harness.root.textContent).not.toContain('Superseded versions')
    expect(harness.root.querySelector('[aria-label="Superseded versions"]')).toBeNull()
    expect(
      [...harness.root.querySelectorAll('button')].some(
        (button) => button.textContent === 'Compare',
      ),
    ).toBe(false)
  })

  it('puts the decision card and what changed in the awaiting row, and only what changed in an older one', async () => {
    harness = await mount(pending)

    expect(
      harness.byTestId('row-2')!.querySelector('[data-testid="approval-note-2"]'),
    ).not.toBeNull()
    expect(
      harness.byTestId('row-2')!.querySelector('[data-testid="approval-changes-2"]'),
    ).not.toBeNull()
    expect(harness.byTestId('row-1')!.querySelector('[data-testid="approval-note-1"]')).toBeNull()
    expect(
      harness.byTestId('row-1')!.querySelector('[data-testid="approval-changes-1"]'),
    ).not.toBeNull()
    expect(harness.byTestId('approval-change-name')!.textContent).toContain('Old')
  })

  it('approves the current version with the typed note', async () => {
    harness = await mount(pending, [
      ['POST', /\/api\/EntityApproval\/Approve$/, () => ({ status: 204 })],
    ])

    const note = harness.byTestId('approval-note-2') as HTMLInputElement

    note.value = 'Checked'
    note.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    harness.byTestId('approval-approve-2')!.click()
    await harness.settle()

    expect(stub!.calls.find((call) => call.path === '/api/EntityApproval/Approve')?.body).toEqual({
      kind: 3,
      entityId: 7,
      version: 2,
      note: 'Checked',
    })
  })

  it('offers no decision to a user who cannot approve, but still explains the change', async () => {
    harness = await mount({ ...pending, canApprove: false })

    expect(harness.byTestId('approval-approve-2')).toBeNull()
    expect(harness.byTestId('approval-changes-2')).not.toBeNull()
  })

  it('offers resubmit and retract with a return note on a rejected current version', async () => {
    const rejection = {
      entityVersion: 2,
      state: 'Rejected',
      note: 'No',
      createdUser: 'checker',
      createdDate: '2026-10-21',
      returnedNote: null,
      returnKindId: null,
    }

    harness = await mount(
      { ...pending, pending: false, rejected: true, canApprove: false },
      [['POST', /\/api\/Rule\/7\/Resubmit$/, () => ({ status: 204 })]],
      [rejection],
    )

    expect(harness.byTestId('approval-retract')).not.toBeNull()
    harness.byTestId('approval-resubmit')!.click()
    await harness.settle()

    expect(stub!.calls.some((call) => call.path === '/api/Rule/7/Resubmit')).toBe(true)
  })
})
