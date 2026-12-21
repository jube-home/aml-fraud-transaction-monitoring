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
import ChecklistSlaChip from '../ChecklistSlaChip.vue'
import { slaState } from '../types'
import { item, mountWith, type Harness } from './support'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const chip = () => harness!.byTestId('checklist-sla-1')

describe('ChecklistSlaChip', () => {
  it('shows nothing for an item with no service level', async () => {
    harness = await mountWith(ChecklistSlaChip, { item: item({ slaStateId: slaState.none }) })

    expect(chip()).toBeNull()
  })

  it('says how long is left on a neutral chip when on track', async () => {
    harness = await mountWith(ChecklistSlaChip, {
      item: item({ slaStateId: slaState.onTrack, minutesRemaining: 135 }),
    })

    expect(chip()?.textContent).toContain('Due in 2 h 15 min')
    expect(chip()?.getAttribute('data-sla')).toBe('neutral')
    expect(chip()?.className).toContain('badge-outline')
  })

  it('says how long it is overdue on an error chip when breached', async () => {
    harness = await mountWith(ChecklistSlaChip, {
      item: item({ slaStateId: slaState.breached, minutesRemaining: -45 }),
    })

    expect(chip()?.textContent).toContain('Overdue by 45 min')
    expect(chip()?.getAttribute('data-sla')).toBe('error')
    expect(chip()?.className).toContain('badge-error')
  })

  it('says it was done on time', async () => {
    harness = await mountWith(ChecklistSlaChip, {
      item: item({ slaStateId: slaState.completedOnTime }),
    })

    expect(chip()?.textContent).toContain('Done on time')
    expect(chip()?.getAttribute('data-sla')).toBe('neutral')
  })

  it('says it was done late without turning red', async () => {
    harness = await mountWith(ChecklistSlaChip, {
      item: item({ slaStateId: slaState.completedLate }),
    })

    expect(chip()?.textContent).toContain('Done late')
    expect(chip()?.getAttribute('data-sla')).toBe('neutral')
  })
})
