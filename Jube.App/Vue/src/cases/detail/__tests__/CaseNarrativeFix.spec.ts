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
import { mountWith, stubApi, type Harness } from '../../checklist/__tests__/support'
import CaseNarrativeBand from '../CaseNarrativeBand.vue'
import type { CaseNoteEntry } from '../types'

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
  harness = undefined
  stub = undefined
})

function narrative(overrides: Partial<CaseNoteEntry> = {}): CaseNoteEntry {
  return {
    id: 1,
    caseId: 7,
    createdDate: '2026-11-18T10:00:00Z',
    createdUser: 'Administrator',
    note: 'On 18 November a payment was made.',
    action: null,
    priority: null,
    sourceId: 3,
    kindId: 2,
    version: 1,
    ...overrides,
  }
}

const me = { userName: 'sam', permissions: [1] }

function routes(available = true, permissions = [1]) {
  return stubApi([
    ['GET', /^\/api\/Me/, () => ({ status: 200, body: { ...me, permissions } })],
    [
      'GET',
      /^\/api\/CaseNote\/NarrativeRefresh$/,
      () => ({ status: 200, body: { available, queued: false, outcome: '' } }),
    ],
    ['POST', /^\/api\/CaseNote\/NarrativeFix$/, () => ({ status: 200, body: {} })],
    [
      'POST',
      /^\/api\/CaseNote\/NarrativeRefresh$/,
      () => ({ status: 200, body: { available: true, queued: true, outcome: '' } }),
    ],
  ])
}

describe('approving and fixing a narrative', () => {
  it('offers Approve and fix on an unapproved narrative and posts the fix', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, { notes: [narrative()], caseId: 7 })

    expect(harness.byTestId('case-narrative-unapproved')).not.toBeNull()
    expect(harness.byTestId('case-narrative-unfix')).toBeNull()

    ;(harness.byTestId('case-narrative-fix') as HTMLButtonElement).click()
    await harness.settle()

    const call = stub.calls.find((c) => c.path === '/api/CaseNote/NarrativeFix')

    expect(call?.body).toEqual({ id: 1, fixed: true })
  })

  it('shows the fixed badge and Unfix on a fixed narrative and posts the unfix', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      notes: [narrative({ fixedUser: 'ann', fixedDate: '2026-11-19T10:00:00Z' })],
      caseId: 7,
    })

    expect(harness.byTestId('case-narrative-fixed')?.textContent).toContain('ann')
    expect(harness.byTestId('case-narrative-fix')).toBeNull()

    ;(harness.byTestId('case-narrative-unfix') as HTMLButtonElement).click()
    await harness.settle()

    expect(stub.calls.find((c) => c.path === '/api/CaseNote/NarrativeFix')?.body).toEqual({
      id: 1,
      fixed: false,
    })
  })

  it('lets an earlier version be fixed', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      notes: [narrative({ id: 1 }), narrative({ id: 2, version: 2 })],
      caseId: 7,
    })

    ;(harness.byTestId('case-narrative-fix-earlier') as HTMLButtonElement).click()
    await harness.settle()

    expect(stub.calls.find((c) => c.path === '/api/CaseNote/NarrativeFix')?.body).toEqual({
      id: 1,
      fixed: true,
    })
  })

  it('hides the fix and refresh buttons from someone without the case permission', async () => {
    stub = routes(true, [])
    harness = await mountWith(CaseNarrativeBand, { notes: [narrative()], caseId: 7 })

    expect(harness.byTestId('case-narrative')).not.toBeNull()
    expect(harness.byTestId('case-narrative-fix')).toBeNull()
    expect(harness.byTestId('case-narrative-refresh')).toBeNull()
  })
})

describe('the headline narrative band', () => {
  it('shows the fixed narrative rather than the newest', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      notes: [
        narrative({
          id: 1,
          note: 'Approved text.',
          fixedUser: 'ann',
          fixedDate: '2026-11-19T10:00:00Z',
        }),
        narrative({ id: 2, version: 2, note: 'Newer text.' }),
      ],
    })

    expect(harness.byTestId('case-narrative-text')?.textContent).toContain('Approved text.')
    expect(harness.byTestId('case-narrative-fixed')).not.toBeNull()
  })

  it('shows the latest narrative marked not yet approved when none is fixed', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      notes: [narrative()],
    })

    expect(harness.byTestId('case-narrative-unapproved')).not.toBeNull()
  })

  it('says nothing at all when the Workflow has narrative off and the case has none', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, { caseId: 7, narrativeEnabled: false, notes: [] })

    expect(harness.root.querySelector('[data-testid^="case-narrative"]')).toBeNull()
  })

  it('says nothing for a closed case that never had one', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      closed: true,
      notes: [],
    })

    expect(harness.root.querySelector('[data-testid^="case-narrative"]')).toBeNull()
  })

  it('offers Refresh narrative now when Ask Jooby is available and queues the case', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      notes: [narrative()],
    })

    ;(harness.byTestId('case-narrative-refresh') as HTMLButtonElement).click()
    await harness.settle()

    expect(
      stub.calls.find((c) => c.method === 'POST' && c.path === '/api/CaseNote/NarrativeRefresh')
        ?.body,
    ).toEqual({
      caseId: 7,
    })
  })

  it('does not offer Refresh when Ask Jooby is not available', async () => {
    stub = routes(false)
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      notes: [narrative()],
    })

    expect(harness.byTestId('case-narrative-band')).not.toBeNull()
    expect(harness.byTestId('case-narrative-refresh')).toBeNull()
  })

  it('says one will be written, with Refresh, for an open case that has none yet', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      closed: false,
      notes: [],
    })

    expect(harness.byTestId('case-narrative-band-waiting')?.textContent).toContain(
      'on its next cycle',
    )
    expect(harness.byTestId('case-narrative-refresh')).not.toBeNull()
  })

  it('carries the whole card, with the earlier versions and the read only sentence', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      notes: [narrative({ id: 1 }), narrative({ id: 2, version: 2, askJoobyConversationId: 4 })],
    })

    expect(harness.byTestId('case-narrative-earlier')).not.toBeNull()
    expect(harness.byTestId('case-narrative-source')?.textContent).toContain('Ask Jooby')
    expect(harness.byTestId('case-narrative-readonly')?.textContent).toContain(
      'Written by AskJooby',
    )
  })

  it('labels demonstration text as not written by a model', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      notes: [narrative({ sourceId: 2 })],
    })

    expect(harness.byTestId('case-narrative-source')?.textContent).toContain('Demonstration text')
    expect(harness.byTestId('case-narrative-readonly')?.textContent).toContain(
      'not written by a model',
    )
    expect(harness.byTestId('case-narrative-readonly')?.textContent).not.toContain(
      'Written by AskJooby',
    )
  })

  it('does not show the narrative of another case of the same key', async () => {
    stub = routes()
    harness = await mountWith(CaseNarrativeBand, {
      caseId: 7,
      narrativeEnabled: true,
      closed: true,
      notes: [narrative({ caseId: 9 })],
    })

    expect(harness.byTestId('case-narrative')).toBeNull()
  })
})
