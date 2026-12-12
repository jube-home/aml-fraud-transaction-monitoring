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
import { createMemoryHistory, createRouter } from 'vue-router'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import CasesApprovalsPanel from '../../cases/CasesApprovalsPanel.vue'

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action) => `approvals-${action}`,
  ),
}))

function row(id: number, patch: Record<string, unknown> = {}) {
  return {
    id,
    caseId: 9000 + id,
    overrideKey: 'IpAddress',
    overrideKeyValue: `10.0.0.${id}`,
    createdUser: 'sam',
    createdDate: new Date().toISOString(),
    canDecide: true,
    canApprove: true,
    canRetract: false,
    targets: [],
    ...patch,
  }
}

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(rows: object[]) {
  stub = stubApi([
    ['POST', /CaseSuppression\/Awaiting\/Search/, () => ({ status: 200, body: rows })],
  ])

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/:rest(.*)', component: { template: '<div></div>' } }],
  })

  await router.push('/')
  await router.isReady()

  harness = await mountWith(CasesApprovalsPanel, {}, [], [router])
  await harness.settle()
}

describe('CasesApprovalsPanel', () => {
  it('says what the viewer can do with each request, from the server fields', async () => {
    await mount([
      row(1),
      row(2, { canApprove: false, applyBlockId: 4 }),
      row(3, { canDecide: false, canApprove: false, canRetract: true, decideBlockId: 3 }),
      row(4, { canDecide: false, canApprove: false, decideBlockId: 4 }),
    ])

    const youCan = (id: number) =>
      harness!.root
        .querySelector(`[data-testid="grid-row-${id}"] [data-field="youCan"]`)
        ?.textContent?.trim()

    expect(youCan(1)).toBe('Approve or reject')
    expect(youCan(2)).toBe('Reject only')
    expect(youCan(3)).toBe('Yours, retract')
    expect(youCan(4)).toBe('Nothing')
  })

  it('states the hint without promising requests of other people only', async () => {
    await mount([])

    expect(harness!.root.textContent).toContain(
      'Model override requests waiting for a decision. You cannot decide your own.',
    )
  })
})
