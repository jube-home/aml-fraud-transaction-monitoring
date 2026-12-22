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
  roles: {
    endpoint: '/api/ThingRole',
    parentKey: 'thingGuid',
    hint: 'Roles decide who can open this.',
  },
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

beforeEach(() => {
  installDialogStubs()
  stub = stubApi([
    ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [thing] })],
    ['GET', /^\/api\/Me/, () => ({ status: 200, body: me })],
    ['GET', /^\/api\/Thing\/12$/, () => ({ status: 200, body: record })],
    ['GET', /^\/api\/ThingRole/, () => ({ status: 200, body: [] })],
    ['GET', /^\/api\/RoleRegistry/, () => ({ status: 200, body: [] })],
  ])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
})

describe('the roles card of a record', () => {
  it('says what a role does for this kind of record', async () => {
    harness = await mountWith(
      CrudPanel,
      { area: 'Thing', formOnly: true, initialId: 12 },
      ['dirty', 'opened'],
      [],
      createQueryClient(),
    )
    await harness.settle()

    expect(harness.byTestId('crud-roles')).not.toBeNull()
    expect(harness.byTestId('crud-roles-hint')?.textContent?.trim()).toBe(
      'Roles decide who can open this.',
    )
  })
})
