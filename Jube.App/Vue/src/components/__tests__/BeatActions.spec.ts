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
import BeatActionsHost from './BeatActionsHost.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

describe('BeatActions', () => {
  it('moves its buttons into the header of the working beat it sits in', async () => {
    harness = await mountWith(BeatActionsHost, { inBeat: true })
    await harness.settle()

    const header = harness.byTestId('beat-actions-dashboard')!

    expect(header.querySelector('[data-testid="probe-action"]')).not.toBeNull()
    expect(
      harness.byTestId('beat-body-probe')!.querySelector('[data-testid="probe-action"]'),
    ).toBeNull()
  })

  it('draws its buttons where it stands when there is no beat around it', async () => {
    harness = await mountWith(BeatActionsHost, { inBeat: false })
    await harness.settle()

    const inline = harness.byTestId('beat-actions-inline')!

    expect(inline.parentElement?.getAttribute('data-testid')).toBe('plain-probe')
    expect(inline.querySelector('[data-testid="probe-action"]')).not.toBeNull()
  })
})
