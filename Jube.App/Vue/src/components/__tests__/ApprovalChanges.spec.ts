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
import ApprovalChanges from '../ApprovalChanges.vue'

vi.mock('../DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `change-${action}-${row.name}`,
  ),
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
})

function field(name: string, label: string, patch: object = {}) {
  return {
    name,
    label,
    type: 'string',
    options: [],
    group: '',
    order: 10,
    visibleWhen: [],
    enabledWhen: [],
    otherOptions: [],
    ...patch,
  }
}

const model = {
  area: 'Rule',
  endpoint: '/api/Rule',
  approval: { kind: 3, historyRoute: '/api/RuleVersionHistory' },
  keys: { id: 'id', parent: 'parentId', naturalKey: 'name' },
  groups: [],
  lockFields: [],
  listColumns: [],
  children: [],
  editors: [
    {
      kind: 'ruleBuilder',
      parseType: 1,
      roles: { coder: 'script', scriptType: 'scriptType' },
      reads: {},
    },
  ],
  fields: [
    field('name', 'Name', { order: 1 }),
    field('severity', 'Severity', {
      order: 2,
      type: 'integer',
      options: [
        { value: 1, label: 'Low' },
        { value: 2, label: 'High' },
      ],
    }),
    field('script', 'Script', { order: 3 }),
    field('scriptType', 'Script type', { order: 4, type: 'integer' }),
  ],
} as unknown as FormModel

const status = (patch: object = {}) => ({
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
  ...patch,
})

const changed = {
  outcome: 'Changed',
  against: 1,
  changes: [
    { field: 'Severity', before: '1', after: '2', status: 'Changed', lines: [] },
    { field: 'Unlisted', before: 'a', after: 'b', status: 'Changed', lines: [] },
    {
      field: 'Script',
      before: 'let a = 1;\nreturn a;',
      after: 'let a = 2;\nreturn a;',
      status: 'Changed',
      lines: [
        { kind: 'Removed', text: 'let a = 1;' },
        { kind: 'Added', text: 'let a = 2;' },
        { kind: 'Same', text: 'return a;' },
      ],
    },
    { field: 'ScriptType', before: '2', after: '2', status: 'Changed', lines: [] },
  ],
}

async function mount(
  version: number,
  body: object = changed,
  statusPatch: object = {},
): Promise<Harness> {
  const routes: StubRoute[] = [
    ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [model] })],
    ['GET', /^\/api\/EntityApproval\/Status/, () => ({ status: 200, body: status(statusPatch) })],
    ['GET', /^\/api\/EntityApproval\/Changes/, () => ({ status: 200, body })],
  ]

  stub = stubApi(routes)

  return mountWith(ApprovalChanges, { kind: 3, entityId: 7, version })
}

describe('ApprovalChanges', () => {
  it('asks the one changes endpoint for the version against the running version', async () => {
    harness = await mount(2)

    const call = stub!.calls.find((candidate) => candidate.path.includes('/Changes'))!

    expect(call.path).toContain('kind=3')
    expect(call.path).toContain('entityId=7')
    expect(call.path).toContain('version=2')
    expect(call.path).toContain('against=1')
  })

  it('leaves the baseline to the server when the version is not newer than the running one', async () => {
    harness = await mount(2, changed, { effectiveVersion: 2 })

    expect(stub!.calls.find((call) => call.path.includes('/Changes'))!.path).not.toContain(
      'against',
    )
  })

  it('shows the fields of the form that changed, by label and option name', async () => {
    harness = await mount(2)

    const card = harness.byTestId('approval-changes-2')!

    expect(card.textContent).toContain('What changed')
    expect(card.textContent).toContain('Compared with version 1.')
    expect(harness.byTestId('approval-change-severity')!.textContent).toContain('Low')
    expect(harness.byTestId('approval-change-severity')!.textContent).toContain('High')
    expect(harness.byTestId('approval-change-Unlisted')).toBeNull()
    expect(card.textContent).not.toContain('Script type')
  })

  it('draws the server line difference of a script, read only', async () => {
    harness = await mount(2)

    const lines = [
      ...harness.byTestId('approval-script-Script')!.querySelectorAll('[data-kind]'),
    ].map((line) => [line.getAttribute('data-kind'), line.textContent?.trim()])

    expect(lines).toEqual([
      ['Removed', '-Removedlet a = 1;'],
      ['Added', '+Addedlet a = 2;'],
      ['Same', 'return a;'],
    ])
    expect(harness.byTestId('approval-script-Script')!.querySelector('textarea, input')).toBeNull()
  })

  it('says Created, with no difference, for a first version', async () => {
    harness = await mount(1, { outcome: 'Created', against: null, changes: [] })

    expect(harness.byTestId('approval-created')!.textContent).toContain('Created')
    expect(harness.root.querySelector('table')).toBeNull()
  })

  it('says so when the version deletes the record', async () => {
    harness = await mount(2, { outcome: 'Deleted', against: 1, changes: [] })

    expect(harness.byTestId('approval-deleted')).not.toBeNull()
  })

  it('says so when the version restores a deleted one, and still lists the change', async () => {
    harness = await mount(2, { ...changed, outcome: 'Restored' })

    expect(harness.byTestId('approval-restored')).not.toBeNull()
    expect(harness.byTestId('approval-change-severity')).not.toBeNull()
  })

  it('says no visible field changed when nothing the form shows moved', async () => {
    harness = await mount(2, {
      outcome: 'Changed',
      against: 1,
      changes: [{ field: 'Unlisted', before: 'a', after: 'b', status: 'Changed', lines: [] }],
    })

    expect(harness.byTestId('approval-no-change')).not.toBeNull()
  })

  it('says the changes could not be loaded when the endpoint refuses', async () => {
    stub = stubApi([
      ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [model] })],
      ['GET', /^\/api\/EntityApproval\/Status/, () => ({ status: 200, body: status() })],
      ['GET', /^\/api\/EntityApproval\/Changes/, () => ({ status: 403 })],
    ])
    harness = await mountWith(ApprovalChanges, { kind: 3, entityId: 7, version: 2 })

    expect(harness.root.textContent).toContain('could not be loaded')
  })
})
