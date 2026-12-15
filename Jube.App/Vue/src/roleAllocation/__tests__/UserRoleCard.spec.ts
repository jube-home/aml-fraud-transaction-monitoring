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
import { afterEach, describe, expect, it } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import UserRoleCard from '../UserRoleCard.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

function server() {
  api = stubApi([
    [
      'GET',
      /^\/api\/FormModel$/,
      () => ({
        status: 200,
        body: [
          {
            area: 'RoleRegistry',
            endpoint: '/api/RoleRegistry',
            operations: ['list'],
            keys: { id: 'id', parent: null, naturalKey: 'name' },
            fields: [],
            lockFields: [],
            children: [],
          },
        ],
      }),
    ],
    [
      'GET',
      /^\/api\/RoleRegistry$/,
      () => ({
        status: 200,
        body: [
          { id: 3, guid: 'g-3', name: 'Analyst' },
          { id: 4, guid: 'g-4', name: 'Admin' },
        ],
      }),
    ],
  ])
}

describe('UserRoleCard', () => {
  it('pills the card with the name of the role the user holds', async () => {
    server()
    harness = await mountWith(UserRoleCard, { roleGuid: 'g-3', canOpen: true })
    await harness.settle()

    expect(harness.byTestId('hub-pill-role')!.textContent).toBe('Analyst')
  })

  it('says no role when the guid matches none or the user has no role', async () => {
    server()
    harness = await mountWith(UserRoleCard, { roleGuid: undefined, canOpen: true })
    await harness.settle()

    expect(harness.byTestId('hub-pill-role')!.textContent).toBe('No role')
  })

  it('opens the role by its id', async () => {
    server()
    harness = await mountWith(UserRoleCard, { roleGuid: 'g-4', canOpen: true }, ['open'])
    await harness.settle()

    harness.byTestId('hub-open-role')!.click()

    expect(harness.mounted.emitted.open).toEqual([[4]])
  })

  it('cannot be opened without permission or without a role', async () => {
    server()
    harness = await mountWith(UserRoleCard, { roleGuid: 'g-4', canOpen: false })
    await harness.settle()

    expect(harness.byTestId('hub-open-role')).toBeNull()

    harness.unmount()
    harness = await mountWith(UserRoleCard, { roleGuid: 'nope', canOpen: true })
    await harness.settle()

    expect(harness.byTestId('hub-open-role')).toBeNull()
  })
})
