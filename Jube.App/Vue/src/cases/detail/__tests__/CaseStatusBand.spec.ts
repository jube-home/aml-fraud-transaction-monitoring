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
import CaseStatusBand from '../CaseStatusBand.vue'

let harness: Harness | undefined

afterEach(() => harness?.unmount())

const ago = (minutes: number) => new Date(Date.now() - minutes * 60_000).toISOString()

async function mount(minutes: number, limit: number | null, closedStatusId = 0): Promise<Harness> {
  const measures = limit
    ? [{ dimension: 4, state: 2, dueDate: ago(minutes - limit), targetMinutes: limit }]
    : []

  harness = await mountWith(CaseStatusBand, {
    detail: {
      id: 1,
      caseWorkflowStatusGuid: 'a',
      closedStatusId,
      createdDate: ago(minutes),
      closedDate: ago(0),
    },
    summary: {
      case: { statusEnteredDate: ago(minutes), serviceLevel: { measures }, diary: false },
      checklist: { nextDueDate: null },
      stays: [{ enteredDate: ago(minutes), enteredUser: 'sam', maxMinutes: limit }],
    },
    statuses: [{ guid: 'a', name: 'Review' }],
    statusName: 'Review',
  })

  return harness
}

describe('CaseStatusBand', () => {
  it('shows the time in the status against its limit', async () => {
    const band = await mount(90, 1440)

    expect(band.byTestId('case-status')!.textContent).toContain('Review')
    expect(band.byTestId('case-status-elapsed')!.textContent).toContain('1 h 30 min')
    expect(band.byTestId('case-status-sla')!.textContent).toContain('On track')
  })

  it('turns breached once the limit has passed', async () => {
    const band = await mount(120, 60)

    expect(band.byTestId('case-status-sla')!.textContent).toContain('Breached')
  })

  it('says when there is no limit', async () => {
    const band = await mount(30, null)

    expect(band.byTestId('case-status-sla')).toBeNull()
    expect(band.byTestId('case-status-dwell')!.textContent).toContain('No time limit')
  })

  it('stops counting for a closed case', async () => {
    const band = await mount(30, 60, 3)

    expect(band.byTestId('case-status-dwell')).toBeNull()
    expect(band.byTestId('case-status-band')!.textContent).toContain('Closed after')
  })
})
