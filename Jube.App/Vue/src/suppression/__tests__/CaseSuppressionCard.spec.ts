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
import { createMemoryHistory, createRouter } from 'vue-router'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import CaseSuppressionCard from '../CaseSuppressionCard.vue'
import type { CaseSuppression } from '../types'

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
})

async function router() {
  const made = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: { template: '<div></div>' } },
      { path: '/models', name: 'models', component: { template: '<div></div>' } },
    ],
  })

  await made.push('/')
  await made.isReady()

  return made
}

function suppression(patch: Partial<CaseSuppression>): CaseSuppression {
  return {
    id: 17,
    caseId: 9041,
    caseKey: 'AccountId',
    caseKeyValue: 'Test1',
    overrideKey: 'IP',
    overrideKeyValue: '8.8.8.8',
    pathId: 2,
    reason: 'Customer confirmed travel',
    expiryDate: '2030-01-01T00:00:00Z',
    stateId: 2,
    standingId: 1,
    sourceId: 1,
    version: 1,
    approvalsRequired: 1,
    approvalsRecorded: 0,
    canDecide: false,
    canRetract: false,
    canResubmit: false,
    then: { countInCase: 3 },
    now: null,
    targets: [],
    transactions: [],
    approvals: [],
    createdUser: 'anna',
    createdDate: '2026-11-01T00:00:00Z',
    decidedUser: null,
    ...patch,
  } as unknown as CaseSuppression
}

async function mount(patch: Partial<CaseSuppression>): Promise<Harness> {
  harness = await mountWith(
    CaseSuppressionCard,
    { suppression: suppression(patch) },
    [],
    [await router()],
  )

  return harness
}

describe('CaseSuppressionCard', () => {
  it.each([
    [1, 'awaiting approval'],
    [3, 'rejected'],
  ])(
    'links an applied request whose override is at standing %i (%s) to the Overrides tab for its key and value',
    async (standingId) => {
      const mounted = await mount({ standingId })
      const link = mounted.byTestId('suppression-card-override')!

      expect(link.textContent!.trim()).toBe('Approval is on the Override page')
      expect(link.getAttribute('href')).toBe('/models?tab=overrides&key=IP&value=8.8.8.8')
    },
  )

  it('offers no link once the override is approved, and none for a request awaiting its own decision', async () => {
    expect((await mount({ standingId: 2 })).byTestId('suppression-card-override')).toBeNull()
    harness!.unmount()
    expect(
      (await mount({ stateId: 1, standingId: 1 })).byTestId('suppression-card-override'),
    ).toBeNull()
  })

  it('shows approval progress only for a request awaiting its own decision', async () => {
    expect((await mount({})).root.textContent).not.toContain('approvals')
    harness!.unmount()
    expect((await mount({ stateId: 1, approvalsRecorded: 0 })).root.textContent).toContain(
      '0 of 1 approvals',
    )
  })
})
