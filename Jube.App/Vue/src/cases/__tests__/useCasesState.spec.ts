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

import { beforeEach, describe, expect, it, vi } from 'vitest'
import { reactive } from 'vue'

const route = vi.hoisted(() => ({ query: {} as Record<string, unknown> }))
const router = vi.hoisted(() => ({ push: vi.fn(), replace: vi.fn() }))

vi.mock('vue-router', () => ({
  useRoute: () => reactive(route),
  useRouter: () => router,
}))

import { defaultState } from '../pageState'
import { useCasesState } from '../useCasesState'

const workflow = '11111111-1111-1111-1111-111111111111'

beforeEach(() => {
  route.query = {}
  router.push.mockReset()
  router.replace.mockReset()
})

describe('useCasesState', () => {
  it('reads the default state from an empty query', () => {
    expect(useCasesState().state.value).toEqual(defaultState)
  })

  it('reads the workflow and tab from the query', () => {
    route.query = { wf: workflow, tab: 'health' }

    const { state } = useCasesState()

    expect(state.value.workflow).toBe(workflow)
    expect(state.value.tab).toBe('health')
  })

  it('pushes a new history entry by default', () => {
    useCasesState().go({ ...defaultState, tab: 'quality' })

    expect(router.push).toHaveBeenCalledTimes(1)
    expect(router.replace).not.toHaveBeenCalled()
    expect(router.push.mock.calls[0]![0]).toHaveProperty('query')
  })

  it('replaces the current entry when asked to', () => {
    useCasesState().go({ ...defaultState, tab: 'quality' }, true)

    expect(router.replace).toHaveBeenCalledTimes(1)
    expect(router.push).not.toHaveBeenCalled()
  })
})
