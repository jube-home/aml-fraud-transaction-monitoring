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
import { mountWith, stubApi, type Harness } from '../checklist/__tests__/support'
import CasesSupervisionPanel from '../CasesSupervisionPanel.vue'

const push = vi.fn()

vi.mock('vue-router', async (original) => ({
  ...(await original<typeof import('vue-router')>()),
  useRoute: () => ({ query: {}, params: {}, name: 'cases', path: '/cases' }),
  useRouter: () => ({ push, replace: vi.fn() }),
}))

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `${action}-${String(row.caseId)}`,
  ),
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

describe('CasesSupervisionPanel', () => {
  it('opens the case itself from a stuck lock', async () => {
    stub = stubApi([
      [
        'POST',
        /CaseSupervision\/Workload/,
        () => ({ status: 200, body: { held: 1, unassigned: 0, analysts: [] } }),
      ],
      [
        'POST',
        /CaseSupervision\/StuckLocks/,
        () => ({
          status: 200,
          body: [{ caseId: 1498, idleMinutes: 500, lastActivityDate: '2026-12-01T00:00:00Z' }],
        }),
      ],
    ])
    harness = await mountWith(CasesSupervisionPanel, { workflow: 'w1' })
    await harness.settle()
    ;(harness.byTestId('open-1498') as HTMLButtonElement).click()

    expect(push).toHaveBeenCalledWith({ name: 'caseDetail', params: { caseId: 1498 } })
  })
})
