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
import UnlinkedTrainedModels from '../UnlinkedTrainedModels.vue'

vi.mock('vue-router', async (original) => ({
  ...(await original<typeof import('vue-router')>()),
  RouterLink: { render: () => null },
}))

let harness: Harness | undefined
let stub: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  stub?.restore()
  vi.restoreAllMocks()
})

const me = {
  userName: 'alex',
  landlord: false,
  permissions: [6],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

function model(patch: object): object {
  return {
    kindId: 3,
    modelGuid: 'u1',
    name: 'Unlinked',
    recorded: false,
    ownerUser: null,
    riskTierId: null,
    nextReviewDate: null,
    reviewStatusId: 5,
    parentModelGuid: null,
    ...patch,
  }
}

function stubbed(inventory: () => { status: number; body?: unknown }, permissions = [6]) {
  return stubApi([
    ['GET', /^\/api\/Me$/, () => ({ status: 200, body: { ...me, permissions } })],
    ['GET', /^\/api\/ModelGovernance$/, inventory],
    ['GET', /\/api\/ModelGovernance\/ByKindIdModelGuid\//, () => ({ status: 200, body: null })],
    ['GET', /\/api\/ModelGovernance\/Owners$/, () => ({ status: 200, body: [] })],
  ])
}

describe('UnlinkedTrainedModels', () => {
  it('shows nothing while the inventory is loading and lists it once loaded', async () => {
    stub = stubbed(() => ({ status: 200, body: [model({})] }))

    const answer = globalThis.fetch
    let release: () => void = () => undefined
    const gate = new Promise<void>((resolve) => (release = resolve))

    globalThis.fetch = (async (input: RequestInfo | URL, init?: RequestInit) => {
      if (String(input) === '/api/ModelGovernance') await gate

      return answer(input, init)
    }) as typeof fetch

    harness = await mountWith(UnlinkedTrainedModels, {})

    expect(harness.byTestId('unlinked-trained-models')).toBeNull()

    release()
    await harness.settle()
    await harness.settle()

    expect(harness.byTestId('unlinked-trained-models')).not.toBeNull()
  })

  it('shows nothing when every trained model is linked or none is a trained model', async () => {
    stub = stubbed(() => ({
      status: 200,
      body: [
        model({ modelGuid: 'a', parentModelGuid: 'm1' }),
        model({ modelGuid: 'b', kindId: 1 }),
        model({ modelGuid: 'c', kindId: 2 }),
      ],
    }))
    harness = await mountWith(UnlinkedTrainedModels, {})
    await harness.settle()
    await harness.settle()

    expect(harness.byTestId('unlinked-trained-models')).toBeNull()
  })

  it('lists only the trained models with no parent model and opens one', async () => {
    stub = stubbed(() => ({
      status: 200,
      body: [
        model({ modelGuid: 'u1', name: 'Orphan one' }),
        model({ modelGuid: 'u2', name: 'Orphan two' }),
        model({ modelGuid: 'l1', name: 'Linked', parentModelGuid: 'm1' }),
        model({ modelGuid: 'r1', name: 'A rule model', kindId: 1 }),
      ],
    }))
    harness = await mountWith(UnlinkedTrainedModels, {})
    await harness.settle()
    await harness.settle()

    const text = harness.byTestId('unlinked-trained-models')!.textContent ?? ''

    expect(text).toContain('Orphan one')
    expect(text).toContain('Orphan two')
    expect(text).not.toContain('Linked')
    expect(text).not.toContain('A rule model')
    expect(harness.byTestId('unlinked-open-u1')).not.toBeNull()
    expect(harness.byTestId('unlinked-open-l1')).toBeNull()

    harness.byTestId('unlinked-open-u1')!.click()
    await harness.settle()

    expect(stub.calls.some((call) => /ByKindIdModelGuid\/3\/u1$/.test(call.path))).toBe(true)
  })

  it('does not ask for the inventory without the governance permission', async () => {
    stub = stubbed(() => ({ status: 200, body: [model({})] }), [1])
    harness = await mountWith(UnlinkedTrainedModels, {})
    await harness.settle()
    await harness.settle()

    expect(harness.byTestId('unlinked-trained-models')).toBeNull()
    expect(stub.calls.some((call) => call.path === '/api/ModelGovernance')).toBe(false)
  })
})
