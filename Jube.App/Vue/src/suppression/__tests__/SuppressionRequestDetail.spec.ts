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

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createMemoryHistory, createRouter } from 'vue-router'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import SuppressionRequestDetail from '../SuppressionRequestDetail.vue'

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `approval-${action}-${row.version}`,
  ),
}))

const counts = { countInCase: 1, widerCountStateId: 2 }

function request(patch: Record<string, unknown> = {}) {
  return {
    id: 5,
    caseId: 9041,
    overrideKey: 'IpAddress',
    overrideKeyValue: '10.0.0.1',
    reason: 'Shared office',
    expiryDate: '2099-12-02T00:00:00Z',
    stateId: 1,
    standingId: 1,
    version: 1,
    approvalsRequired: 1,
    approvalsRecorded: 0,
    canDecide: true,
    canApprove: true,
    decideBlockId: 0,
    applyBlockId: 0,
    applyBlockPermissionId: null,
    canRetract: false,
    canResubmit: false,
    createdUser: 'sam',
    then: counts,
    now: null,
    targets: [{ id: 1, overrideKindId: 0, entityAnalysisModelName: 'Model', ruleName: null }],
    transactions: [],
    approvals: [],
    ...patch,
  }
}

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(patch: Record<string, unknown> = {}) {
  stub = stubApi([
    ['GET', /CaseSuppression\/5$/, () => ({ status: 200, body: request(patch) })],
    ['POST', /CaseSuppression\/(Approve|Reject)$/, () => ({ status: 200, body: request(patch) })],
  ])

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/:rest(.*)', component: { template: '<div></div>' } }],
  })

  await router.push('/')
  await router.isReady()

  harness = await mountWith(SuppressionRequestDetail, { id: 5 }, ['decided'], [router])
  await harness.settle()
}

function text(testId: string): string {
  return (harness!.byTestId(testId)?.textContent ?? '').replace(/[\u2066-\u2069]/g, '')
}

describe('SuppressionRequestDetail', () => {
  it('shows no line and both decisions for a healthy request', async () => {
    await mount()

    expect(harness!.byTestId('suppression-cannot-decide')).toBeNull()
    expect(harness!.byTestId('suppression-apply-blocked')).toBeNull()
    expect(harness!.byTestId('suppression-approve-5')).not.toBeNull()
    expect(harness!.byTestId('suppression-reject-5')).not.toBeNull()
    expect((harness!.byTestId('suppression-approve-5') as HTMLButtonElement).disabled).toBe(false)
    expect(harness!.byTestId('approval-approve-1')).toBeNull()
    expect(harness!.byTestId('approval-reject-1')).toBeNull()
  })

  it('draws the decision card first, then what changed, then the approval trail', async () => {
    await mount()

    const order = ['suppression-note-5', 'suppression-what-changed', 'approval-panel'].map((id) =>
      harness!.byTestId(id)!,
    )

    expect(order.every((node) => node !== null)).toBe(true)
    expect(
      order[0]!.compareDocumentPosition(order[1]!) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy()
    expect(
      order[1]!.compareDocumentPosition(order[2]!) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy()
    expect(text('suppression-what-changed')).toContain('Shared office')
    expect(text('suppression-approval-changes')).toContain('Model')
  })

  it.each([
    ['approve', 'Approve', 'suppression-approve-5'],
    ['reject', 'Reject', 'suppression-reject-5'],
  ])('sends the id, note and expiry on %s and says it is decided', async (_name, path, id) => {
    await mount()

    const note = harness!.byTestId('suppression-note-5') as HTMLInputElement

    note.value = 'Looks right'
    note.dispatchEvent(new Event('input', { bubbles: true }))
    harness!.byTestId(id)!.click()
    await harness!.settle()

    const post = stub!.calls.find((call) => call.method === 'POST')

    expect(post!.path).toBe(`/api/CaseSuppression/${path}`)
    expect(post!.body).toMatchObject({ id: 5, note: 'Looks right', expiryDate: expect.any(String) })
    expect(harness!.mounted.emitted.decided).toHaveLength(1)
  })

  it.each([
    [1, 'already been decided or withdrawn'],
    [2, 'lapsed or its expiry has passed'],
    [3, 'You made this request'],
    [4, 'You have approved this version'],
    [5, 'do not hold the Approve Case Suppressions permission'],
  ])('says why the caller cannot decide (reason %i)', async (decideBlockId, sentence) => {
    await mount({ canDecide: false, canApprove: false, decideBlockId })

    expect(text('suppression-cannot-decide')).toContain(sentence)
    expect(harness!.byTestId('suppression-approve-5')).toBeNull()
    expect(harness!.byTestId('suppression-reject-5')).toBeNull()
    expect(harness!.byTestId('suppression-note-5')).toBeNull()
    expect(harness!.byTestId('suppression-what-changed')).not.toBeNull()
  })

  it('shows no reason for a request that is no longer pending', async () => {
    await mount({
      stateId: 2,
      standingId: 2,
      canDecide: false,
      canApprove: false,
      decideBlockId: 1,
    })

    expect(harness!.byTestId('suppression-cannot-decide')).toBeNull()
  })

  it.each([
    [1, null, 'sam made this request but is not a user here'],
    [2, null, 'sam made this request but is locked or switched off'],
    [3, null, 'sam made this request but is working in another tenant'],
    [4, 2, 'no longer holds Read Write Suppression (permission 2)'],
    [4, 62, 'no longer holds Apply Force Override (permission 62)'],
  ])(
    'disables Approve with the server reason and keeps Reject when the maker cannot apply (%i, %s)',
    async (applyBlockId, applyBlockPermissionId, sentence) => {
      await mount({ canApprove: false, applyBlockId, applyBlockPermissionId })

      expect(text('suppression-approve-blocked-5')).toContain(sentence)
      expect((harness!.byTestId('suppression-approve-5') as HTMLButtonElement).disabled).toBe(true)
      expect(
        harness!.byTestId('suppression-approve-5')!.title.replace(/[\u2066-\u2069]/g, ''),
      ).toContain(sentence)
      expect((harness!.byTestId('suppression-reject-5') as HTMLButtonElement).disabled).toBe(false)
    },
  )

  it('keeps the apply warning from a caller who cannot decide', async () => {
    await mount({ canDecide: false, canApprove: false, decideBlockId: 3, applyBlockId: 1 })

    expect(harness!.byTestId('suppression-approve-blocked-5')).toBeNull()
    expect(harness!.byTestId('suppression-note-5')).toBeNull()
  })
})
