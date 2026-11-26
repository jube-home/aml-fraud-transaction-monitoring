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
import { defineComponent, h } from 'vue'
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import type { FormField, FormModel } from '../../formModel/types'
import ProcessHooksPage from '../ProcessHooksPage.vue'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-hooks-crud-test'], queryFn: () => me() },
}))

vi.mock('../../components/SchemaList.vue', () => ({
  default: defineComponent({
    props: { rows: { type: Array, default: () => [] } },
    emits: ['open', 'glimpse', 'visible'],
    setup:
      (props, { emit }) =>
      () =>
        h(
          'ul',
          { 'data-testid': 'rows' },
          (props.rows as { id: number; name: string }[]).map((row) =>
            h(
              'li',
              { 'data-testid': `row-${row.id}`, onClick: () => emit('open', row.id) },
              row.name,
            ),
          ),
        ),
  }),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

function field(patch: Partial<FormField> & Pick<FormField, 'name' | 'label' | 'type'>): FormField {
  return {
    description: '',
    nullable: false,
    required: false,
    minLength: null,
    maxLength: null,
    min: null,
    max: null,
    exclusiveMin: false,
    exclusiveMax: false,
    patterns: [],
    options: [],
    group: 'Identity',
    order: 10,
    widget: 'default',
    span: 1,
    readOnly: false,
    placeholder: null,
    help: null,
    editor: null,
    lookup: null,
    newDefault: null,
    visibleWhen: [],
    requiredWhen: [],
    enabledWhen: [],
    ...patch,
  }
}

const model: FormModel = {
  area: 'ProcessHook',
  endpoint: '/api/ProcessHook',
  operations: ['list', 'read', 'create', 'update', 'delete'],
  keys: { id: 'id', parent: null, naturalKey: 'name' },
  approval: null,
  roles: null,
  values: null,
  editors: [],
  lockFields: ['managedByBinding'],
  groups: [
    { path: 'Identity', label: 'Identity', order: 10, collapsed: false, widget: 'default' },
    { path: 'Process', label: 'Process', order: 30, collapsed: false, widget: 'default' },
  ],
  fields: [
    field({ name: 'name', label: 'Name', type: 'string', required: true, maxLength: 100 }),
    field({
      name: 'enabled',
      label: 'Enabled',
      type: 'boolean',
      widget: 'switch',
      order: 20,
      newDefault: true,
    }),
    field({
      name: 'managedByBinding',
      label: 'Managed by a binding',
      type: 'boolean',
      widget: 'switch',
      order: 30,
      readOnly: true,
    }),
    field({
      name: 'definitionKey',
      label: 'Process',
      type: 'string',
      required: true,
      group: 'Process',
      order: 20,
    }),
    field({
      name: 'variableMapping',
      label: 'Variables passed to the process',
      type: 'json',
      group: 'Process',
      order: 40,
      span: 2,
      newDefault: {},
    }),
  ],
  listColumns: [
    { field: 'name', title: 'Name', order: 10, sortable: true, filterable: true, hidden: false },
    {
      field: 'definitionKey',
      title: 'Process',
      order: 40,
      sortable: true,
      filterable: true,
      hidden: false,
    },
  ],
  children: [],
}

const hook = {
  id: 4,
  name: 'On create',
  definitionKey: 'review',
  variableMapping: { theCase: 'caseId' },
  enabled: true,
  managedByBinding: false,
  eventKind: 1,
}

function routes(extra: StubRoute[] = []): StubRoute[] {
  return [
    ...extra,
    ['GET', /\/api\/FormModel$/, () => ({ status: 200, body: [model] })],
    [
      'GET',
      /\/api\/ProcessHook$/,
      () => ({
        status: 200,
        body: [hook, { ...hook, id: 9, name: 'Managed', managedByBinding: true }],
      }),
    ],
    ['GET', /\/api\/ProcessHook\/4$/, () => ({ status: 200, body: hook })],
    [
      'GET',
      /\/api\/ProcessHook\/9$/,
      () => ({ status: 200, body: { ...hook, id: 9, name: 'Managed', managedByBinding: true } }),
    ],
    [
      'GET',
      /\/api\/ProcessHook\/Events$/,
      () => ({
        status: 200,
        body: [{ kind: 1, name: 'Case created', variables: ['caseId', 'status'] }],
      }),
    ],
    [
      'GET',
      /\/api\/ProcessDefinition$/,
      () => ({
        status: 200,
        body: [
          {
            id: 1,
            definitionKey: 'review',
            kind: 1,
            name: 'Review a case',
            latestVersionNumber: 1,
            latestStatus: 3,
            approvedVersionNumber: 1,
            createdUser: 'a',
          },
        ],
      }),
    ],
  ]
}

async function open(id: number): Promise<void> {
  const row = harness!.byTestId(`row-${id}`)

  expect(row, `row ${id}`).not.toBeNull()
  row!.click()
  await harness!.settle()
}

describe('ProcessHooksPage with the real form', () => {
  it('loads neither the form model nor the hooks for someone without permission 85', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessHooksPage, {})

    expect(
      api.calls.filter(
        (call) =>
          call.path.startsWith('/api/ProcessHook') || call.path.startsWith('/api/FormModel'),
      ),
    ).toEqual([])
  })

  it('draws the process and the mapping with the page controls and saves an edit with PUT', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    api = stubApi(routes([['PUT', /\/api\/ProcessHook$/, () => ({ status: 200, body: hook })]]))
    harness = await mountWith(ProcessHooksPage, {})

    expect(harness.byTestId('row-4')?.textContent).toBe('On create')

    await open(4)

    expect((harness.byTestId('field-definitionKey') as HTMLSelectElement).value).toBe('review')
    expect((harness.byTestId('hook-mapping-target') as HTMLInputElement).value).toBe('theCase')

    const name = harness.root.querySelector<HTMLInputElement>('#name')!

    name.value = 'Renamed'
    name.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    harness.byTestId('crud-save')!.click()
    await harness.settle()

    const put = api.calls.find((call) => call.method === 'PUT')

    expect(put?.body).toMatchObject({
      id: 4,
      name: 'Renamed',
      definitionKey: 'review',
      variableMapping: { theCase: 'caseId' },
    })
    expect(api.calls.some((call) => call.method === 'POST')).toBe(false)
  })

  it('opens a hook that a binding manages read-only, with no save and no delete', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(ProcessHooksPage, {})
    await open(9)

    expect(harness.byTestId('crud-locked')).not.toBeNull()
    expect(harness.byTestId('crud-save')).toBeNull()
    expect(harness.byTestId('crud-delete')).toBeNull()
    expect((harness.byTestId('field-definitionKey') as HTMLSelectElement).disabled).toBe(true)
    expect((harness.byTestId('hook-add-mapping') as HTMLButtonElement).disabled).toBe(true)
  })

  it('starts a new hook with the mapping as an empty object and creates it with POST', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    api = stubApi(routes([['POST', /\/api\/ProcessHook$/, () => ({ status: 200, body: hook })]]))
    harness = await mountWith(ProcessHooksPage, {})
    harness.byTestId('crud-new')!.click()
    await harness.settle()

    const name = harness.root.querySelector<HTMLInputElement>('#name')!

    name.value = 'Fresh'
    name.dispatchEvent(new Event('input', { bubbles: true }))

    const process = harness.byTestId('field-definitionKey') as HTMLSelectElement

    process.value = 'review'
    process.dispatchEvent(new Event('change', { bubbles: true }))
    await harness.settle()
    harness.byTestId('crud-save')!.click()
    await harness.settle()

    const post = api.calls.find((call) => call.method === 'POST')

    expect(post?.body).toMatchObject({
      name: 'Fresh',
      definitionKey: 'review',
      variableMapping: {},
      enabled: true,
    })
  })
})
