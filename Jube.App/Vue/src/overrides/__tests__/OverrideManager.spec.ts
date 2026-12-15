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
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import type { RecordedGrid } from '../../test-support/recordingGrid'
import OverrideManager from '../OverrideManager.vue'

const grids = vi.hoisted(() => [] as RecordedGrid[])

vi.mock('../../components/DataGrid.vue', async () => {
  const { recordingGrid } = await import('../../test-support/recordingGrid')

  return { default: recordingGrid(grids) }
})

vi.mock('../OverrideRuleGrid.vue', async () => {
  const { defineComponent: define, h: render } = await import('vue')

  return { default: define({ setup: () => () => render('div') }) }
})

const me = vi.fn()

vi.mock('../../auth/me', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-override-manager-test'], queryFn: () => me() },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  grids.length = 0
})

describe('OverrideManager', () => {
  it('offers a key held by more than one model once', async () => {
    installDialogStubs()
    api = stubApi([
      [
        'GET',
        /ByOverrideKey/,
        () => ({ status: 200, body: [{ name: 'Account' }, { name: 'IP' }, { name: 'Account' }] }),
      ],
    ])
    harness = await mountWith(OverrideManager, {})

    const options = harness.byTestId('override-key')!.querySelectorAll('option')

    expect([...options].map((option) => option.value)).toEqual(['', 'Account', 'IP'])
  })

  const pending = (scopeKey: string, scopeValue: string) => ({
    kind: 22,
    entityId: 1,
    name: `${scopeKey} = ${scopeValue}`,
    version: 1,
    deleted: false,
    makerUser: 'maker',
    parentId: null,
    scopeKey,
    scopeValue,
  })

  async function mountScoped(permissions: number[]) {
    installDialogStubs()
    me.mockResolvedValue({ landlord: false, permissions })
    api = stubApi([
      ['GET', /PendingByKind\?kind=22/, () => ({ status: 200, body: [pending('Account', 'A1')] })],
      ['GET', /PendingByKind\?kind=23/, () => ({ status: 200, body: [pending('Account', 'A1')] })],
      [
        'POST',
        /ApproveOverrides/,
        () => ({ status: 200, body: { approved: 1, refusals: ['Account = A1: you made it'] } }),
      ],
    ])
    harness = await mountWith(OverrideManager, {
      overrideKey: 'Account',
      overrideKeyValue: 'A1',
      showSelector: false,
    })
    await harness.settle()
  }

  it('offers to approve everything awaiting under the key and value, and says what was refused', async () => {
    await mountScoped([2, 44])

    expect(harness!.byTestId('override-approve-all-count')!.textContent).toContain('2')

    harness!.byTestId('override-approve-all')!.click()
    await harness!.settle()

    const sent = api!.calls.find((call) => call.path.includes('ApproveOverrides'))!

    expect(sent.body).toEqual({ overrideKey: 'Account', overrideKeyValue: 'A1' })
    expect(harness!.byTestId('override-approve-all-refusals')!.textContent).toContain('you made it')
  })

  it('carries the key and value in the models card and marks the model holding the pending override', async () => {
    installDialogStubs()
    me.mockResolvedValue({ landlord: false, permissions: [2, 44] })
    const model = (entityAnalysisModelId: number, name: string) => ({
      name,
      entityAnalysisModelId,
      entityAnalysisModelGuid: `guid-${entityAnalysisModelId}`,
      hasOverride: false,
      overrideKind: 0,
      deleteExpiryDate: null,
      overrideId: 0,
      pendingRemoval: false,
    })
    api = stubApi([
      [
        'GET',
        /PendingByKind\?kind=23/,
        () => ({ status: 200, body: [{ ...pending('Account', 'A1'), kind: 23, modelId: 7 }] }),
      ],
      ['GET', /PendingByKind\?kind=22/, () => ({ status: 200, body: [] })],
      [
        'GET',
        /GetEntityAnalysisModelOverrideQuery\?/,
        () => ({ status: 200, body: [model(7, 'Holding'), model(8, 'Clear')] }),
      ],
    ])
    harness = await mountWith(OverrideManager, { overrideKey: 'Account', overrideKeyValue: 'A1' })
    await harness.settle()

    expect(harness.byTestId('override-key')).toBeNull()
    expect(harness.byTestId('override-context-key')!.textContent).toContain('Account')
    expect(harness.byTestId('override-context-value')!.textContent).toContain('A1')

    const awaiting = Object.fromEntries(
      grids.at(-1)!.rows.map((row) => [row.name as string, row.awaiting]),
    )

    expect(grids.at(-1)!.columns.map((column) => column.field)).toContain('awaiting')
    expect(awaiting).toEqual({ Holding: 1, Clear: 0 })
  })

  it('offers no approve all to a person who may not approve', async () => {
    await mountScoped([2])

    expect(harness!.byTestId('override-approve-all')).toBeNull()
  })
})
