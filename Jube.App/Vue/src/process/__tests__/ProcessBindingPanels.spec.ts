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

import {afterEach, describe, expect, it, vi} from 'vitest'
import {mountWith, stubApi, type Harness} from '../../cases/checklist/__tests__/support'
import ProcessBindingPanels from '../ProcessBindingPanels.vue'
import {decisionsOf, kindAction, kindForm, kindMacro, kindStatus, kindWorkflow} from '../bindingApi'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: {queryKey: ['me-binding-panels-test'], queryFn: () => me()},
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

const guid = 'f2222222-2222-2222-2222-222222222222'

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

describe('decisionsOf', () => {
  it('offers each kind of entity the starts and decisions the server accepts', () => {
    expect(decisionsOf[kindForm]).toEqual([0, 6])
    expect(decisionsOf[kindMacro]).toEqual([0, 7])
    expect(decisionsOf[kindStatus]).toEqual([0, 2])
    expect(decisionsOf[kindWorkflow]).toEqual([1, 3, 4, 5])
    expect(decisionsOf[kindAction]).toEqual([0, 8])
  })
})

describe('ProcessBindingPanels', () => {
  it('asks for one binding per decision of a case workflow', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([['GET', /\/api\/ProcessBinding\/4\//, () => ({status: 204})]])
    harness = await mountWith(ProcessBindingPanels, {kind: kindWorkflow, guid})

    const asked = api.calls.filter((c) => c.path.startsWith('/api/ProcessBinding/4/')).map((c) => c.path)

    expect(asked).toHaveLength(4)

    for (const decision of [1, 3, 4, 5]) {
      expect(asked.some((path) => path.endsWith(`decision=${decision}`))).toBe(true)
    }
  })

  it('offers a form both its start and its decision', async () => {
    me.mockResolvedValue({userName: 'x', permissions: [85], landlord: false})
    api = stubApi([['GET', /\/api\/ProcessBinding\/1\//, () => ({status: 204})]])
    harness = await mountWith(ProcessBindingPanels, {kind: kindForm, guid})

    const asked = api.calls.filter((c) => c.path.startsWith('/api/ProcessBinding/1/')).map((c) => c.path)

    expect(asked.some((path) => path.endsWith('decision=0'))).toBe(true)
    expect(asked.some((path) => path.endsWith('decision=6'))).toBe(true)
  })
})
