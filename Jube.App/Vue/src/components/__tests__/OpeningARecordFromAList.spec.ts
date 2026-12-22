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

import { defineComponent, h } from 'vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import { createQueryClient } from '../../api/queryClient'
import type { AreaRoot } from '../../areaStory/types'
import type { FormModel } from '../../formModel/types'

vi.mock('../SchemaList.vue', () => ({
  default: defineComponent({
    emits: ['open', 'glimpse', 'visible'],
    setup:
      (_props, { emit }) =>
      () =>
        h('button', {
          type: 'button',
          'data-testid': 'list-open-12',
          onClick: () => emit('open', 12),
        }),
  }),
}))

import AreaStory from '../AreaStory.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

const thing = {
  area: 'Thing',
  endpoint: '/api/Thing',
  operations: ['list', 'read', 'update'],
  keys: { id: 'id', naturalKey: 'name', parent: null },
  approval: { kind: 1, historyRoute: '/api/ThingVersionHistory' },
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

const root: AreaRoot = { id: 'things', title: 'Things', singular: 'Thing', hint: '', area: 'Thing' }

const record = { id: 12, guid: 'g-12', name: 'Velocity', version: 2 }

const status = {
  kind: 1,
  entityId: 12,
  currentVersion: 2,
  effectiveVersion: 2,
  pending: false,
  rejected: false,
  canApprove: false,
  makerUser: 'maker',
  approvalsRecorded: 0,
  approvalsRequired: 1,
  note: null,
  returnedNote: null,
}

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

beforeEach(() => {
  installDialogStubs()
  stub = stubApi([
    ['GET', /^\/api\/FormModel$/, () => ({ status: 200, body: [thing] })],
    ['GET', /^\/api\/Me/, () => ({ status: 200, body: me })],
    ['GET', /^\/api\/Thing$/, () => ({ status: 200, body: [record] })],
    ['GET', /^\/api\/Thing\/12$/, () => ({ status: 200, body: record })],
    ['GET', /^\/api\/EntityApproval\/Status/, () => ({ status: 200, body: status })],
  ])
})

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function openFromList(): Promise<void> {
  harness = await mountWith(
    AreaStory,
    { title: 'Reference', roots: [root], views: {}, solo: true },
    ['path'],
    [],
    createQueryClient(),
  )

  harness.byTestId('list-open-12')!.click()
  await harness.settle()
  await harness.settle()
}

describe('opening a record from a list', () => {
  it('reads the record once and its approval status once, and shows the record beat', async () => {
    await openFromList()

    expect(harness!.byTestId('record-beat')).not.toBeNull()
    expect(reads(/^\/api\/Thing\/12$/)).toBe(1)
    expect(reads(/^\/api\/EntityApproval\/Status/)).toBe(1)
  })

  it('reads the record again when the record has changed on the server', async () => {
    await openFromList()

    await harness!.client.invalidateQueries({ queryKey: ['service', 'Thing'] })
    await harness!.settle()

    harness!.byTestId('record-back')?.click()
    await harness!.settle()
    harness!.byTestId('list-open-12')?.click()
    await harness!.settle()
    await harness!.settle()

    expect(reads(/^\/api\/Thing\/12$/)).toBe(2)
  })
})
