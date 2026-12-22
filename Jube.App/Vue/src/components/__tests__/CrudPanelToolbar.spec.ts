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
import CrudPanelToolbarHost from './CrudPanelToolbarHost.vue'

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
    ['GET', /^\/api\/Thing$/, () => ({ status: 200, body: [] })],
  ])
})

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
})

async function mountList(withToolbar: boolean): Promise<Harness> {
  harness = await mountWith(
    CrudPanelToolbarHost,
    { area: 'Thing', withToolbar },
    [],
    [],
    createQueryClient(),
  )
  await harness.settle()

  return harness
}

describe('the toolbar slot of the list', () => {
  it('renders what the host gives inside the list actions before New', async () => {
    const page = await mountList(true)
    const probe = page.byTestId('toolbar-probe')
    const actions = page.byTestId('crud-list')!

    expect(probe).not.toBeNull()
    expect(actions.contains(probe)).toBe(true)

    const created = page.byTestId('crud-new')

    if (created) {
      expect(
        probe!.compareDocumentPosition(created) & Node.DOCUMENT_POSITION_FOLLOWING,
      ).toBeTruthy()
    }
  })

  it('leaves the list actions exactly as they were when no slot is given', async () => {
    const page = await mountList(false)

    expect(page.byTestId('crud-list')).not.toBeNull()
    expect(page.byTestId('toolbar-probe')).toBeNull()
    expect(page.byTestId('crud-count')).not.toBeNull()
    expect(page.byTestId('crud-search')).not.toBeNull()
  })
})
