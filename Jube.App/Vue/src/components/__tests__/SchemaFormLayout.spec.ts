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
import type { FormCondition, FormField, FormModel } from '../../formModel/types'
import SchemaForm from '../SchemaForm.vue'

vi.mock('../../preferences/api', async (original) => ({
  ...(await original<typeof import('../../preferences/api')>()),
  preferenceApi: { get: vi.fn().mockResolvedValue(null), put: vi.fn().mockResolvedValue({}) },
}))

const when = (property: string, value: boolean): FormCondition => ({
  property,
  op: 'equals',
  values: [value],
  matchMode: 'all',
})

const field = (name: string, type: string, order: number, visibleWhen: FormCondition[] = []) =>
  ({
    name,
    label: name,
    description: '',
    type,
    options: [],
    group: 'Body',
    order,
    visibleWhen,
    requiredWhen: [],
    enabledWhen: [],
    otherOptions: [],
    patterns: [],
    widget: 'default',
    span: 1,
  }) as unknown as FormField

const modelOf = (fields: FormField[]) =>
  ({
    area: 'Layout',
    endpoint: '/api/Layout',
    keys: { id: 'id', naturalKey: 'name', parent: null },
    lockFields: [],
    groups: [{ path: 'Body', label: 'Body', order: 10, widget: '' }],
    fields,
    listColumns: [],
    children: [],
    editors: [],
  }) as unknown as FormModel

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

async function order(fields: FormField[], values: Record<string, unknown>, ids: string[]) {
  harness = await mountWith(SchemaForm, { model: modelOf(fields), values, errors: {} })

  const nodes = ids.map((id) => harness!.byTestId(id)!)

  return [...ids].sort((left, right) =>
    nodes[ids.indexOf(left)]!.compareDocumentPosition(nodes[ids.indexOf(right)]!) &
    Node.DOCUMENT_POSITION_FOLLOWING
      ? -1
      : 1,
  )
}

describe('SchemaForm layout', () => {
  const searching = (offsetOrder: number) => [
    field('search', 'boolean', 10),
    field('offset', 'boolean', offsetOrder, [when('search', true)]),
    field('offsetValue', 'integer', offsetOrder + 1, [when('search', true), when('offset', true)]),
    field('searchKey', 'string', 20, [when('search', true)]),
  ]
  const ids = ['schema-field-searchKey', 'feature-offset']

  it('draws a feature declared before the other fields above them', async () => {
    expect(await order(searching(15), { search: true, offset: false }, ids)).toEqual([
      'feature-offset',
      'schema-field-searchKey',
    ])
  })

  it('draws a feature declared after the other fields below them', async () => {
    expect(await order(searching(30), { search: true, offset: false }, ids)).toEqual([
      'schema-field-searchKey',
      'feature-offset',
    ])
  })

  it('keeps a switch that hides other fields above them when another flag follows', async () => {
    const fields = [
      field('forever', 'boolean', 10),
      field('interval', 'string', 20, [when('forever', false)]),
      field('online', 'boolean', 70),
    ]

    expect(
      await order(fields, { forever: false, online: false }, [
        'schema-field-online',
        'schema-field-interval',
        'schema-field-forever',
      ]),
    ).toEqual(['schema-field-forever', 'schema-field-interval', 'schema-field-online'])
  })
})
