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
import { runInQueryApp, settleQueries, type QueryApp } from '../../test-support/runInQueryApp'

const caseCompletions = vi.hoisted(() => vi.fn())

vi.mock('../../filterBuilder/api', () => ({ filterBuilderApi: { caseCompletions } }))

import { useFindFields } from '../useFindFields'

let mounted: QueryApp<unknown> | undefined

beforeEach(() => {
  caseCompletions.mockReset()
})

afterEach(() => {
  mounted?.unmount()
  mounted = undefined
})

describe('useFindFields', () => {
  it('lists the payload fields of the workflow without their prefix, once each', async () => {
    caseCompletions.mockResolvedValue([
      { name: 'Payload.Amount' },
      { name: 'Status' },
      { name: 'Payload.Currency' },
      { name: 'Payload.Amount' },
      { name: 'Payload.' },
    ])

    const app = runInQueryApp(() => useFindFields(ref('11111111-1111-1111-1111-111111111111')))
    mounted = app
    await settleQueries()

    expect(caseCompletions).toHaveBeenCalledWith({
      kind: 'guid',
      value: '11111111-1111-1111-1111-111111111111',
    })
    expect(app.result.value).toEqual(['Amount', 'Currency'])
  })

  it('does not ask while no workflow is chosen', async () => {
    const app = runInQueryApp(() => useFindFields(ref('')))
    mounted = app
    await settleQueries()

    expect(caseCompletions).not.toHaveBeenCalled()
    expect(app.result.value).toEqual([])
  })

  it('gives an empty list when the request fails', async () => {
    caseCompletions.mockRejectedValue(new Error('refused'))

    const app = runInQueryApp(() => useFindFields(() => 'abc'))
    mounted = app
    await settleQueries()

    expect(app.result.value).toEqual([])
  })
})
