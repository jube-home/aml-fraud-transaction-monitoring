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
import { QueryClient } from '@tanstack/vue-query'
import { mountWith, type Harness } from '../../cases/checklist/__tests__/support'
import { createQueryClient } from '../../api/queryClient'
import { queryKeys } from '../../api/queryKeys'
import type { ApprovalSource } from '../../approval/source'
import type { HistoryRow } from '../../approval/model'
import ApprovalPanel from '../ApprovalPanel.vue'

vi.mock('../DataGrid.vue', async () => ({
  default: (await import('../../test-support/gridStub')).gridStub(
    (action, row) => `approval-${action}-${row.version}`,
  ),
}))

let harness: Harness | undefined

afterEach(() => {
  harness?.unmount()
})

const pendingRow: HistoryRow = {
  version: 2,
  change: 'update',
  decision: 'awaiting',
  by: 'maker',
  when: '2026-11-20T09:00:00Z',
  note: '',
  returnNote: '',
  pending: true,
  currentRejected: false,
}

describe('ApprovalPanel repeated clicks', () => {
  it('sends one decision when Approve is pressed twice before the first answer', async () => {
    let release!: () => void
    const held = new Promise<void>((done) => {
      release = done
    })
    const decisions: string[] = []

    const source: ApprovalSource = {
      key: ['approval-test'],
      status: () =>
        Promise.resolve({
          kind: 1,
          entityId: 7,
          name: 'Thing',
          currentVersion: 2,
          effectiveVersion: 1,
          deleted: false,
          pending: true,
          rejected: false,
          makerUser: 'maker',
          approvalsRecorded: 0,
          approvalsRequired: 1,
          canApprove: true,
        }),
      history: () => Promise.resolve([]),
      versions: () => Promise.resolve([]),
      decide: async (action) => {
        decisions.push(action)
        await held
      },
      act: () => Promise.resolve(undefined),
      rows: () => [pendingRow],
    }

    harness = await mountWith(ApprovalPanel, { source })
    ;(harness.byTestId('approval-approve-2') as HTMLElement).click()
    await harness.settle()
    ;(harness.byTestId('approval-approve-2') as HTMLElement).click()
    await harness.settle()
    release()
    await harness.settle()

    expect(decisions).toEqual(['Approve'])
  })
})

describe('ApprovalPanel status', () => {
  const status = {
    kind: 1,
    entityId: 7,
    name: 'Thing',
    currentVersion: 2,
    effectiveVersion: 2,
    deleted: false,
    pending: false,
    rejected: false,
    makerUser: null,
    approvalsRecorded: 0,
    approvalsRequired: 0,
    canApprove: false,
  }

  it('shares the status another part of the page already holds for the same record and asks for it only once', async () => {
    const reads: number[] = []
    const client: QueryClient = createQueryClient()

    client.setQueryData(queryKeys.approvalStatus(1, 7), status)

    const source: ApprovalSource = {
      key: queryKeys.approval('/api/Thing', 7),
      statusKey: queryKeys.approvalStatus(1, 7),
      status: () => {
        reads.push(1)

        return Promise.resolve(status)
      },
      history: () => Promise.resolve([]),
      versions: () => Promise.resolve([]),
      decide: () => Promise.resolve(undefined),
      act: () => Promise.resolve(undefined),
    }

    harness = await mountWith(ApprovalPanel, { source }, [], [], client)

    expect(reads).toEqual([])
    expect(harness.byTestId('approval-panel')).not.toBeNull()
  })
})

describe('ApprovalPanel decisions', () => {
  const status = {
    kind: 1,
    entityId: 7,
    name: 'Thing',
    currentVersion: 2,
    effectiveVersion: 1,
    deleted: false,
    pending: true,
    rejected: false,
    makerUser: 'maker',
    approvalsRecorded: 0,
    approvalsRequired: 1,
    canApprove: true,
  }

  it.each([
    ['approve', { pending: true, currentRejected: false }],
    ['reject', { pending: true, currentRejected: false }],
    ['resubmit', { pending: false, currentRejected: true }],
    ['retract', { pending: false, currentRejected: true }],
  ])(
    'marks every pending list as stale after %s, so a hub left behind asks again',
    async (action, state) => {
      const client: QueryClient = createQueryClient()

      client.setQueryData(queryKeys.integrityPending(12), [{ entityId: 7 }])

      const source: ApprovalSource = {
        key: queryKeys.approval('/api/Thing', 7),
        statusKey: queryKeys.approvalStatus(1, 7),
        status: () => Promise.resolve(status),
        history: () => Promise.resolve([]),
        versions: () => Promise.resolve([]),
        decide: () => Promise.resolve(undefined),
        act: () => Promise.resolve(undefined),
        rows: () => [{ ...pendingRow, ...state }],
      }

      harness = await mountWith(ApprovalPanel, { source }, [], [], client)
      ;(harness.byTestId(`approval-${action}-2`) as HTMLElement).click()
      await harness.settle()

      expect(client.getQueryState(queryKeys.integrityPending(12))?.isInvalidated).toBe(true)
    },
  )
})
