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

import { ref } from 'vue'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { runInQueryApp, settleQueries, type QueryApp } from '../../../test-support/runInQueryApp'
import { item, view } from './support'

const get = vi.hoisted(() => vi.fn())
const history = vi.hoisted(() => vi.fn())

vi.mock('../api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../api')>()),
  checklistApi: { get, history },
}))

import { useCaseChecklist, useCaseChecklistHistory, useChecklistGate } from '../useCaseChecklist'

let mounted: QueryApp<unknown> | undefined

beforeEach(() => {
  get.mockReset()
  history.mockReset()
})

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
})

describe('useCaseChecklist', () => {
  it('loads the checklist of the case', async () => {
    get.mockResolvedValue(view([item()]))

    const app = runInQueryApp(() => useCaseChecklist(ref(9041)))
    mounted = app
    await settleQueries()

    expect(get).toHaveBeenCalledWith(9041)
    expect(app.result.data.value?.caseId).toBe(9041)
  })

  it('surfaces a failure as an error without retrying', async () => {
    get.mockRejectedValue(new Error('refused'))

    const app = runInQueryApp(() => useCaseChecklist(ref(1)))
    mounted = app
    await settleQueries()

    expect(get).toHaveBeenCalledTimes(1)
    expect(app.result.isError.value).toBe(true)
  })
})

describe('useCaseChecklistHistory', () => {
  it('does not load the history while it is not wanted', async () => {
    const app = runInQueryApp(() => useCaseChecklistHistory(ref(7), ref(false)))
    mounted = app
    await settleQueries()

    expect(history).not.toHaveBeenCalled()
  })

  it('loads the history once it is wanted', async () => {
    history.mockResolvedValue([])
    const wanted = ref(false)

    const app = runInQueryApp(() => useCaseChecklistHistory(ref(7), wanted))
    mounted = app
    wanted.value = true
    await settleQueries()

    expect(history).toHaveBeenCalledWith(7)
    expect(app.result.data.value).toEqual([])
  })
})

describe('useChecklistGate', () => {
  it('blocks and offers an override when an item is open and the viewer may override', async () => {
    get.mockResolvedValue(view([item({ name: 'Record an investigation note' })]))

    const app = runInQueryApp(() =>
      useChecklistGate(ref(9041), ref({ open: true, mine: false, permitted: true })),
    )
    mounted = app
    await settleQueries()

    expect(app.result.gate.value.names).toEqual(['Record an investigation note'])
    expect(app.result.gate.value.blocked).toBe(true)
    expect(app.result.gate.value.canOverride).toBe(true)
  })

  it('does not block when the case is not open', async () => {
    get.mockResolvedValue(view([item()]))

    const app = runInQueryApp(() =>
      useChecklistGate(ref(9041), ref({ open: false, mine: false, permitted: true })),
    )
    mounted = app
    await settleQueries()

    expect(app.result.gate.value.blocked).toBe(false)
    expect(app.result.gate.value.names).toEqual([])
  })
})
