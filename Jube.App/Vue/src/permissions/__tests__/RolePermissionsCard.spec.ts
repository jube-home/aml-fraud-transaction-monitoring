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
import RolePermissionsCard from '../RolePermissionsCard.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

function server(status = 200) {
  api = stubApi([
    [
      'GET',
      /^\/api\/RoleRegistryPermission$/,
      () => ({
        status,
        body: [
          { id: 1, roleRegistryId: 4, permissionSpecificationId: 1, active: true },
          { id: 2, roleRegistryId: 4, permissionSpecificationId: 2, active: false },
          { id: 3, roleRegistryId: 4, permissionSpecificationId: 3, active: true },
          { id: 4, roleRegistryId: 5, permissionSpecificationId: 1, active: true },
        ],
      }),
    ],
  ])
}

describe('RolePermissionsCard', () => {
  it('counts only the active grants of its own role', async () => {
    server()
    harness = await mountWith(RolePermissionsCard, { roleRegistryId: 4 })
    await harness.settle()

    expect(harness.byTestId('hub-total-permissions')!.textContent).toBe('2')
    expect(harness.byTestId('hub-permissions')!.textContent).toContain(
      'Permissions this role grants.',
    )
  })

  it('opens when its button is pressed', async () => {
    server()
    harness = await mountWith(RolePermissionsCard, { roleRegistryId: 4 }, ['open'])

    harness.byTestId('hub-open-permissions')!.click()

    expect(harness.mounted.emitted.open).toHaveLength(1)
  })

  it('shows no count when the grants cannot be read', async () => {
    server(500)
    harness = await mountWith(RolePermissionsCard, { roleRegistryId: 4 })
    await harness.settle()

    expect(harness.byTestId('hub-total-permissions')).toBeNull()
  })
})
