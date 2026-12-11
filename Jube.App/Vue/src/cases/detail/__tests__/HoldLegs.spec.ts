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
import { mountWith, type Harness } from '../../checklist/__tests__/support'
import HoldLegs from '../HoldLegs.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const leg = { kindId: 1, destination: 'ops@example.com', date: '2026-12-03T09:00:00Z' }

describe('HoldLegs', () => {
  it('shows only the detail of a failed or refused leg in the error colour', async () => {
    harness = await mountWith(HoldLegs, {
      testid: 'legs',
      legs: [
        { ...leg, outcomeId: 2, detail: 'accepted by the relay' },
        { ...leg, outcomeId: 3, detail: 'timed out' },
      ],
    })

    const spans = [...harness.root.querySelectorAll('li > span:last-child')]

    expect(spans[0]!.classList.contains('text-error')).toBe(false)
    expect(spans[1]!.classList.contains('text-error')).toBe(true)
  })
})
