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
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import AskJoobyAnalyticsInstances from '../AskJoobyAnalyticsInstances.vue'

vi.mock('../../components/DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `instance-${action}-${row.id}`,
  ),
}))

vi.mock('../AskJoobyAnalyticsModels.vue', () => ({ default: { render: () => null } }))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  stub?.restore()
})

function gated(pattern: RegExp): () => void {
  const base = globalThis.fetch
  let release!: () => void
  const held = new Promise<void>((done) => {
    release = done
  })

  globalThis.fetch = (async (input: RequestInfo | URL, init?: RequestInit) => {
    if (pattern.test(String(input))) await held

    return base(input, init)
  }) as typeof fetch

  return release
}

function instance(id: number): Record<string, unknown> {
  return {
    id,
    guid: `00000000-0000-0000-0000-00000000000${id}`,
    name: `Instance ${id}`,
    entityAnalysisModelId: 7,
    responsePayload: false,
    reportTable: false,
    active: true,
    createdUser: 'maker',
    createdDate: '2026-11-20T09:00:00Z',
    deletedUser: null,
    version: 2,
  }
}

function status(id: number): Record<string, unknown> {
  return {
    kind: 1,
    entityId: id,
    currentVersion: 2,
    effectiveVersion: 1,
    pending: false,
    rejected: true,
    canApprove: false,
    makerUser: 'maker',
    approvalsRecorded: 0,
    approvalsRequired: 1,
    note: null,
    returnedNote: 'Needs another look',
  }
}

async function mount(): Promise<Harness> {
  stub = stubApi([
    [
      'GET',
      /\/api\/AskJoobyAnalyticsInstance/,
      () => ({ status: 200, body: [instance(3), instance(4)] }),
    ],
    [
      'GET',
      /\/api\/EntityAnalysisModel/,
      () => ({ status: 200, body: [{ id: 7, name: 'Payments' }] }),
    ],
    [
      'POST',
      /\/api\/EntityApproval\/ValueStatus$/,
      () => ({ status: 200, body: [status(3), status(4)] }),
    ],
    [
      'POST',
      /\/api\/AskJoobyAnalyticsInstance\/\d+\/(Retract|Resubmit)$/,
      () => ({ status: 200, body: {} }),
    ],
  ])

  return mountWith(AskJoobyAnalyticsInstances, {
    canSetActive: true,
    canDelete: true,
    canDeleteAllocated: true,
  })
}

function press(testId: string): void {
  ;(harness!.byTestId(testId) as HTMLElement).click()
}

function posted(action: string): string[] {
  return stub!.calls
    .filter((call) => call.method === 'POST' && call.path.endsWith(`/${action}`))
    .map((call) => call.path)
}

describe('AskJoobyAnalyticsInstances repeated clicks', () => {
  it('sends one retraction when Retract is pressed twice before the first answer', async () => {
    harness = await mount()
    const release = gated(/\/AskJoobyAnalyticsInstance\/3\/Retract$/)

    press('instance-retract-3')
    await harness.settle()
    press('instance-retract-3')
    await harness.settle()
    release()
    await harness.settle()

    expect(posted('Retract')).toEqual(['/api/AskJoobyAnalyticsInstance/3/Retract'])
  })

  it('sends one resubmission when Resubmit is pressed twice before the first answer', async () => {
    harness = await mount()
    const release = gated(/\/AskJoobyAnalyticsInstance\/3\/Resubmit$/)

    press('instance-resubmit-3')
    await harness.settle()
    press('instance-resubmit-3')
    await harness.settle()
    release()
    await harness.settle()

    expect(posted('Resubmit')).toEqual(['/api/AskJoobyAnalyticsInstance/3/Resubmit'])
  })

  it('sends a retraction again once the first one has been answered', async () => {
    harness = await mount()

    press('instance-retract-3')
    await harness.settle()
    press('instance-retract-3')
    await harness.settle()

    expect(posted('Retract')).toEqual([
      '/api/AskJoobyAnalyticsInstance/3/Retract',
      '/api/AskJoobyAnalyticsInstance/3/Retract',
    ])
  })
})
