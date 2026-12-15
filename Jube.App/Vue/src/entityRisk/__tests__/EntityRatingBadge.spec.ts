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
import EntityRatingBadge from '../EntityRatingBadge.vue'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(current: object | null, requests: object[]): Promise<void> {
  stub = stubApi([
    [
      'GET',
      /^\/api\/Me$/,
      () => ({ status: 200, body: { userName: 'alex', permissions: [1], landlord: false } }),
    ],
    ['GET', /\/api\/EntityRiskRating\/Requests$/, () => ({ status: 200, body: requests })],
    [
      'POST',
      /\/api\/EntityRiskRating\/ByKey$/,
      () => ({ status: 200, body: { current, history: [] } }),
    ],
  ])
  harness = await mountWith(EntityRatingBadge, { keyName: 'AccountId', keyValue: 'A-1' })
  await harness.settle()
}

describe('EntityRatingBadge', () => {
  it('shows a rated key', async () => {
    await mount({ tierId: 3, reason: 'Adverse media' }, [])

    expect(harness!.byTestId('entity-rating-badge')!.className).toContain('badge-error')
    expect(harness!.root.querySelector('[data-testid="entity-rating-pending"]')).toBeNull()
  })

  it('shows an unrated key with a proposal waiting', async () => {
    await mount(null, [{ stateId: 1, keyName: 'AccountId', keyValue: 'A-1' }])

    expect(harness!.byTestId('entity-rating-badge')!.className).toContain('badge-ghost')
    expect(harness!.byTestId('entity-rating-pending')).not.toBeNull()
  })
})
