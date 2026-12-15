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
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { standing } from '../state'
import SuppressionStanding from '../SuppressionStanding.vue'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

describe('SuppressionStanding', () => {
  it.each([
    [standing.pending, 'pending', 'Awaiting approval', 'badge-warning'],
    [standing.approved, 'approved', 'Approved', 'badge-success'],
    [standing.rejected, 'rejected', 'Rejected', 'badge-error'],
    [standing.retracted, 'retracted', 'Retracted', 'badge-ghost'],
    [standing.expired, 'expired', 'Expired', 'badge-ghost'],
    [standing.removed, 'removed', 'Removed', 'badge-error'],
  ])('shows standing %i as %s with its word and its tone', async (id, key, word, tone) => {
    harness = await mountWith(SuppressionStanding, { standing: id })

    const badge = harness.byTestId(`suppression-standing-${key}`)!

    expect(badge.textContent!.trim()).toBe(word)
    expect(badge.classList.contains(tone)).toBe(true)
  })

  it('reads an unknown standing as awaiting approval', async () => {
    harness = await mountWith(SuppressionStanding, { standing: 99 })

    expect(harness.byTestId('suppression-standing-pending')).not.toBeNull()
  })
})
