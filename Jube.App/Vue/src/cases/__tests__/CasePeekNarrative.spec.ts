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
import { mountWith, stubApi, type Harness } from '../checklist/__tests__/support'
import CasePeek from '../CasePeek.vue'
import type { CaseNarrativeSummary } from '../types'
import { row } from './fixtures'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function peek(narrative: CaseNarrativeSummary | null): Promise<Harness> {
  stub = stubApi([
    [
      'GET',
      /Summary|CaseSummary/,
      () => ({
        status: 200,
        body: {
          case: row(),
          checklist: {
            required: 0,
            done: 0,
            open: 0,
            breached: 0,
            nextDueDate: null,
            complete: true,
          },
          contributions: [],
          baseRate: null,
          impact: null,
          riskHistory: [],
          stays: [],
          recentEvents: [],
          notes: [],
          keyHistory: { closed: 0, confirmed: 0, newestClosedDate: null, otherOpenCases: 0 },
          since: {
            firstLook: true,
            lastViewedDate: null,
            priorityThen: null,
            priorityNow: 1,
            changes: [],
          },
          narrative,
        },
      }),
    ],
  ])

  return mountWith(CasePeek, { caseId: 9041 }, ['close', 'open'])
}

describe('the narrative excerpt in the cases peek', () => {
  it('shows the narrative with a fixed badge when an analyst fixed it', async () => {
    harness = await peek({
      text: 'A payment was made.',
      version: 2,
      date: null,
      fixed: true,
      fixedUser: 'ann',
      sourceId: 3,
    })
    await harness.settle()

    expect(harness.byTestId('cases-peek-narrative')?.textContent).toContain('A payment was made.')
    expect(harness.byTestId('cases-peek-narrative-fixed')).not.toBeNull()
  })

  it('shows no narrative section when the case has none', async () => {
    harness = await peek(null)
    await harness.settle()

    expect(harness.byTestId('cases-peek-narrative')).toBeNull()
  })
})
