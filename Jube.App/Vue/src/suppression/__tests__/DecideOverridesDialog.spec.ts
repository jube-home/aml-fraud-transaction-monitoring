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
import type { CaseDetail } from '../../cases/detail/types'
import DecideOverridesDialog from '../DecideOverridesDialog.vue'
import { useConfirmStore } from '../../stores/confirm'

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `approval-${action}-${row.version}`,
  ),
}))

const counts = { countInCase: 1, widerCountStateId: 2 }

const suppression = {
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
  canRetract: false,
  canResubmit: false,
  createdUser: 'sam',
  then: counts,
  now: null,
  targets: [{ id: 1, overrideKindId: 0, entityAnalysisModelName: 'Model', ruleName: null }],
  transactions: [],
  approvals: [],
}

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

async function mount(props: Record<string, unknown> = {}) {
  stub = stubApi([
    ['GET', /CaseSuppression\/ByCase\/9041/, () => ({ status: 200, body: [suppression] })],
    ['GET', /CaseSuppression\/5$/, () => ({ status: 200, body: suppression })],
    ['POST', /CaseSuppression\/Approve/, () => ({ status: 200, body: suppression })],
  ])

  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/:rest(.*)', component: { template: '<div></div>' } }],
  })

  await router.push('/')
  await router.isReady()

  harness = await mountWith(
    DecideOverridesDialog,
    {
      open: true,
      detail: { id: 9041 } as unknown as CaseDetail,
      canRequest: true,
      canForce: false,
      ...props,
    },
    ['close'],
    [router],
  )
  await harness.settle()
}

describe('DecideOverridesDialog', () => {
  it('lists the requests and expands the one that can be acted on', async () => {
    await mount()

    expect(harness!.byTestId('overrides-row-5')!.getAttribute('aria-expanded')).toBe('true')
    expect(harness!.byTestId('suppression-approval-reason')!.textContent).toContain('Shared office')

    harness!.byTestId('overrides-row-5')!.click()
    await harness!.settle()

    expect(harness!.byTestId('overrides-detail')).toBeNull()
  })

  it('approves through the decision card, reads the list again and closes', async () => {
    await mount({ initialId: 5 })

    harness!.byTestId('suppression-approve-5')!.click()
    await harness!.settle()

    const post = stub!.calls.find((call) => call.method === 'POST')

    expect(post!.path).toBe('/api/CaseSuppression/Approve')
    expect(post!.body).toMatchObject({ id: 5 })
    expect(stub!.calls.filter((call) => call.path.includes('ByCase')).length).toBeGreaterThan(1)
    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })

  it('opens on the request a deep link names and shows its decision card', async () => {
    await mount({ initialId: 5 })

    expect(harness!.byTestId('overrides-row-5')!.getAttribute('aria-expanded')).toBe('true')
    expect(harness!.byTestId('suppression-note-5')).not.toBeNull()
  })

  it('hides New request without the permission, even when asked to start there', async () => {
    await mount({ canRequest: false, start: 'new' })

    expect(harness!.byTestId('overrides-requests')).not.toBeNull()
    expect(harness!.byTestId('overrides-new')).toBeNull()
  })

  it('opens the wizard with its buttons in the footer', async () => {
    await mount({ start: 'new' })

    expect(harness!.byTestId('suppress-wizard')).not.toBeNull()
    expect(harness!.byTestId('suppress-next')!.closest('footer')).not.toBeNull()
    expect((harness!.byTestId('suppress-next') as HTMLButtonElement).disabled).toBe(true)
  })

  it('asks before closing over a typed decision note', async () => {
    await mount({ initialId: 5 })

    const note = harness!.byTestId('suppression-note-5') as HTMLInputElement
    note.value = 'Checked with the branch'
    note.dispatchEvent(new Event('input', { bubbles: true }))
    await harness!.settle()
    harness!.byTestId('overrides-cancel')!.click()
    await harness!.settle()

    const confirm = useConfirmStore(harness!.pinia)

    expect(confirm.request).toBeDefined()
    expect(harness!.mounted.emitted.close).toBeUndefined()

    confirm.answer(true)
    await harness!.settle()

    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })

  it('closes without asking when nothing was typed', async () => {
    await mount({ initialId: 5 })

    harness!.byTestId('overrides-cancel')!.click()
    await harness!.settle()

    expect(useConfirmStore(harness!.pinia).request).toBeUndefined()
    expect(harness!.mounted.emitted.close).toHaveLength(1)
  })
})
