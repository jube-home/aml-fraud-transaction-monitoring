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
import PermissionAllocation from '../PermissionAllocation.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
})

describe('PermissionAllocation', () => {
  it('names a permission without showing its internal id', async () => {
    api = stubApi([
      [
        'GET',
        /PermissionSpecification/,
        () => ({ status: 200, body: [{ id: 9137, name: 'Read the thing' }] }),
      ],
    ])
    harness = await mountWith(PermissionAllocation, { roleRegistryId: 1 })

    const row = harness.byTestId('permission-9137')!.closest('li')!

    expect(row.textContent).toContain('Read the thing')
    expect(row.textContent).not.toContain('9137')
  })
})
