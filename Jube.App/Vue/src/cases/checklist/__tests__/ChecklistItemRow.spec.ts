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
import ChecklistItemRow from '../ChecklistItemRow.vue'
import { itemState } from '../types'
import { item, mountWith, type Harness } from './support'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const base = { item: item(), editable: true, pending: false, refusal: null }

const tick = () => harness!.byTestId('checklist-tick-1') as HTMLInputElement

describe('ChecklistItemRow', () => {
  it('shows the name beside an unticked box for an open item', async () => {
    harness = await mountWith(ChecklistItemRow, base)

    expect(harness.byTestId('checklist-item-1')?.textContent).toContain(
      'Record an investigation note',
    )
    expect(tick().checked).toBe(false)
    expect(harness.byTestId('checklist-by-1')).toBeNull()
  })

  it('shows a done item ticked with who completed it and when', async () => {
    harness = await mountWith(ChecklistItemRow, {
      ...base,
      item: item({
        stateId: itemState.done,
        completedUser: 'analyst',
        completedDate: '2026-11-04T09:30:00Z',
      }),
    })

    expect(tick().checked).toBe(true)
    expect(harness.byTestId('checklist-by-1')?.textContent).toContain('Done by analyst')
  })

  it('omits the completed line when no user completed it', async () => {
    harness = await mountWith(ChecklistItemRow, {
      ...base,
      item: item({ stateId: itemState.done }),
    })

    expect(harness.byTestId('checklist-by-1')).toBeNull()
  })

  it('disables the box when the checklist is not editable or a change is pending', async () => {
    harness = await mountWith(ChecklistItemRow, { ...base, editable: false })
    expect(tick().disabled).toBe(true)
    harness.unmount()

    harness = await mountWith(ChecklistItemRow, { ...base, pending: true })
    expect(tick().disabled).toBe(true)
    harness.unmount()

    harness = await mountWith(ChecklistItemRow, base)
    expect(tick().disabled).toBe(false)
  })

  it('asks for the change on a click and leaves the box as the server has it', async () => {
    harness = await mountWith(ChecklistItemRow, base, ['toggle'])

    tick().click()

    expect(harness.mounted.emitted.toggle).toEqual([[true]])
    expect(tick().checked).toBe(false)
  })

  it('asks to untick a done item', async () => {
    harness = await mountWith(
      ChecklistItemRow,
      { ...base, item: item({ stateId: itemState.done }) },
      ['toggle'],
    )

    tick().click()

    expect(harness.mounted.emitted.toggle).toEqual([[false]])
    expect(tick().checked).toBe(true)
  })

  it('shows a refusal as an alert on the row', async () => {
    harness = await mountWith(ChecklistItemRow, { ...base, refusal: 'Someone else has this case' })

    const alert = harness.byTestId('checklist-refusal-1')

    expect(alert?.getAttribute('role')).toBe('alert')
    expect(alert?.textContent).toContain('Someone else has this case')
  })

  it('shows no alert without a refusal', async () => {
    harness = await mountWith(ChecklistItemRow, base)

    expect(harness.byTestId('checklist-refusal-1')).toBeNull()
  })

  it('shows the service level chip for an item that has one', async () => {
    harness = await mountWith(ChecklistItemRow, {
      ...base,
      item: item({ slaStateId: 2, minutesRemaining: 30 }),
    })

    expect(harness.byTestId('checklist-sla-1')?.textContent).toContain('Due in 30 min')
  })
})
