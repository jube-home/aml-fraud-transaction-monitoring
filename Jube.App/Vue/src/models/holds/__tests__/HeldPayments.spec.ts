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
import { mountWith, stubApi, type Harness } from '../../../cases/checklist/__tests__/support'
import HeldPayments from '../HeldPayments.vue'

vi.mock('../../../components/DataGrid.vue', async () => ({
  default: (await import('../../../test-support/gridStub')).gridStub((action) => action),
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('HeldPayments', () => {
  it('asks for held payments, says when capped and pages from older to newer', async () => {
    stub = stubApi([
      [
        'GET',
        /\/api\/PaymentHold\//,
        () => ({ status: 200, body: { rows: [], nextCursor: 7, canRequest: false } }),
      ],
    ])
    harness = await mountWith(HeldPayments, { modelId: 1 })
    await harness.settle()

    expect(stub.calls[0]!.path).toContain('stateId=1&limit=100')
    expect(harness.byTestId('held-payments-newer')!.getAttribute('title')).toBe('Older')

    ;(harness.byTestId('held-payments-older') as HTMLButtonElement).click()
    await harness.settle()

    expect(stub.calls.at(-1)!.path).toContain('cursor=7')
  })
})
