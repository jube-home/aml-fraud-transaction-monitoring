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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import { createQueryClient } from '../../api/queryClient'
import type { FormModel } from '../../formModel/types'
import CrudPanel from '../CrudPanel.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

const thing = {
  area: 'Thing',
  endpoint: '/api/Thing',
  operations: ['list', 'read', 'create', 'update'],
  keys: { id: 'id', naturalKey: 'name', parent: null },
  approval: null,
  roles: null,
  values: null,
  editors: [],
  lockFields: [],
  groups: [],
  fields: [
    {
      name: 'name',
      label: 'Name',
      description: '',
      type: 'string',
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
      group: '',
      order: 1,
      widget: '',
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
      otherOptions: [],
    },
  ],
  listColumns: [],
  children: [],
} as unknown as FormModel

const record = { id: 12, guid: 'g-12', name: 'Velocity', version: 2 }

const me = {
  userName: 'Administrator',
  landlord: false,
  permissions: [],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: false,
  svirfd: false,
  processEngine: true,
  sessionExpiry: null,
}

const reads = (pattern: RegExp): number =>
  stub!.calls.filter((call) => call.method === 'GET' && pattern.test(call.path)).length

function type(text: string): void {
  const input = harness!.byTestId('field-name') as HTMLInputElement

  input.value = text
  input.dispatchEvent(new Event('input', { bubbles: true }))
}

beforeEach(() => {
  installDialogStubs()
  stub = stubApi([
    ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [thing] })],
    ['GET', /^\/api\/Me/, () => ({ status: 200, body: me })],
    ['GET', /^\/api\/Thing$/, () => ({ status: 200, body: [record] })],
    ['GET', /^\/api\/Thing\/12$/, () => ({ status: 200, body: record })],
  ])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
})

async function mountRecord(props: Record<string, unknown>): Promise<void> {
  harness = await mountWith(
    CrudPanel,
    { area: 'Thing', formOnly: true, ...props },
    ['dirty', 'opened'],
    [],
    createQueryClient(),
  )
  await harness.settle()
}

describe('a record shown without its list', () => {
  it('opens the record with one read and never reads the list it does not show', async () => {
    await mountRecord({ initialId: 12 })

    expect(harness!.byTestId('crud-form')).not.toBeNull()
    expect(harness!.byTestId('crud-dirty')).toBeNull()
    expect(reads(/^\/api\/Thing\/12$/)).toBe(1)
    expect(reads(/^\/api\/Thing$/)).toBe(0)
  })

  it('starts a new record without reading the list', async () => {
    await mountRecord({ startNew: true })

    expect(harness!.byTestId('crud-form')).not.toBeNull()
    expect(harness!.byTestId('crud-dirty')).toBeNull()
    expect(reads(/^\/api\/Thing$/)).toBe(0)
  })

  it('tells its host the changes are gone when it is taken away with unsaved changes', async () => {
    await mountRecord({ initialId: 12 })

    type('Velocity two')
    await harness!.settle()

    const emitted = harness!.mounted.emitted

    expect(emitted.dirty).toEqual([[true]])

    harness!.unmount()
    harness = undefined

    expect(emitted.dirty).toEqual([[true], [false]])
  })
})

describe('a save refused because the record changed', () => {
  it('reloads the record at its current version and keeps the conflict on show', async () => {
    let served = 0

    stub!.restore()
    stub = stubApi([
      ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [thing] })],
      ['GET', /^\/api\/Me/, () => ({ status: 200, body: me })],
      [
        'GET',
        /^\/api\/Thing\/12$/,
        () => {
          served++

          return {
            status: 200,
            body: served === 1 ? record : { ...record, name: 'Velocity theirs', version: 3 },
          }
        },
      ],
      [
        'PUT',
        /^\/api\/Thing$/,
        () => ({
          status: 409,
          body: { code: 'VersionConflict', suppliedVersion: 2, currentVersion: 3 },
        }),
      ],
    ])

    await mountRecord({ initialId: 12 })

    type('Velocity mine')
    await harness!.settle()
    ;(harness!.byTestId('crud-save') as HTMLButtonElement).click()
    await harness!.settle()

    const banner = harness!.byTestId('crud-external')
    const input = harness!.byTestId('field-name') as HTMLInputElement

    expect(stub!.calls.filter((call) => call.method === 'PUT')).toHaveLength(1)
    expect(reads(/^\/api\/Thing\/12$/)).toBe(2)
    expect(banner?.textContent).toContain('your save was refused')
    expect(banner?.textContent).toContain('The latest version is now shown')
    expect(banner?.className).toContain('alert-warning')
    expect(input.value).toBe('Velocity theirs')
  })
})
